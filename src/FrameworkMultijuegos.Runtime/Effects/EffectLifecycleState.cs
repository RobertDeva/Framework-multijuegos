namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>
/// Immutable snapshot of active effect metadata. Payloads are retained by reference and must
/// therefore be immutable (or treated as immutable) by the caller.
/// </summary>
public sealed class EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload>
    where TTargetId : notnull
    where TSourceId : notnull
    where TEffectId : notnull
    where TPayload : notnull
{
    internal EffectLifecycleState(
        IEnumerable<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> activeEffects,
        long nextInstanceId)
    {
        ActiveEffects = Array.AsReadOnly(activeEffects.ToArray());
        NextInstanceId = nextInstanceId;
    }

    public IReadOnlyList<ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>> ActiveEffects { get; }

    internal long NextInstanceId { get; }

    public static EffectLifecycleState<TTargetId, TSourceId, TEffectId, TPayload> Empty =>
        new([], 1);
}
