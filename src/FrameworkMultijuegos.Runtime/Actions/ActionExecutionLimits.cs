namespace FrameworkMultijuegos.Runtime.Actions;

/// <summary>Configurable safety limits for one depth-first action execution tree.</summary>
public sealed record ActionExecutionLimits
{
    public const int MaximumSupportedDepth = 64;
    public const int MaximumSupportedInvocations = 10_000;
    public const int MaximumSupportedOutputsPerHandler = 10_000;
    public const int MaximumSupportedScheduledPostActions = 10_000;
    public const int MaximumSupportedEvents = 100_000;
    public const int MaximumSupportedEffects = 100_000;

    public ActionExecutionLimits(
        int maximumDepth = 32,
        int maximumInvocations = 256,
        int maximumPostActionsPerHandler = 256,
        int maximumEventsPerHandler = 1_024,
        int maximumEffectsPerHandler = 1_024,
        int maximumScheduledPostActions = 10_000,
        int maximumEvents = 10_000,
        int maximumEffects = 10_000)
    {
        ValidateLimit(maximumDepth, MaximumSupportedDepth, nameof(maximumDepth), allowZero: true);
        ValidateLimit(maximumInvocations, MaximumSupportedInvocations, nameof(maximumInvocations));
        ValidateLimit(maximumPostActionsPerHandler, MaximumSupportedOutputsPerHandler, nameof(maximumPostActionsPerHandler));
        ValidateLimit(maximumEventsPerHandler, MaximumSupportedOutputsPerHandler, nameof(maximumEventsPerHandler));
        ValidateLimit(maximumEffectsPerHandler, MaximumSupportedOutputsPerHandler, nameof(maximumEffectsPerHandler));
        ValidateLimit(maximumScheduledPostActions, MaximumSupportedScheduledPostActions, nameof(maximumScheduledPostActions));
        ValidateLimit(maximumEvents, MaximumSupportedEvents, nameof(maximumEvents));
        ValidateLimit(maximumEffects, MaximumSupportedEffects, nameof(maximumEffects));

        MaximumDepth = maximumDepth;
        MaximumInvocations = maximumInvocations;
        MaximumPostActionsPerHandler = maximumPostActionsPerHandler;
        MaximumEventsPerHandler = maximumEventsPerHandler;
        MaximumEffectsPerHandler = maximumEffectsPerHandler;
        MaximumScheduledPostActions = maximumScheduledPostActions;
        MaximumEvents = maximumEvents;
        MaximumEffects = maximumEffects;
    }

    public int MaximumDepth { get; }
    public int MaximumInvocations { get; }
    public int MaximumPostActionsPerHandler { get; }
    public int MaximumEventsPerHandler { get; }
    public int MaximumEffectsPerHandler { get; }
    public int MaximumScheduledPostActions { get; }
    public int MaximumEvents { get; }
    public int MaximumEffects { get; }

    public static ActionExecutionLimits Default { get; } = new();

    private static void ValidateLimit(int value, int maximum, string parameterName, bool allowZero = false)
    {
        var minimum = allowZero ? 0 : 1;
        if (value < minimum || value > maximum)
            throw new ArgumentOutOfRangeException(parameterName,
                $"The value must be between {minimum} and {maximum}.");
    }
}
