namespace FrameworkMultijuegos.Runtime.Actions;

/// <summary>Internal signal used to translate a hard output-snapshot overflow into a stable pipeline error.</summary>
internal sealed class ActionHandlerOutputLimitException : InvalidOperationException
{
    public ActionHandlerOutputLimitException(ActionHandlerOutputKind outputKind, int maximumCount)
        : base($"The {outputKind} output exceeded the supported per-handler limit of {maximumCount}.")
    {
        OutputKind = outputKind;
        MaximumCount = maximumCount;
    }

    public ActionHandlerOutputKind OutputKind { get; }
    public int MaximumCount { get; }
}
