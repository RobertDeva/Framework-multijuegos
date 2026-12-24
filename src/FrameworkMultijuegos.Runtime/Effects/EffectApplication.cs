namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>
/// An immutable request to apply an effect. Effect keys are supplied by the game or module;
/// the Runtime does not define effect names, payload semantics, or target types.
/// </summary>
/// <remarks>
/// <typeparamref name="TPayload"/> is retained by reference. The Runtime snapshots the containing
/// lifecycle records and collections, not the payload object graph. Payloads must be immutable or
/// treated as immutable for as long as any active-effect snapshot can reference them.
/// </remarks>
public sealed class EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>
    where TTargetId : notnull
    where TSourceId : notnull
    where TEffectId : notnull
    where TPayload : notnull
{
    public EffectApplication(
        TTargetId targetId,
        TSourceId sourceId,
        TEffectId effectId,
        TPayload payload,
        EffectLifetime lifetime,
        EffectStackingPolicy stackingPolicy = EffectStackingPolicy.AllowMultiple)
    {
        ArgumentNullException.ThrowIfNull(targetId);
        ArgumentNullException.ThrowIfNull(sourceId);
        ArgumentNullException.ThrowIfNull(effectId);
        ArgumentNullException.ThrowIfNull(payload);
        if (!Enum.IsDefined(stackingPolicy))
            throw new ArgumentOutOfRangeException(nameof(stackingPolicy));

        TargetId = targetId;
        SourceId = sourceId;
        EffectId = effectId;
        Payload = payload;
        Lifetime = lifetime;
        StackingPolicy = stackingPolicy;
    }

    public TTargetId TargetId { get; }
    public TSourceId SourceId { get; }
    public TEffectId EffectId { get; }
    public TPayload Payload { get; }
    public EffectLifetime Lifetime { get; }
    public EffectStackingPolicy StackingPolicy { get; }
}
