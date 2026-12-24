using FrameworkMultijuegos.Core.Time;

namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>Immutable lifetime metadata for an effect application.</summary>
public readonly record struct EffectLifetime
{
    private EffectLifetime(EffectLifetimeKind kind, SimulationDuration duration)
    {
        Kind = kind;
        Duration = duration;
    }

    public EffectLifetimeKind Kind { get; }
    public SimulationDuration Duration { get; }

    /// <summary>A one-shot effect that is returned to the caller and is not stored as active.</summary>
    public static EffectLifetime Instantaneous => new(EffectLifetimeKind.Instantaneous, SimulationDuration.Zero);

    /// <summary>An effect that remains active until explicitly removed.</summary>
    public static EffectLifetime Permanent => new(EffectLifetimeKind.Permanent, SimulationDuration.Zero);

    /// <summary>Creates an effect that expires after a strictly positive simulation duration.</summary>
    public static EffectLifetime For(SimulationDuration duration)
    {
        if (duration.Ticks <= 0)
            throw new ArgumentOutOfRangeException(nameof(duration), "A timed effect must have a positive duration.");

        return new EffectLifetime(EffectLifetimeKind.Timed, duration);
    }
}
