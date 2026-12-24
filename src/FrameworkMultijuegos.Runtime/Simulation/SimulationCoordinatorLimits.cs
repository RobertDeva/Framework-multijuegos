namespace FrameworkMultijuegos.Runtime.Simulation;

/// <summary>
/// Aggregate safety budgets for one coordinated simulation operation.
/// These limits complement, and do not replace, the local limits of each pipeline.
/// </summary>
public sealed record SimulationCoordinatorLimits
{
    public const int MaximumSupportedActionInvocations = 10_000;
    public const int MaximumSupportedScheduledPostActions = 10_000;
    public const int MaximumSupportedEvents = 100_000;
    public const int MaximumSupportedHandlerInvocations = 1_000_000;
    public const int MaximumSupportedEffectIntents = 100_000;
    public const int MaximumSupportedLifecycleTransitions = 200_000;
    public const int MaximumSupportedReducerInvocations = 200_000;

    public SimulationCoordinatorLimits(
        int maximumActionInvocations = 10_000,
        int maximumScheduledPostActions = 10_000,
        int maximumEvents = 10_000,
        int maximumHandlerInvocations = 100_000,
        int maximumEffectIntents = 10_000,
        int maximumLifecycleTransitions = 20_000,
        int maximumReducerInvocations = 20_000)
    {
        Validate(maximumActionInvocations, MaximumSupportedActionInvocations, nameof(maximumActionInvocations));
        Validate(maximumScheduledPostActions, MaximumSupportedScheduledPostActions, nameof(maximumScheduledPostActions));
        Validate(maximumEvents, MaximumSupportedEvents, nameof(maximumEvents));
        Validate(maximumHandlerInvocations, MaximumSupportedHandlerInvocations, nameof(maximumHandlerInvocations));
        Validate(maximumEffectIntents, MaximumSupportedEffectIntents, nameof(maximumEffectIntents));
        Validate(maximumLifecycleTransitions, MaximumSupportedLifecycleTransitions, nameof(maximumLifecycleTransitions));
        Validate(maximumReducerInvocations, MaximumSupportedReducerInvocations, nameof(maximumReducerInvocations));

        // Each instantaneous transition invokes one reducer, followed by one
        // final persistent projection evaluation, even when there are no transitions.
        if ((long)maximumReducerInvocations > (long)maximumLifecycleTransitions + 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumReducerInvocations),
                "Reducer invocations cannot exceed the lifecycle-transition budget plus one final persistent evaluation.");
        }

        MaximumActionInvocations = maximumActionInvocations;
        MaximumScheduledPostActions = maximumScheduledPostActions;
        MaximumEvents = maximumEvents;
        MaximumHandlerInvocations = maximumHandlerInvocations;
        MaximumEffectIntents = maximumEffectIntents;
        MaximumLifecycleTransitions = maximumLifecycleTransitions;
        MaximumReducerInvocations = maximumReducerInvocations;
    }

    public int MaximumActionInvocations { get; }
    public int MaximumScheduledPostActions { get; }
    public int MaximumEvents { get; }
    public int MaximumHandlerInvocations { get; }
    public int MaximumEffectIntents { get; }
    public int MaximumLifecycleTransitions { get; }
    public int MaximumReducerInvocations { get; }

    public static SimulationCoordinatorLimits Default { get; } = new();

    private static void Validate(int value, int maximum, string parameterName)
    {
        if (value < 1 || value > maximum)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"The value must be between 1 and {maximum}.");
        }
    }
}
