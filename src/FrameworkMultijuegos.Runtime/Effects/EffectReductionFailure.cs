using FrameworkMultijuegos.Core.Primitives;

namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>Failure details for a semantic effect-reduction operation.</summary>
public sealed class EffectReductionFailure
{
    internal EffectReductionFailure(
        GameError error,
        EffectReductionStage stage,
        int? transitionSequence)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (!Enum.IsDefined(stage))
            throw new ArgumentOutOfRangeException(nameof(stage));
        ArgumentOutOfRangeException.ThrowIfNegative(transitionSequence ?? 0);

        Error = error;
        Stage = stage;
        TransitionSequence = transitionSequence;
    }

    public GameError Error { get; }
    public EffectReductionStage Stage { get; }
    /// <summary>Zero-based lifecycle transition index; null when lifecycle planning already failed.</summary>
    public int? TransitionSequence { get; }
}
