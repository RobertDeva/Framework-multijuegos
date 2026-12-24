namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>An active effect together with the lifecycle operation that removed it.</summary>
public sealed record EffectRemoval<TTargetId, TSourceId, TEffectId, TPayload>
    where TTargetId : notnull
    where TSourceId : notnull
    where TEffectId : notnull
    where TPayload : notnull
{
    internal EffectRemoval(
        ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload> effect,
        EffectRemovalReason reason)
    {
        Effect = effect;
        Reason = reason;
    }

    public ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload> Effect { get; }
    public EffectRemovalReason Reason { get; }
}
