using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;

namespace A320Monitor.Core.Profiles;

public sealed class FenixA320Profile : IAircraftProfile
{
    public string Name => "Fenix A320 (BFU)";
    public ushort ProfileId => 1;
    public float VappKnots => 137f;

    public StabilizedApproachGates StabilizedApproachGates { get; } = new()
    {
        ImcAltitudeAal = 1000f,
        VmcAltitudeAal = 500f
    };

    public DampeningConfig CruiseDampeningConfig { get; } = new()
    {
        SuppressionDurationSeconds = 10.0
    };

    public ExceedanceThresholdSet ExceedanceThresholds { get; } = new()
    {
        PitchHigh = new ParameterThreshold(CautionThreshold: 10.0f, WarningThreshold: 12.0f),
        PitchLow = new ParameterThreshold(CautionThreshold: -2.5f, WarningThreshold: -5.0f),
        SinkRate = new ParameterThreshold(CautionThreshold: 1000f, WarningThreshold: 1200f),
        BankAngle = new ParameterThreshold(CautionThreshold: 7.0f, WarningThreshold: 10.0f),
        AirspeedLow = new ParameterThreshold(CautionThreshold: 5f, WarningThreshold: 10f),
        AirspeedHigh = new ParameterThreshold(CautionThreshold: 10f, WarningThreshold: 15f),
        LandingG = new ParameterThreshold(CautionThreshold: 2.0f, WarningThreshold: 2.6f),
        LandingSinkRate = new ParameterThreshold(CautionThreshold: 360f, WarningThreshold: 540f),
        TailstrikePitchWarning = 10.0f,
        TargetRotationRate = 3.0f,
        TargetRotationPitch = 15.0f,
        NormalTouchdownPitchMin = 5.0f,
        NormalTouchdownPitchMax = 7.0f
    };

    public List<PhaseTransitionRule> PhaseTransitionRules { get; } = new()
    {
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Preflight,
            ToPhase = FlightPhase.TaxiOut,
            Description = "Engines started, parking brake released",
            Condition = p => p.EngMaster1 > 0.5f && p.EngMaster2 > 0.5f && p.ParkingBrake < 0.5f
        },
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.TaxiOut,
            ToPhase = FlightPhase.TakeoffRoll,
            Description = "Throttle TOGA + GS > 90kt",
            Condition = p => p.ThrottleLeftInput > 0.85f && p.GroundSpeed > 90f && p.WeightOnWheelsLeft > 0.5f
        },
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.TakeoffRoll,
            ToPhase = FlightPhase.Climb,
            Description = "Airborne, positive climb",
            Condition = p => p.WeightOnWheelsLeft < 0.5f && p.WeightOnWheelsRight < 0.5f && p.VerticalSpeed > 100f
        },
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Climb,
            ToPhase = FlightPhase.Cruise,
            Description = "Near FCU altitude, level flight",
            Condition = p => Math.Abs(p.BaroAltitude - p.FcuAltitudeTarget) < 200f && Math.Abs(p.VerticalSpeed) < 300f
        },
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Cruise,
            ToPhase = FlightPhase.Descent,
            Description = "Descending from cruise",
            Condition = p => p.VerticalSpeed < -300f
        },
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Descent,
            ToPhase = FlightPhase.Approach,
            Description = "ILS captured or below 3000ft RA",
            Condition = p => (p.LocCaptured > 0.5f && p.GsCaptured > 0.5f) || (p.RadioAltimeter < 3000f && p.GearLeverPosition > 0.5f)
        },
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Approach,
            ToPhase = FlightPhase.Landing,
            Description = "Weight on wheels",
            Condition = p => p.WeightOnWheelsLeft > 0.5f && p.WeightOnWheelsRight > 0.5f
        },
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Landing,
            ToPhase = FlightPhase.Rollout,
            Description = "Deceleration below 80kt",
            Condition = p => p.GroundSpeed < 80f
        },
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Rollout,
            ToPhase = FlightPhase.TaxiIn,
            Description = "Taxi speed",
            Condition = p => p.GroundSpeed < 20f
        },
    };
}
