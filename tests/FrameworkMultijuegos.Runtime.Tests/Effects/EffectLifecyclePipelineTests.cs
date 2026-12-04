using FrameworkMultijuegos.Core.Time;
using FrameworkMultijuegos.Runtime.Effects;

namespace FrameworkMultijuegos.Runtime.Tests.Effects;

public sealed class EffectLifecyclePipelineTests
{
    [Fact]
    public void InstantaneousEffectsAreReturnedButNeverStored()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();

        var report = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(5),
            [Application("target", "source", "damage", "10", EffectLifetime.Instantaneous)]);

        Assert.True(report.IsSuccess);
        Assert.Empty(report.State.ActiveEffects);
        Assert.Empty(report.AppliedEffects);
        Assert.Single(report.InstantaneousEffects);
        Assert.Equal("10", report.InstantaneousEffects[0].Payload);
    }

    [Fact]
    public void TimedEffectsExpireAtTheExactExpirationInstant()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();
        var applied = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(10),
            [Application("target", "source", "slow", "0.5", EffectLifetime.For(SimulationDuration.FromTicks(4)))]);
        var advanced = pipeline.Advance(applied.State, new SimulationInstant(14));

        Assert.Single(applied.State.ActiveEffects);
        Assert.Empty(advanced.State.ActiveEffects);
        Assert.Single(advanced.RemovedEffects);
        Assert.Equal(EffectRemovalReason.Expired, advanced.RemovedEffects[0].Reason);
    }

    [Fact]
    public void PermanentEffectsHaveNoExpirationInstant()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();

        var report = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(3),
            [Application("target", "source", "shield", "5", EffectLifetime.Permanent)]);

        Assert.Null(Assert.Single(report.State.ActiveEffects).ExpiresAt);
    }

    [Fact]
    public void ReplaceExistingRemovesMatchingEffectsAcrossSources()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();
        var initial = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [
                Application("target", "source-a", "burn", "2", EffectLifetime.Permanent),
                Application("target", "source-b", "burn", "3", EffectLifetime.Permanent)
            ]).State;

        var report = pipeline.Apply(
            initial,
            new SimulationInstant(2),
            [Application("target", "source-c", "burn", "4", EffectLifetime.Permanent, EffectStackingPolicy.ReplaceExisting)]);

        Assert.True(report.IsSuccess);
        Assert.Single(report.State.ActiveEffects);
        Assert.Equal("source-c", report.State.ActiveEffects[0].SourceId);
        Assert.Equal(2, report.RemovedEffects.Count);
        Assert.All(report.RemovedEffects, removal => Assert.Equal(EffectRemovalReason.Replaced, removal.Reason));
    }

    [Fact]
    public void IgnoreNewPreservesTheExistingEffect()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();
        var initial = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [Application("target", "source-a", "freeze", "old", EffectLifetime.Permanent)]).State;

        var report = pipeline.Apply(
            initial,
            new SimulationInstant(2),
            [Application("target", "source-b", "freeze", "new", EffectLifetime.Permanent, EffectStackingPolicy.IgnoreNew)]);

        Assert.True(report.IsSuccess);
        Assert.Empty(report.AppliedEffects);
        Assert.Single(report.IgnoredApplications);
        Assert.Equal("old", Assert.Single(report.State.ActiveEffects).Payload);
    }

    [Fact]
    public void AllowMultipleKeepsIndependentInstancesForTheSameTargetAndEffect()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();

        var report = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [
                Application("target", "source-a", "poison", "1", EffectLifetime.Permanent),
                Application("target", "source-b", "poison", "2", EffectLifetime.Permanent)
            ]);

        Assert.Equal(2, report.State.ActiveEffects.Count);
        Assert.Equal([1L, 2L], report.State.ActiveEffects.Select(effect => effect.InstanceId));
    }

    [Fact]
    public void RemoveBySourceRemovesOnlyEffectsOwnedByThatSource()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();
        var initial = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [
                Application("target-a", "source-a", "shield", "1", EffectLifetime.Permanent),
                Application("target-b", "source-a", "haste", "2", EffectLifetime.Permanent),
                Application("target-c", "source-b", "shield", "3", EffectLifetime.Permanent)
            ]).State;

        var report = pipeline.RemoveBySource(initial, "source-a");

        Assert.Equal(2, report.RemovedEffects.Count);
        Assert.Single(report.State.ActiveEffects);
        Assert.Equal("source-b", report.State.ActiveEffects[0].SourceId);
        Assert.All(report.RemovedEffects, removal => Assert.Equal(EffectRemovalReason.SourceRemoved, removal.Reason));
    }

    [Fact]
    public void ApplyExpiresOldEffectsBeforeEvaluatingStackingPolicy()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();
        var initial = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [Application("target", "source-a", "slow", "old", EffectLifetime.For(SimulationDuration.FromTicks(2)))])
            .State;

        var report = pipeline.Apply(
            initial,
            new SimulationInstant(3),
            [Application("target", "source-b", "slow", "new", EffectLifetime.Permanent, EffectStackingPolicy.IgnoreNew)]);

        Assert.True(report.IsSuccess);
        Assert.Single(report.State.ActiveEffects);
        Assert.Equal("new", report.State.ActiveEffects[0].Payload);
        Assert.Single(report.RemovedEffects);
        Assert.Equal(EffectRemovalReason.Expired, report.RemovedEffects[0].Reason);
    }

    [Fact]
    public void ActiveEffectLimitFailureReturnsTheOriginalStateAndPublishesNoOutputs()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>(
            new EffectLifecycleLimits(maximumApplicationsPerBatch: 10, maximumActiveEffects: 1));
        var original = EffectLifecycleState<string, string, string, string>.Empty;

        var report = pipeline.Apply(
            original,
            new SimulationInstant(1),
            [
                Application("target-a", "source", "first", "1", EffectLifetime.Permanent),
                Application("target-b", "source", "second", "2", EffectLifetime.Permanent)
            ]);

        Assert.False(report.IsSuccess);
        Assert.Same(original, report.State);
        Assert.Empty(report.AppliedEffects);
        Assert.Empty(report.RemovedEffects);
        Assert.Equal("effect.lifecycle.active_limit_exceeded", report.Failure!.Error.Code);
        Assert.Equal(1, report.Failure.ApplicationIndex);
    }

    [Fact]
    public void ApplicationBatchLimitFailureReturnsTheOriginalState()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>(
            new EffectLifecycleLimits(maximumApplicationsPerBatch: 1, maximumActiveEffects: 10));
        var original = EffectLifecycleState<string, string, string, string>.Empty;

        var report = pipeline.Apply(
            original,
            new SimulationInstant(1),
            [
                Application("target-a", "source", "first", "1", EffectLifetime.Permanent),
                Application("target-b", "source", "second", "2", EffectLifetime.Permanent)
            ]);

        Assert.False(report.IsSuccess);
        Assert.Same(original, report.State);
        Assert.Equal("effect.lifecycle.application_limit_exceeded", report.Failure!.Error.Code);
    }

    [Fact]
    public void ExpirationOverflowReturnsTheOriginalState()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();
        var original = EffectLifecycleState<string, string, string, string>.Empty;

        var report = pipeline.Apply(
            original,
            new SimulationInstant(long.MaxValue - 1),
            [Application("target", "source", "timed", "1", EffectLifetime.For(SimulationDuration.FromTicks(2)))]);

        Assert.False(report.IsSuccess);
        Assert.Same(original, report.State);
        Assert.Equal("effect.lifecycle.expiration_overflow", report.Failure!.Error.Code);
    }

    [Fact]
    public void FailedBatchDoesNotPublishEarlierInstantaneousEffects()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>(
            new EffectLifecycleLimits(maximumApplicationsPerBatch: 10, maximumActiveEffects: 0 + 1));
        var original = EffectLifecycleState<string, string, string, string>.Empty;

        var report = pipeline.Apply(
            original,
            new SimulationInstant(1),
            [
                Application("target", "source", "hit", "5", EffectLifetime.Instantaneous),
                Application("target", "source", "buff-a", "1", EffectLifetime.Permanent),
                Application("target", "source", "buff-b", "1", EffectLifetime.Permanent)
            ]);

        Assert.False(report.IsSuccess);
        Assert.Same(original, report.State);
        Assert.Empty(report.InstantaneousEffects);
        Assert.Empty(report.AppliedEffects);
    }

    [Fact]
    public void LifetimeRequiresPositiveDurationForTimedEffects()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EffectLifetime.For(SimulationDuration.Zero));
    }

    [Fact]
    public void TransitionLogPreservesOrderWhenOneBatchReplacesAnEarlierApplication()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();

        var report = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [
                Application("target", "source-a", "ward", "first", EffectLifetime.Permanent, EffectStackingPolicy.ReplaceExisting),
                Application("target", "source-b", "ward", "second", EffectLifetime.Permanent, EffectStackingPolicy.ReplaceExisting)
            ]);

        Assert.True(report.IsSuccess);
        Assert.Equal(
            new[]
            {
                EffectLifecycleTransitionKind.Applied,
                EffectLifecycleTransitionKind.Removed,
                EffectLifecycleTransitionKind.Applied
            },
            report.Transitions.Select(transition => transition.Kind));
        Assert.Equal(new[] { 0, 1, 2 }, report.Transitions.Select(transition => transition.Sequence));
        Assert.Equal(1L, report.Transitions[0].Effect!.InstanceId);
        Assert.Equal(1L, report.Transitions[1].Effect!.InstanceId);
        Assert.Equal(2L, report.Transitions[2].Effect!.InstanceId);
        Assert.Equal("first", report.Transitions[0].Effect!.Payload);
        Assert.Equal(EffectRemovalReason.Replaced, report.Transitions[1].RemovalReason);
        Assert.Single(report.State.ActiveEffects);
        Assert.Equal("second", report.State.ActiveEffects[0].Payload);
    }

    [Fact]
    public void ExpirationTransitionsPrecedeNewApplicationsInTheSameOperation()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();
        var initial = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [Application("target", "source", "old", "old", EffectLifetime.For(SimulationDuration.FromTicks(2)))])
            .State;

        var report = pipeline.Apply(
            initial,
            new SimulationInstant(3),
            [
                Application("target", "source", "pulse", "instant", EffectLifetime.Instantaneous),
                Application("target", "source", "new", "persistent", EffectLifetime.Permanent)
            ]);

        Assert.Equal(
            new[]
            {
                EffectLifecycleTransitionKind.Removed,
                EffectLifecycleTransitionKind.Instantaneous,
                EffectLifecycleTransitionKind.Applied
            },
            report.Transitions.Select(transition => transition.Kind));
        Assert.Equal(EffectRemovalReason.Expired, report.Transitions[0].RemovalReason);
        Assert.Equal("instant", report.Transitions[1].Application!.Payload);
        Assert.Equal("persistent", report.Transitions[2].Effect!.Payload);
    }

    [Fact]
    public void AdvanceAndRemoveBySourceExposeOrderedRemovalTransitions()
    {
        var pipeline = new EffectLifecyclePipeline<string, string, string, string>();
        var initial = pipeline.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [
                Application("target-a", "source-a", "timed", "1", EffectLifetime.For(SimulationDuration.FromTicks(2))),
                Application("target-b", "source-b", "permanent", "2", EffectLifetime.Permanent)
            ]).State;

        var advanced = pipeline.Advance(initial, new SimulationInstant(3));
        var removed = pipeline.RemoveBySource(advanced.State, "source-b");

        Assert.Single(advanced.Transitions);
        Assert.Equal(EffectLifecycleTransitionKind.Removed, advanced.Transitions[0].Kind);
        Assert.Equal(EffectRemovalReason.Expired, advanced.Transitions[0].RemovalReason);
        Assert.Single(removed.Transitions);
        Assert.Equal(EffectLifecycleTransitionKind.Removed, removed.Transitions[0].Kind);
        Assert.Equal(EffectRemovalReason.SourceRemoved, removed.Transitions[0].RemovalReason);
    }

    private static EffectApplication<string, string, string, string> Application(
        string target,
        string source,
        string effect,
        string payload,
        EffectLifetime lifetime,
        EffectStackingPolicy policy = EffectStackingPolicy.AllowMultiple) =>
        new(target, source, effect, payload, lifetime, policy);
}
