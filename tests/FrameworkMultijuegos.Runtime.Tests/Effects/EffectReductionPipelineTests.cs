using FrameworkMultijuegos.Core.Primitives;
using FrameworkMultijuegos.Core.Time;
using FrameworkMultijuegos.Runtime.Effects;

namespace FrameworkMultijuegos.Runtime.Tests.Effects;

public sealed class EffectReductionPipelineTests
{
    [Fact]
    public void InstantaneousReducerSeesEffectsAtItsTransitionAndPersistentProjectionSeesFinalSet()
    {
        var lifecycle = new EffectLifecyclePipeline<string, string, string, string>();
        var initial = lifecycle.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [Application("target", "source-old", "buff", "old", EffectLifetime.Permanent)]).State;

        var lifecycleReport = lifecycle.Apply(
            initial,
            new SimulationInstant(2),
            [
                Application("target", "source-hit", "damage", "5", EffectLifetime.Instantaneous),
                Application(
                    "target",
                    "source-new",
                    "buff",
                    "new",
                    EffectLifetime.Permanent,
                    EffectStackingPolicy.ReplaceExisting)
            ]);

        var originalBaseState = new BaseState(10, string.Empty);
        var report = new EffectReductionPipeline<BaseState, EffectiveState, string, string, string, string>()
            .Reduce(originalBaseState, lifecycleReport, new TestReducer());

