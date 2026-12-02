namespace FrameworkMultijuegos.Runtime.Actions;

/// <summary>Identifies which handler output exceeded its materialization limit.</summary>
internal enum ActionHandlerOutputKind
{
    PostActions,
    Events,
    Effects
}
