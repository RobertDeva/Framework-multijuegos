namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>Why a persistent effect instance was removed from lifecycle state.</summary>
public enum EffectRemovalReason
{
    Expired = 0,
    Replaced = 1,
    SourceRemoved = 2
}
