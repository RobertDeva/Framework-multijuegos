using FrameworkMultijuegos.Core.Primitives;

namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>
/// Defines pure, deterministic semantics for effect payloads. Implementations must not mutate
/// the supplied base state, effect payloads, snapshots, or external state.
/// </summary>
public interface IEffectReducer<TBaseState, TEffectiveState, TTargetId, TSourceId, TEffectId, TPayload>
    where TBaseState : notnull
    where TEffectiveState : notnull
    where TTargetId : notnull
    where TSourceId : notnull
    where TEffectId : notnull
    where TPayload : notnull
{
    /// <summary>
    /// Applies one instantaneous request to the authoritative base state. The active-effect
    /// snapshot contains exactly the persistent instances active at this transition.
    /// Return a new base-state value; do not mutate the supplied state.
    /// </summary>
    Result<TBaseState> ApplyInstantaneous(
        TBaseState baseState,
        EffectApplication<TTargetId, TSourceId, TEffectId, TPayload> application,
        IReadOnlyList<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> activeEffects);

    /// <summary>
    /// Recomputes the effective projection from the authoritative base state and the complete
    /// final active-effect snapshot. This is a projection, not an incremental mutation.
    /// </summary>
    Result<TEffectiveState> EvaluatePersistent(
        TBaseState baseState,
        IReadOnlyList<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> activeEffects);
}
