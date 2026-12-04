using FrameworkMultijuegos.Core.Actions;
using FrameworkMultijuegos.Core.Conditions;
using FrameworkMultijuegos.Core.Primitives;

namespace FrameworkMultijuegos.Runtime.Actions;

/// <summary>
/// Executes a bounded, deterministic depth-first tree of actions and postactions.
/// Handlers plan outputs; this pipeline does not dispatch events or apply effects.
/// </summary>
public sealed class ActionExecutionPipeline<TContext, TEvent, TEffect>
    where TEvent : notnull
    where TEffect : notnull
{
    private readonly IReadOnlyDictionary<ActionId, ActionRegistration<TContext, TEvent, TEffect>> _registrations;
    private readonly ActionExecutionLimits _limits;

    public ActionExecutionPipeline(
        IEnumerable<ActionRegistration<TContext, TEvent, TEffect>> registrations,
        ActionExecutionLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(registrations);
        _limits = limits ?? ActionExecutionLimits.Default;

        var map = new Dictionary<ActionId, ActionRegistration<TContext, TEvent, TEffect>>();
        foreach (var registration in registrations)
        {
            ArgumentNullException.ThrowIfNull(registration);
            if (!map.TryAdd(registration.Definition.Id, registration))
                throw new ArgumentException(
                    $"An action with identifier '{registration.Definition.Id}' is already registered.",
                    nameof(registrations));
        }

        _registrations = map;
    }

    public ActionExecutionReport<TEvent, TEffect> Execute(ActionInvocation<TContext> root)
    {
        ArgumentNullException.ThrowIfNull(root);

        var attemptedActions = new List<ActionId>();
        var events = new List<TEvent>();
        var effects = new List<TEffect>();
        var activePath = new HashSet<ActionId>();
        var invocationCount = 0;
        var scheduledPostActionCount = 0;
        var plannedEventCount = 0;
        var plannedEffectCount = 0;

        var failure = ExecuteNode(
            root,
            depth: 0,
            attemptedActions,
            events,
            effects,
            activePath,
            ref invocationCount,
            ref scheduledPostActionCount,
            ref plannedEventCount,
            ref plannedEffectCount);

        return failure is null
            ? new ActionExecutionReport<TEvent, TEffect>(attemptedActions, events, effects, null)
            : new ActionExecutionReport<TEvent, TEffect>(
                attemptedActions,
                [],
                [],
                failure);
    }

    private ActionExecutionFailure? ExecuteNode(
        ActionInvocation<TContext> invocation,
        int depth,
        List<ActionId> attemptedActions,
        List<TEvent> events,
        List<TEffect> effects,
        HashSet<ActionId> activePath,
        ref int invocationCount,
        ref int scheduledPostActionCount,
        ref int plannedEventCount,
        ref int plannedEffectCount)
    {
        var actionId = invocation.ActionId;

        if (depth > _limits.MaximumDepth)
        {
            attemptedActions.Add(actionId);
            return Failure(actionId, "action.depth_limit_exceeded",
                "The nested action depth limit was exceeded.", depth);
        }

        if (invocationCount >= _limits.MaximumInvocations)
        {
            attemptedActions.Add(actionId);
            return Failure(actionId, "action.invocation_limit_exceeded",
                "The maximum number of action invocations was exceeded.", depth);
        }

        if (!activePath.Add(actionId))
        {
            attemptedActions.Add(actionId);
            return Failure(actionId, "action.cycle_detected",
                "The action identifier already exists in the active postaction path.", depth);
        }

        invocationCount++;
        attemptedActions.Add(actionId);

        try
        {
            if (!_registrations.TryGetValue(actionId, out var registration))
            {
                return Failure(actionId, "action.not_registered",
                    "No handler is registered for this action identifier.", depth);
            }

            ConditionEvaluation validation;
            try
            {
                validation = registration.Definition.Validate(invocation.Context);
                if (validation is null)
                    throw new InvalidOperationException("An action definition returned a null condition evaluation.");
            }
            catch (Exception)
            {
                return Failure(actionId, "action.condition_evaluation_failed",
                    "The action preconditions could not be evaluated.", depth);
            }

            if (!validation.IsSatisfied)
            {
                return new ActionExecutionFailure(
                    actionId,
                    new GameError("action.preconditions_failed", "One or more action preconditions were not satisfied."),
                    depth,
                    validation);
            }

            ActionHandlerResult<TContext, TEvent, TEffect> handlerResult;
            try
            {
                handlerResult = registration.Handler.Execute(invocation.Context);
                if (handlerResult is null)
                    throw new InvalidOperationException("An action handler returned a null result.");
            }
            catch (ActionHandlerOutputLimitException exception)
            {
                return Failure(
                    actionId,
                    "action.handler_output_limit_exceeded",
                    $"The handler exceeded the hard snapshot limit for {exception.OutputKind}.",
                    depth);
            }
            catch (Exception)
            {
                return Failure(actionId, "action.handler_failed",
                    "The action handler failed unexpectedly.", depth);
            }

            if (!handlerResult.IsSuccess)
            {
                return new ActionExecutionFailure(
                    actionId,
                    handlerResult.Error ?? new GameError("action.handler_failed", "The action handler reported a failure without an error."),
                    depth);
            }

            var outputFailure = ValidateAndAccumulateOutputs(
                actionId,
                handlerResult,
                depth,
                events,
                effects,
                ref scheduledPostActionCount,
                ref plannedEventCount,
                ref plannedEffectCount);

            if (outputFailure is not null)
                return outputFailure;

            foreach (var postAction in handlerResult.PostActions)
            {
                var postActionFailure = ExecuteNode(
                    postAction,
                    depth + 1,
                    attemptedActions,
                    events,
                    effects,
                    activePath,
                    ref invocationCount,
                    ref scheduledPostActionCount,
                    ref plannedEventCount,
                    ref plannedEffectCount);

                if (postActionFailure is not null)
                    return postActionFailure;
            }

            return null;
        }
        finally
        {
            activePath.Remove(actionId);
        }
    }

    private ActionExecutionFailure? ValidateAndAccumulateOutputs(
        ActionId actionId,
        ActionHandlerResult<TContext, TEvent, TEffect> handlerResult,
        int depth,
        List<TEvent> events,
        List<TEffect> effects,
        ref int scheduledPostActionCount,
        ref int plannedEventCount,
        ref int plannedEffectCount)
    {
        if (handlerResult.PostActions.Count > _limits.MaximumPostActionsPerHandler)
            return Failure(actionId, "action.post_actions_per_handler_limit_exceeded",
                "The action handler exceeded its configured postaction output limit.", depth);

        if (handlerResult.Events.Count > _limits.MaximumEventsPerHandler)
            return Failure(actionId, "action.events_per_handler_limit_exceeded",
                "The action handler exceeded its configured event output limit.", depth);

        if (handlerResult.Effects.Count > _limits.MaximumEffectsPerHandler)
            return Failure(actionId, "action.effects_per_handler_limit_exceeded",
                "The action handler exceeded its configured effect output limit.", depth);

        if (handlerResult.PostActions.Count > _limits.MaximumScheduledPostActions - scheduledPostActionCount)
            return Failure(actionId, "action.scheduled_post_action_limit_exceeded",
                "The action tree exceeded its configured total scheduled-postaction limit.", depth);

        if (handlerResult.Events.Count > _limits.MaximumEvents - plannedEventCount)
            return Failure(actionId, "action.event_tree_limit_exceeded",
                "The action tree exceeded its configured total event output limit.", depth);

        if (handlerResult.Effects.Count > _limits.MaximumEffects - plannedEffectCount)
            return Failure(actionId, "action.effect_tree_limit_exceeded",
                "The action tree exceeded its configured total effect output limit.", depth);

        scheduledPostActionCount += handlerResult.PostActions.Count;
        plannedEventCount += handlerResult.Events.Count;
        plannedEffectCount += handlerResult.Effects.Count;
        events.AddRange(handlerResult.Events);
        effects.AddRange(handlerResult.Effects);

        return null;
    }

    private static ActionExecutionFailure Failure(
        ActionId actionId,
        string code,
        string message,
        int depth) =>
        new(actionId, new GameError(code, message), depth);
}
