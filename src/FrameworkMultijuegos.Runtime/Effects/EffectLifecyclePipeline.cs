using FrameworkMultijuegos.Core.Primitives;
using FrameworkMultijuegos.Core.Time;

namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>
/// Plans deterministic effect-lifecycle transitions over immutable snapshots. It tracks
/// persistent metadata and returns one-shot applications; it does not mutate game state or
/// interpret effect payloads.
/// </summary>
public sealed class EffectLifecyclePipeline<TTargetId, TSourceId, TEffectId, TPayload>
    where TTargetId : notnull
    where TSourceId : notnull
    where TEffectId : notnull
    where TPayload : notnull
{
    private readonly EffectLifecycleLimits _limits;

    public EffectLifecyclePipeline(EffectLifecycleLimits? limits = null) =>
        _limits = limits ?? EffectLifecycleLimits.Default;

    /// <summary>
    /// Expires effects at or before <paramref name="now"/>, then plans the supplied batch.
    /// If any application fails, the original state is returned and no planned output is published.
    /// </summary>
    public EffectLifecycleReport<TTargetId, TSourceId, TEffectId, TPayload> Apply(
        EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload> state,
        SimulationInstant now,
        IEnumerable<EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>> applications)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(applications);

        var snapshot = new List<EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>>();
        foreach (var application in applications)
        {
            if (snapshot.Count >= _limits.MaximumApplicationsPerBatch)
            {
                return Failed(
                    state,
                    new GameError(
                        "effect.lifecycle.application_limit_exceeded",
                        "The maximum number of effect applications in one batch was exceeded."),
                    snapshot.Count);
            }

            if (application is null)
            {
                return Failed(
                    state,
                    new GameError(
                        "effect.lifecycle.invalid_application",
                        "An effect application batch cannot contain null entries."),
                    snapshot.Count);
            }

            snapshot.Add(application);
        }

        var active = new List<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>>();
        var removed = new List<EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>>();
        var transitions = new List<EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>>();
        CollectExpired(state.ActiveEffects, now, active, removed);
        foreach (var removal in removed)
            transitions.Add(new EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>(
                transitions.Count, EffectLifecycleTransitionKind.Removed, removal.Effect, null, removal.Reason));

        var applied = new List<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>>();
        var instantaneous = new List<EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>>();
        var ignored = new List<EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>>();
        var nextInstanceId = state.NextInstanceId;

        for (var applicationIndex = 0; applicationIndex < snapshot.Count; applicationIndex++)
        {
            var application = snapshot[applicationIndex];

            if (application.Lifetime.Kind == EffectLifetimeKind.Instantaneous)
            {
                instantaneous.Add(application);
                transitions.Add(new EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>(
                    transitions.Count, EffectLifecycleTransitionKind.Instantaneous, null, application, null));
                continue;
            }

            if (application.Lifetime.Kind is not EffectLifetimeKind.Permanent and not EffectLifetimeKind.Timed)
            {
                return Failed(
                    state,
                    new GameError(
                        "effect.lifecycle.invalid_lifetime",
                        "The effect application contains an unsupported lifetime kind."),
                    applicationIndex);
            }

            var matching = active.Where(effect =>
                EqualityComparer<TTargetId>.Default.Equals(effect.TargetId, application.TargetId) &&
                EqualityComparer<TEffectId>.Default.Equals(effect.EffectId, application.EffectId)).ToArray();

            if (application.StackingPolicy == EffectStackingPolicy.IgnoreNew && matching.Length > 0)
            {
                ignored.Add(application);
                transitions.Add(new EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>(
                    transitions.Count, EffectLifecycleTransitionKind.Ignored, null, application, null));
                continue;
            }

            if (application.StackingPolicy == EffectStackingPolicy.ReplaceExisting && matching.Length > 0)
            {
                var removalStart = removed.Count;
                RemoveMatching(active, effect =>
                    EqualityComparer<TTargetId>.Default.Equals(effect.TargetId, application.TargetId) &&
                    EqualityComparer<TEffectId>.Default.Equals(effect.EffectId, application.EffectId),
                    removed,
                    EffectRemovalReason.Replaced);
                for (var removalIndex = removalStart; removalIndex < removed.Count; removalIndex++)
                {
                    var removal = removed[removalIndex];
                    transitions.Add(new EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>(
                        transitions.Count, EffectLifecycleTransitionKind.Removed, removal.Effect, null, removal.Reason));
                }
            }

            if (active.Count >= _limits.MaximumActiveEffects)
            {
                return Failed(
                    state,
                    new GameError(
                        "effect.lifecycle.active_limit_exceeded",
                        "The maximum number of active effect instances would be exceeded."),
                    applicationIndex);
            }

            SimulationInstant? expiresAt = null;
            if (application.Lifetime.Kind == EffectLifetimeKind.Timed)
            {
                try
                {
                    expiresAt = now.Add(application.Lifetime.Duration);
                }
                catch (OverflowException)
                {
                    return Failed(
                        state,
                        new GameError(
                            "effect.lifecycle.expiration_overflow",
                            "The effect expiration instant exceeds the supported simulation timeline."),
                        applicationIndex);
                }
            }

            long instanceId;
            try
            {
                instanceId = nextInstanceId;
                nextInstanceId = checked(nextInstanceId + 1);
            }
            catch (OverflowException)
            {
                return Failed(
                    state,
                    new GameError(
                        "effect.lifecycle.instance_id_exhausted",
                        "No further effect instance identifiers can be allocated in this state lineage."),
                    applicationIndex);
            }

            var activeEffect = new ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>(
                instanceId,
                application.TargetId,
                application.SourceId,
                application.EffectId,
                application.Payload,
                now,
                expiresAt);

            active.Add(activeEffect);
            applied.Add(activeEffect);
            transitions.Add(new EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>(
                transitions.Count, EffectLifecycleTransitionKind.Applied, activeEffect, null, null));
        }

        var nextState = new EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload>(
            active,
            nextInstanceId);

        return new EffectLifecycleReport<TTargetId, TSourceId, TEffectId, TPayload>(
            nextState,
            applied,
            instantaneous,
            ignored,
            removed,
            transitions,
            null);
    }

    /// <summary>Removes all timed effects whose expiration instant is at or before now.</summary>
    public EffectLifecycleReport<TTargetId, TSourceId, TEffectId, TPayload> Advance(
        EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload> state,
        SimulationInstant now)
    {
        ArgumentNullException.ThrowIfNull(state);

        var active = new List<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>>();
        var removed = new List<EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>>();
        CollectExpired(state.ActiveEffects, now, active, removed);
        var transitions = removed.Select((removal, index) =>
            new EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>(
                index, EffectLifecycleTransitionKind.Removed, removal.Effect, null, removal.Reason)).ToArray();

        var nextState = new EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload>(
            active,
            state.NextInstanceId);

        return new EffectLifecycleReport<TTargetId, TSourceId, TEffectId, TPayload>(
            nextState,
            [],
            [],
            [],
            removed,
            transitions,
            null);
    }

    /// <summary>Removes every active effect whose source identifier equals sourceId.</summary>
    public EffectLifecycleReport<TTargetId, TSourceId, TEffectId, TPayload> RemoveBySource(
        EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload> state,
        TSourceId sourceId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(sourceId);

        var active = new List<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>>();
        var removed = new List<EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>>();
        RemoveMatching(
            state.ActiveEffects.ToList(),
            effect => EqualityComparer<TSourceId>.Default.Equals(effect.SourceId, sourceId),
            removed,
            EffectRemovalReason.SourceRemoved,
            active);
        var transitions = removed.Select((removal, index) =>
            new EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>(
                index, EffectLifecycleTransitionKind.Removed, removal.Effect, null, removal.Reason)).ToArray();

        var nextState = new EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload>(
            active,
            state.NextInstanceId);

        return new EffectLifecycleReport<TTargetId, TSourceId, TEffectId, TPayload>(
            nextState,
            [],
            [],
            [],
            removed,
            transitions,
            null);
    }

    private static void CollectExpired(
        IEnumerable<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> effects,
        SimulationInstant now,
        ICollection<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> active,
        ICollection<EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>> removed)
    {
        foreach (var effect in effects)
        {
            if (effect.ExpiresAt.HasValue && effect.ExpiresAt.Value.Tick <= now.Tick)
                removed.Add(new EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>(
                    effect,
                    EffectRemovalReason.Expired));
            else
                active.Add(effect);
        }
    }

    private static void RemoveMatching(
        List<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> effects,
        Func<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>, bool> predicate,
        ICollection<EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>> removed,
        EffectRemovalReason reason,
        ICollection<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>>? survivors = null)
    {
        foreach (var effect in effects)
        {
            if (predicate(effect))
                removed.Add(new EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>(effect, reason));
            else
                survivors?.Add(effect);
        }

        if (survivors is null)
        {
            var retained = effects.Where(effect => !predicate(effect)).ToArray();
            effects.Clear();
            effects.AddRange(retained);
        }
    }

    private static EffectLifecycleReport<TTargetId, TSourceId, TEffectId, TPayload> Failed(
        EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload> originalState,
        GameError error,
        int? applicationIndex) =>
        new(
            originalState,
            [],
            [],
            [],
            [],
            [],
            new EffectLifecycleFailure(error, applicationIndex));
}
