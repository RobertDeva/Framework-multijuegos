namespace FrameworkMultijuegos.Runtime.Events;

/// <summary>
/// Evaluates and handles an event against an explicit context. Implementations and filters must be
/// deterministic and must not mutate the context object graph, event/payload object graphs, or external state.
/// </summary>
/// <remarks>
/// Generic inputs are passed by reference. Read-only collection interfaces and record declarations do not
/// guarantee deep immutability; use immutable values/collections or treat every reachable object as immutable.
/// Handlers describe changes through returned events and effect intents instead of applying them directly.
/// </remarks>
public interface IEventHandler<TContext, TEvent, TEffect>
    where TEvent : notnull
    where TEffect : notnull
{
    /// <summary>Returns whether this handler applies to the supplied event and context.</summary>
    bool CanHandle(TContext context, TEvent @event);

    /// <summary>Plans follow-up events and effect intents for an applicable event.</summary>
    EventHandlerResult<TEvent, TEffect> Handle(TContext context, TEvent @event);
}
