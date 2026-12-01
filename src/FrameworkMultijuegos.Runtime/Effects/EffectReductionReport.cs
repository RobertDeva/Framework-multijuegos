namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>
/// Immutable publication result. On failure, BaseState is the exact input reference and no
/// effective projection is published. This does not roll back mutations made by an impure reducer.
/// </summary>
public sealed class EffectReductionReport<TBaseState, TEffectiveState>
    where TBaseState : notnull
    where TEffectiveState : notnull
{
    internal EffectReductionReport(
        TBaseState baseState,
        TEffectiveState? effectiveState,
        EffectReductionFailure? failure)
    {
        BaseState = baseState;
        EffectiveState = effectiveState;
        Failure = failure;
    }

    public bool IsSuccess => Failure is null;
    /// <summary>The updated authoritative state on success; the original input on failure.</summary>
    public TBaseState BaseState { get; }
    /// <summary>The derived effective projection; null when reduction failed.</summary>
    public TEffectiveState? EffectiveState { get; }
    public EffectReductionFailure? Failure { get; }
}
