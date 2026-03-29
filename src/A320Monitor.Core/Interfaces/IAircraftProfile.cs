using A320Monitor.Core.Models;

namespace A320Monitor.Core.Interfaces;

public interface IAircraftProfile
{
    string Name { get; }
    ushort ProfileId { get; }
    List<PhaseTransitionRule> PhaseTransitionRules { get; }
    ExceedanceThresholdSet ExceedanceThresholds { get; }
    DampeningConfig CruiseDampeningConfig { get; }
    StabilizedApproachGates StabilizedApproachGates { get; }
    float VappKnots { get; }
}
