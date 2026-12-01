using FrameworkMultijuegos.Core.Primitives;

namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>
/// Applies instantaneous effect requests in lifecycle order and derives the final persistent
/// projection. Intermediate values are local and are published only when every reducer succeeds.
/// </summary>
public sealed class EffectReductionPipeline<TBaseState, TEffectiveState, TTargetId, TSourceId, TEffectId, TPayload>
    where TBaseState : notnull
    where TEffectiveState : notnull
    where TTargetId : notnull
    where TSourceId : notnull
    where TEffectId : notnull
    where TPayload : notnull
{
    public EffectReductionReport<TBaseState, TEffectiveState> Reduce(
        TBaseState baseState,
        EffectLifecycleReport<TTargetId, TSourceId, TEffectId, TPayload> lifecycleReport,
        IEffectReducer<TBaseState, TEffectiveState, TTargetId, TSourceId, TEffectId, TPayload> reducer)
    {
        ArgumentNullException.ThrowIfNull(baseState);
        ArgumentNullException.ThrowIfNull(lifecycleReport);
        ArgumentNullException.ThrowIfNull(reducer);

        if (!lifecycleReport.IsSuccess)
        {
            return Failed(
                baseState,
                lifecycleReport.Failure!.Error,
                EffectReductionStage.Lifecycle,
                null);
        }

        var transitions = lifecycleReport.Transitions;
        for (var index = 0; index < transitions.Count; index++)
        {
            if (transitions[index].Sequence != index)
                return InvalidLifecycle(baseState, index);
        }

        // Reconstruct the initial active set by reversing the canonical transition log from
        // the final snapshot. Instance IDs are monotonic within one lifecycle state lineage.
        var reverseActive = new SortedDictionary<long, ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>>();
        foreach (var effect in lifecycleReport.State.ActiveEffects)
        {
            if (reverseActive.ContainsKey(effect.InstanceId))
                return InvalidLifecycle(baseState, null);

            reverseActive.Add(effect.InstanceId, effect);
        }

        for (var index = transitions.Count - 1; index >= 0; index--)
        {
            var transition = transitions[index];
            switch (transition.Kind)
            {
                case EffectLifecycleTransitionKind.Applied:
                {
                    var effect = transition.Effect!;
                    if (!reverseActive.Remove(effect.InstanceId))
                        return InvalidLifecycle(baseState, index);
                    break;
                }

                case EffectLifecycleTransitionKind.Removed:
                {
                    var effect = transition.Effect!;
                    if (reverseActive.ContainsKey(effect.InstanceId))
                        return InvalidLifecycle(baseState, index);

                    reverseActive.Add(effect.InstanceId, effect);
                    break;
                }

                case EffectLifecycleTransitionKind.Instantaneous:
                case EffectLifecycleTransitionKind.Ignored:
                    break;

                default:
                    return InvalidLifecycle(baseState, index);
            }
        }

        var active = new SortedDictionary<long, ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>>();
        foreach (var effect in reverseActive.Values)
            active.Add(effect.InstanceId, effect);

        var workingBaseState = baseState;
        for (var index = 0; index < transitions.Count; index++)
        {
            var transition = transitions[index];
            switch (transition.Kind)
            {
                case EffectLifecycleTransitionKind.Applied:
                {
                    var effect = transition.Effect!;
                    if (active.ContainsKey(effect.InstanceId))
                        return InvalidLifecycle(baseState, index);

                    active.Add(effect.InstanceId, effect);
                    break;
                }

                case EffectLifecycleTransitionKind.Removed:
                {
                    var effect = transition.Effect!;
                    if (!active.TryGetValue(effect.InstanceId, out var current) ||
                        !ReferenceEquals(current, effect))
                    {
                        return InvalidLifecycle(baseState, index);
                    }

                    active.Remove(effect.InstanceId);
                    break;
                }

                case EffectLifecycleTransitionKind.Instantaneous:
                {
                    var application = transition.Application!;
                    Result<TBaseState> result;
                    try
                    {
                        result = reducer.ApplyInstantaneous(
                            workingBaseState,
                            application,
                            Snapshot(active.Values));
                    }
                    catch (Exception)
                    {
                        return Failed(
                            baseState,
                            new GameError(
                                "effect.reduction.instantaneous_exception",
                                "The instantaneous effect reducer threw an exception."),
                            EffectReductionStage.Instantaneous,
                            index);
                    }

                    if (result is null)
                    {
                        return Failed(
                            baseState,
                            new GameError(
                                "effect.reduction.reducer_returned_null",
                                "The instantaneous effect reducer returned a null result."),
                            EffectReductionStage.Instantaneous,
                            index);
                    }

                    if (result.IsFailure)
                    {
                        return Failed(
                            baseState,
                            result.Error ?? new GameError(
                                "effect.reduction.instantaneous_failed",
                                "The instantaneous effect reducer reported failure without an error."),
                            EffectReductionStage.Instantaneous,
                            index);
                    }

                    var nextBaseState = result.Value;
                    if (nextBaseState is null)
                    {
                        return Failed(
                            baseState,
                            new GameError(
                                "effect.reduction.reducer_returned_null_state",
                                "The instantaneous effect reducer returned a null base state."),
                            EffectReductionStage.Instantaneous,
                            index);
                    }

                    workingBaseState = nextBaseState;
                    break;
                }

                case EffectLifecycleTransitionKind.Ignored:
                    break;

                default:
                    return InvalidLifecycle(baseState, index);
            }
        }

        var finalEffects = lifecycleReport.State.ActiveEffects;
        if (active.Count != finalEffects.Count)
            return InvalidLifecycle(baseState, null);

        var finalIndex = 0;
        foreach (var effect in active.Values)
        {
            if (effect.InstanceId != finalEffects[finalIndex].InstanceId ||
                !ReferenceEquals(effect, finalEffects[finalIndex]))
            {
                return InvalidLifecycle(baseState, null);
            }

            finalIndex++;
        }

        Result<TEffectiveState> persistentResult;
        try
        {
            persistentResult = reducer.EvaluatePersistent(
                workingBaseState,
                Snapshot(active.Values));
        }
        catch (Exception)
        {
            return Failed(
                baseState,
                new GameError(
                    "effect.reduction.persistent_exception",
                    "The persistent effect reducer threw an exception."),
                EffectReductionStage.Persistent,
                null);
        }

        if (persistentResult is null)
        {
            return Failed(
                baseState,
                new GameError(
                    "effect.reduction.reducer_returned_null",
                    "The persistent effect reducer returned a null result."),
                EffectReductionStage.Persistent,
                null);
        }

        if (persistentResult.IsFailure)
        {
            return Failed(
                baseState,
                persistentResult.Error ?? new GameError(
                    "effect.reduction.persistent_failed",
                    "The persistent effect reducer reported failure without an error."),
                EffectReductionStage.Persistent,
                null);
        }

        var effectiveState = persistentResult.Value;
        if (effectiveState is null)
        {
            return Failed(
                baseState,
                new GameError(
                    "effect.reduction.reducer_returned_null_projection",
                    "The persistent effect reducer returned a null effective projection."),
                EffectReductionStage.Persistent,
                null);
        }

        return new EffectReductionReport<TBaseState, TEffectiveState>(
            workingBaseState,
            effectiveState,
            null);
    }

    private static IReadOnlyList<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> Snapshot(
        IEnumerable<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> effects) =>
        Array.AsReadOnly(effects.ToArray());

    private static EffectReductionReport<TBaseState, TEffectiveState> InvalidLifecycle(
        TBaseState originalBaseState,
        int? transitionSequence) =>
        Failed(
            originalBaseState,
            new GameError(
                "effect.reduction.invalid_lifecycle_report",
                "The effect lifecycle report contains inconsistent or unordered transitions."),
            EffectReductionStage.Lifecycle,
            transitionSequence);

    private static EffectReductionReport<TBaseState, TEffectiveState> Failed(
        TBaseState originalBaseState,
        GameError error,
        EffectReductionStage stage,
        int? transitionSequence) =>
        new(
            originalBaseState,
            default,
            new EffectReductionFailure(error, stage, transitionSequence));
}
