namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>Controls how a new persistent effect interacts with matching active effects.</summary>
public enum EffectStackingPolicy
{
    /// <summary>Keep every application as a separate active instance.</summary>
    AllowMultiple = 0,

    /// <summary>Keep existing matching instances and discard the new application.</summary>
    IgnoreNew = 1,

    /// <summary>Remove every matching instance before adding the new application.</summary>
    ReplaceExisting = 2
}
