using FrameworkMultijuegos.Runtime.Simulation;

namespace FrameworkMultijuegos.Runtime.Tests.Simulation;

public sealed class SimulationCoordinatorLimitsTests
{
    [Fact]
    public void DefaultBudgetsMatchTheAcceptedCoordinationContract()
    {
        var limits = SimulationCoordinatorLimits.Default;

        Assert.Equal(10_000, limits.MaximumActionInvocations);
        Assert.Equal(10_000, limits.MaximumScheduledPostActions);
        Assert.Equal(10_000, limits.MaximumEvents);
        Assert.Equal(100_000, limits.MaximumHandlerInvocations);
        Assert.Equal(10_000, limits.MaximumEffectIntents);
        Assert.Equal(20_000, limits.MaximumLifecycleTransitions);
        Assert.Equal(20_000, limits.MaximumReducerInvocations);
    }

    [Fact]
    public void AcceptsCustomBudgetsWithinHardCeilings()
    {
        var limits = new SimulationCoordinatorLimits(
            maximumActionInvocations: 500,
            maximumScheduledPostActions: 700,
            maximumEvents: 2_000,
            maximumHandlerInvocations: 8_000,
            maximumEffectIntents: 900,
            maximumLifecycleTransitions: 1_500,
            maximumReducerInvocations: 1_000);

        Assert.Equal(500, limits.MaximumActionInvocations);
        Assert.Equal(700, limits.MaximumScheduledPostActions);
        Assert.Equal(2_000, limits.MaximumEvents);
        Assert.Equal(8_000, limits.MaximumHandlerInvocations);
        Assert.Equal(900, limits.MaximumEffectIntents);
        Assert.Equal(1_500, limits.MaximumLifecycleTransitions);
        Assert.Equal(1_000, limits.MaximumReducerInvocations);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(SimulationCoordinatorLimits.MaximumSupportedActionInvocations + 1)]
    public void RejectsActionBudgetsOutsideSupportedRange(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationCoordinatorLimits(maximumActionInvocations: value));
    }

    [Fact]
    public void AllowsOneFinalPersistentReductionWithoutLifecycleTransitions()
    {
        var limits = new SimulationCoordinatorLimits(
            maximumLifecycleTransitions: 1,
            maximumReducerInvocations: 2);

        Assert.Equal(1, limits.MaximumLifecycleTransitions);
        Assert.Equal(2, limits.MaximumReducerInvocations);
    }

    [Fact]
    public void RejectsReducerBudgetAboveInstantaneousTransitionsPlusFinalProjection()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationCoordinatorLimits(
                maximumLifecycleTransitions: 100,
                maximumReducerInvocations: 102));
    }

    [Fact]
    public void RejectsEveryOtherBudgetAboveItsHardCeiling()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationCoordinatorLimits(
                maximumScheduledPostActions: SimulationCoordinatorLimits.MaximumSupportedScheduledPostActions + 1));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationCoordinatorLimits(
                maximumEvents: SimulationCoordinatorLimits.MaximumSupportedEvents + 1));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationCoordinatorLimits(
                maximumHandlerInvocations: SimulationCoordinatorLimits.MaximumSupportedHandlerInvocations + 1));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationCoordinatorLimits(
                maximumEffectIntents: SimulationCoordinatorLimits.MaximumSupportedEffectIntents + 1));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationCoordinatorLimits(
                maximumLifecycleTransitions: SimulationCoordinatorLimits.MaximumSupportedLifecycleTransitions + 1));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SimulationCoordinatorLimits(
                maximumReducerInvocations: SimulationCoordinatorLimits.MaximumSupportedReducerInvocations + 1));
    }
}
