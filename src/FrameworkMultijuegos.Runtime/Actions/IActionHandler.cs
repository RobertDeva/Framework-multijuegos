namespace FrameworkMultijuegos.Runtime.Actions;

/// <summary>
/// Plans an action from an explicit context. Implementations must be deterministic and must not mutate
/// the context object graph, output payloads, or external game state. State changes are returned as
/// typed intents for a separate application stage.
/// </summary>
/// <remarks>
/// The Runtime passes <typeparamref name="TContext"/> by reference and does not deep-clone it.
/// Immutable value objects/collections or copy-on-write contexts are recommended. A handler must
/// treat all objects reachable from its inputs as immutable for the duration of planning.
/// </remarks>
public interface IActionHandler<TContext, TEvent, TEffect>
    where TEvent : notnull
    where TEffect : notnull
{
    ActionHandlerResult<TContext, TEvent, TEffect> Execute(TContext context);
}
