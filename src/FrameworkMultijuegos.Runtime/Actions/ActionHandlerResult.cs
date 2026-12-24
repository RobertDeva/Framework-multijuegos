using FrameworkMultijuegos.Core.Primitives;

namespace FrameworkMultijuegos.Runtime.Actions;

/// <summary>
/// Bounded snapshots of the outputs planned by one action handler.
/// Collection wrappers are shallow: generic values are retained by reference and must be immutable
/// or treated as immutable by the handler and every consumer.
/// </summary>
public sealed class ActionHandlerResult<TContext, TEvent, TEffect>
    where TEvent : notnull
    where TEffect : notnull
{
    private ActionHandlerResult(
        bool isSuccess,
        GameError? error,
        ActionInvocation<TContext>[] postActions,
        TEvent[] events,
        TEffect[] effects)
    {
        IsSuccess = isSuccess;
        Error = error;
        PostActions = Array.AsReadOnly(postActions);
        Events = Array.AsReadOnly(events);
        Effects = Array.AsReadOnly(effects);
    }

    public bool IsSuccess { get; }
    public GameError? Error { get; }
    public IReadOnlyList<ActionInvocation<TContext>> PostActions { get; }
    public IReadOnlyList<TEvent> Events { get; }
    public IReadOnlyList<TEffect> Effects { get; }

    public static ActionHandlerResult<TContext, TEvent, TEffect> Success(
        IEnumerable<ActionInvocation<TContext>>? postActions = null,
        IEnumerable<TEvent>? events = null,
        IEnumerable<TEffect>? effects = null) =>
        new(
            true,
            null,
            Snapshot(postActions ?? [], ActionHandlerOutputKind.PostActions, nameof(postActions)),
            Snapshot(events ?? [], ActionHandlerOutputKind.Events, nameof(events)),
            Snapshot(effects ?? [], ActionHandlerOutputKind.Effects, nameof(effects)));

    public static ActionHandlerResult<TContext, TEvent, TEffect> Failure(GameError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(false, error, [], [], []);
    }

    private static T[] Snapshot<T>(
        IEnumerable<T> values,
        ActionHandlerOutputKind outputKind,
        string parameterName)
    {
        var snapshot = new List<T>();

        using var enumerator = values.GetEnumerator();
        while (enumerator.MoveNext())
        {
            if (snapshot.Count >= ActionExecutionLimits.MaximumSupportedOutputsPerHandler)
                throw new ActionHandlerOutputLimitException(
                    outputKind,
                    ActionExecutionLimits.MaximumSupportedOutputsPerHandler);

            var value = enumerator.Current;
            if (value is null)
                throw new ArgumentException("Output collections cannot contain null entries.", parameterName);

            snapshot.Add(value);
        }

        return snapshot.ToArray();
    }
}
