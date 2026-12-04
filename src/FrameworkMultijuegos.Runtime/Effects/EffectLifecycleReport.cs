namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>
/// Immutable result of one lifecycle operation. Failed application batches publish no planned
/// changes and return the exact input state snapshot.
/// </summary>
public sealed class EffectLifecycleReport<TTargetId, TSourceId, TEffectId, TPayload>
    where TTargetId : notnull
    where TSourceId : notnull
    where TEffectId : notnull
    where TPayload : notnull
{
    internal EffectLifecycleReport(
        EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload> state,
        IEnumerable<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> appliedEffects,
        IEnumerable<EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>> instantaneousEffects,
        IEnumerable<EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>> ignoredApplications,
        IEnumerable<EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>> removedEffects,
        IEnumerable<EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>> transitions,
        EffectLifecycleFailure? failure)
    {
        State = state;
        AppliedEffects = Array.AsReadOnly(appliedEffects.ToArray());
        InstantaneousEffects = Array.AsReadOnly(instantaneousEffects.ToArray());
        IgnoredApplications = Array.AsReadOnly(ignoredApplications.ToArray());
        RemovedEffects = Array.AsReadOnly(removedEffects.ToArray());
        Transitions = Array.AsReadOnly(transitions.ToArray());
        Failure = failure;
    }

    public bool IsSuccess => Failure is null;
    public EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload> State { get; }
    public IReadOnlyList<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> AppliedEffects { get; }
    /// <summary>One-shot requests; the game/module adapter must apply their payloads.</summary>
    public IReadOnlyList<EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>> InstantaneousEffects { get; }
    public IReadOnlyList<EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>> IgnoredApplications { get; }
    public IReadOnlyList<EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>> RemovedEffects { get; }
    /// <summary>Canonical ordered log of every planned lifecycle outcome in this operation.</summary>
    public IReadOnlyList<EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>> Transitions { get; }
    public EffectLifecycleFailure? Failure { get; }
}
