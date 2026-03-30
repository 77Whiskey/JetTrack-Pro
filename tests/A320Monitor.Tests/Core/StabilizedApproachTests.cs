using A320Monitor.Core.Engines;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class StabilizedApproachTests
{
    private readonly ExceedanceEngine _engine;
    private readonly FenixA320Profile _profile = new();
    private readonly List<ExceedanceEvent> _events = new();

    public StabilizedApproachTests()
    {
        _engine = new ExceedanceEngine(_profile);
        _engine.ExceedanceDetected += e => _events.Add(e);
    }

    [Theory]
    [InlineData(1001f, false)] // above gate — not armed
    [InlineData(1000f, true)]  // at gate — armed
    [InlineData(800f, true)]   // below gate — armed
    public void ApproachArming_AtImcGate1000ft(float radioAlt, bool shouldArm)
    {
        var armed = radioAlt <= _profile.StabilizedApproachGates.ImcAltitudeAal;
        armed.Should().Be(shouldArm);
    }

    [Theory]
    [InlineData(501f, false)]  // above VMC gate — not armed for VMC-only
    [InlineData(500f, true)]   // at VMC gate — armed
    public void ApproachArming_AtVmcGate500ft(float radioAlt, bool shouldArm)
    {
        var armed = radioAlt <= _profile.StabilizedApproachGates.VmcAltitudeAal;
        armed.Should().Be(shouldArm);
    }

    [Fact]
    public void Airspeed_BelowVappMinus5_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            IndicatedAirspeed = _profile.VappKnots - 5.1f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "AirspeedLow" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void Airspeed_AboveVappPlus10_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            IndicatedAirspeed = _profile.VappKnots + 10.1f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "AirspeedHigh" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void Pitch_9Point9Degrees_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            PitchAngle = 9.9f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Where(e => e.Parameter == "PitchHigh").Should().BeEmpty();
    }

    [Fact]
    public void Bank_6Point9Degrees_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            BankAngle = 6.9f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Where(e => e.Parameter == "BankAngle").Should().BeEmpty();
    }
}
