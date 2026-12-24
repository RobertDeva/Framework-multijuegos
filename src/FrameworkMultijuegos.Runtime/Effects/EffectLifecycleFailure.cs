using FrameworkMultijuegos.Core.Primitives;

namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>Failure details for an effect-lifecycle operation.</summary>
public sealed record EffectLifecycleFailure
{
    public EffectLifecycleFailure(GameError error, int? applicationIndex)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (applicationIndex.HasValue)
            ArgumentOutOfRangeException.ThrowIfNegative(applicationIndex.Value);

        Error = error;
        ApplicationIndex = applicationIndex;
    }

    public GameError Error { get; }
    public int? ApplicationIndex { get; }
}
