using FrameworkMultijuegos.Core.Time;

namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>A persistent effect instance tracked by the Runtime lifecycle store.</summary>
public sealed class ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>
    where TTargetId : notnull
    where TSourceId : notnull
    where TEffectId : notnull
    where TPayload : notnull
{
    internal ActiveEffect(
        long instanceId,
        TTargetId targetId,
        TSourceId sourceId,
        TEffectId effectId,
        TPayload payload,
        SimulationInstant appliedAt,
        SimulationInstant? expiresAt)
    {
        InstanceId = instanceId;
        TargetId = targetId;
        SourceId = sourceId;
        EffectId = effectId;
        Payload = payload;
        AppliedAt = appliedAt;
        ExpiresAt = expiresAt;
    }

    /// <summary>Deterministic identifier unique within one state lineage.</summary>
    public long InstanceId { get; }
    public TTargetId TargetId { get; }
    public TSourceId SourceId { get; }
    public TEffectId EffectId { get; }
    public TPayload Payload { get; }
    public SimulationInstant AppliedAt { get; }
    /// <summary>Null means permanent; timed effects expire when the clock reaches this instant.</summary>
    public SimulationInstant? ExpiresAt { get; }
}