        Assert.True(report.IsSuccess);
        Assert.Equal(15, report.BaseState.Value);
        Assert.Equal("old", report.BaseState.ActiveEffectsSeenByInstantaneous);
        Assert.Equal("new", report.EffectiveState!.ActiveEffectPayloads);
    }

    [Fact]
    public void InstantaneousFailureDoesNotPublishEarlierIntermediateBaseStates()
    {
        var lifecycle = new EffectLifecyclePipeline<string, string, string, string>();
        var lifecycleReport = lifecycle.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [
                Application("target", "source", "first", "2", EffectLifetime.Instantaneous),
                Application("target", "source", "second", "fail", EffectLifetime.Instantaneous)
            ]);
        var originalBaseState = new BaseState(10, string.Empty);

        var report = new EffectReductionPipeline<BaseState, EffectiveState, string, string, string, string>()
            .Reduce(originalBaseState, lifecycleReport, new TestReducer());

        Assert.False(report.IsSuccess);
        Assert.Same(originalBaseState, report.BaseState);
        Assert.Null(report.EffectiveState);
        Assert.Equal(EffectReductionStage.Instantaneous, report.Failure!.Stage);
        Assert.Equal(1, report.Failure.TransitionSequence);
        Assert.Equal("test.reducer_rejected", report.Failure.Error.Code);
    }

    [Fact]
    public void PersistentEvaluationFailureDoesNotPublishInstantaneousBaseState()
    {
        var lifecycle = new EffectLifecyclePipeline<string, string, string, string>();
        var lifecycleReport = lifecycle.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [
                Application("target", "source", "pulse", "3", EffectLifetime.Instantaneous),
                Application("target", "source", "buff", "active", EffectLifetime.Permanent)
            ]);
        var originalBaseState = new BaseState(10, string.Empty);

        var report = new EffectReductionPipeline<BaseState, EffectiveState, string, string, string, string>()
            .Reduce(originalBaseState, lifecycleReport, new TestReducer(failPersistent: true));

        Assert.False(report.IsSuccess);
        Assert.Same(originalBaseState, report.BaseState);
        Assert.Null(report.EffectiveState);
        Assert.Equal(EffectReductionStage.Persistent, report.Failure!.Stage);
        Assert.Equal("test.persistent_rejected", report.Failure.Error.Code);
    }

    [Fact]
    public void FailedLifecyclePlanShortCircuitsSemanticReducers()
    {
        var lifecycle = new EffectLifecyclePipeline<string, string, string, string>(
            new EffectLifecycleLimits(maximumApplicationsPerBatch: 10, maximumActiveEffects: 1));
        var lifecycleReport = lifecycle.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [
                Application("target-a", "source", "first", "one", EffectLifetime.Permanent),
                Application("target-b", "source", "second", "two", EffectLifetime.Permanent)
            ]);
        var originalBaseState = new BaseState(10, string.Empty);

        var report = new EffectReductionPipeline<BaseState, EffectiveState, string, string, string, string>()
            .Reduce(originalBaseState, lifecycleReport, new ThrowingReducer());

        Assert.False(report.IsSuccess);
        Assert.Same(originalBaseState, report.BaseState);
        Assert.Null(report.EffectiveState);
        Assert.Equal(EffectReductionStage.Lifecycle, report.Failure!.Stage);
        Assert.Equal("effect.lifecycle.active_limit_exceeded", report.Failure.Error.Code);
    }

    [Fact]
    public void ReducerExceptionsBecomeStableFailures()
    {
        var lifecycle = new EffectLifecyclePipeline<string, string, string, string>();
        var lifecycleReport = lifecycle.Apply(
            EffectLifecycleState<string, string, string, string>.Empty,
            new SimulationInstant(1),
            [Application("target", "source", "pulse", "throw", EffectLifetime.Instantaneous)]);
        var originalBaseState = new BaseState(10, string.Empty);

        var report = new EffectReductionPipeline<BaseState, EffectiveState, string, string, string, string>()
            .Reduce(originalBaseState, lifecycleReport, new TestReducer());

        Assert.False(report.IsSuccess);
        Assert.Same(originalBaseState, report.BaseState);
        Assert.Equal("effect.reduction.instantaneous_exception", report.Failure!.Error.Code);
    }

    private static EffectApplication<string, string, string, string> Application(
        string target,
        string source,
        string effect,
        string payload,
        EffectLifetime lifetime,
        EffectStackingPolicy policy = EffectStackingPolicy.AllowMultiple) =>
        new(target, source, effect, payload, lifetime, policy);

    private sealed record BaseState(int Value, string ActiveEffectsSeenByInstantaneous);

    private sealed record EffectiveState(int Value, string ActiveEffectPayloads);

    private sealed class TestReducer : IEffectReducer<BaseState, EffectiveState, string, string, string, string>
    {
        private readonly bool _failPersistent;

        public TestReducer(bool failPersistent = false) => _failPersistent = failPersistent;

        public Result<BaseState> ApplyInstantaneous(
            BaseState baseState,
            EffectApplication<string, string, string, string> application,
            IReadOnlyList<ActiveEffect<string, string, string, string>> activeEffects)
        {
            if (application.Payload == "throw")
                throw new InvalidOperationException("This exception must not escape the pipeline.");

            if (!int.TryParse(application.Payload, out var amount))
            {
                return Result<BaseState>.Failure(
                    new GameError("test.reducer_rejected", "The test reducer rejected the payload."));
            }

            return Result<BaseState>.Success(
                baseState with
                {
                    Value = baseState.Value + amount,
                    ActiveEffectsSeenByInstantaneous = string.Join(",", activeEffects.Select(effect => effect.Payload))
                });
        }

        public Result<EffectiveState> EvaluatePersistent(
            BaseState baseState,
            IReadOnlyList<ActiveEffect<string, string, string, string>> activeEffects)
        {
            if (_failPersistent)
            {
                return Result<EffectiveState>.Failure(
                    new GameError("test.persistent_rejected", "The test persistent projection was rejected."));
            }

            return Result<EffectiveState>.Success(
                new EffectiveState(
                    baseState.Value,
                    string.Join(",", activeEffects.Select(effect => effect.Payload))));
        }
    }

    private sealed class ThrowingReducer : IEffectReducer<BaseState, EffectiveState, string, string, string, string>
    {
        public Result<BaseState> ApplyInstantaneous(
            BaseState baseState,
            EffectApplication<string, string, string, string> application,
            IReadOnlyList<ActiveEffect<string, string, string, string>> activeEffects) =>
            throw new InvalidOperationException("A failed lifecycle report must short-circuit this reducer.");

        public Result<EffectiveState> EvaluatePersistent(
            BaseState baseState,
            IReadOnlyList<ActiveEffect<string, string, string, string>> activeEffects) =>
            throw new InvalidOperationException("A failed lifecycle report must short-circuit this reducer.");
    }
}
