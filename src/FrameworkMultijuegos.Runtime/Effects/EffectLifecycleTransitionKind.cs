namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>Classification of an ordered effect-lifecycle transition.</summary>
public enum EffectLifecycleTransitionKind
{
    Applied = 0,
    Instantaneous = 1,
    Ignored = 2,
    Removed = 3
}
