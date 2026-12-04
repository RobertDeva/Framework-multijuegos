namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>
/// One immutable, ordered lifecycle outcome. Exactly one of Effect or Application is present,
/// depending on the transition kind.
/// </summary>
public sealed class EffectLifecycleTransition<TTargetId, TSourceId, TEffectId, TPayload>
    where TTargetId : notnull
    where TSourceId : notnull
    where TEffectId : notnull
    where TPayload : notnull
{
    internal EffectLifecycleTransition(
        int sequence,
        EffectLifecycleTransitionKind kind,
        ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>? effect,
        EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>? application,
        EffectRemovalReason? removalReason)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sequence);
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));

        var valid = kind switch
        {
            EffectLifecycleTransitionKind.Applied => effect is not null && application is null && removalReason is null,
            EffectLifecycleTransitionKind.Instantaneous => effect is null && application is not null && removalReason is null,
            EffectLifecycleTransitionKind.Ignored => effect is null && application is not null && removalReason is null,
            EffectLifecycleTransitionKind.Removed => effect is not null && application is null && removalReason.HasValue && Enum.IsDefined(removalReason.Value),
            _ => false
        };
        if (!valid)
            throw new ArgumentException("The transition data does not match its kind.");

        Sequence = sequence;
        Kind = kind;
        Effect = effect;
        Application = application;
        RemovalReason = removalReason;
    }

    /// <summary>Zero-based position in this lifecycle report.</summary>
    public int Sequence { get; }
    public EffectLifecycleTransitionKind Kind { get; }
    /// <summary>Present for Applied and Removed transitions.</summary>
    public ActiveEffect<TTargetId, TSourceId, TEffectId, TPayload>? Effect { get; }
    /// <summary>Present for Instantaneous and Ignored transitions.</summary>
    public EffectApplication<TTargetId, TSourceId, TEffectId, TPayload>? Application { get; }
    /// <summary>Present only for Removed transitions.</summary>
    public EffectRemovalReason? RemovalReason { get; }
}
