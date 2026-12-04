namespace FrameworkMultijuegos.Runtime.Effects;

/// <summary>Describes whether an effect is one-shot, timed, or remains active until removed.</summary>
public enum EffectLifetimeKind
{
    Instantaneous = 0,
    Permanent = 1,
    Timed = 2
}
