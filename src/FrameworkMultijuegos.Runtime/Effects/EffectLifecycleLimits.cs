namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>Resource limits for one effect-lifecycle operation and its active state.</summary>
public sealed class EffectLifecycleLimits
{
    public const int MaximumSupportedApplications = 100_000;
    public const int MaximumSupportedActiveEffects = 100_000;

    public EffectLifecycleLimits(int maximumApplicationsPerBatch, int maximumActiveEffects)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumApplicationsPerBatch);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumActiveEffects);
        if (maximumApplicationsPerBatch > MaximumSupportedApplications)
            throw new ArgumentOutOfRangeException(nameof(maximumApplicationsPerBatch));
        if (maximumActiveEffects > MaximumSupportedActiveEffects)
            throw new ArgumentOutOfRangeException(nameof(maximumActiveEffects));

        MaximumApplicationsPerBatch = maximumApplicationsPerBatch;
        MaximumActiveEffects = maximumActiveEffects;
    }

    public int MaximumApplicationsPerBatch { get; }
    public int MaximumActiveEffects { get; }

    public static EffectLifecycleLimits Default => new(10_000, 10_000);
}
