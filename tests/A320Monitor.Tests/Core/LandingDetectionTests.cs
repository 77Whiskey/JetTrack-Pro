using A320Monitor.Core.Engines;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class LandingDetectionTests
{
    private readonly ExceedanceEngine _engine;
    private readonly List<ExceedanceEvent> _events = new();

    public LandingDetectionTests()
    {
        _engine = new ExceedanceEngine(new FenixA320Profile());
        _engine.ExceedanceDetected += e => _events.Add(e);
    }

    [Fact]
    public void HardLanding_GForceAbove2Point6_Warning()
    {
        _engine.ProcessFrame(FlightPhase.Landing, new TelemetryPayload
        {
            VerticalAccelerationG = 2.8f,
            VerticalSpeed = -300f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().Contain(e =>
            e.Parameter == "LandingG" && e.Severity == ExceedanceSeverity.Warning);
    }

    [Fact]
    public void HardLanding_GForceAbove2Point0_Caution()
    {
        _engine.ProcessFrame(FlightPhase.Landing, new TelemetryPayload
        {
            VerticalAccelerationG = 2.2f,
            VerticalSpeed = -300f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().Contain(e =>
            e.Parameter == "LandingG" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void HardLanding_SinkRateAbove540_Warning()
    {
        _engine.ProcessFrame(FlightPhase.Landing, new TelemetryPayload
        {
            VerticalAccelerationG = 1.5f,
            VerticalSpeed = -550f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().Contain(e =>
            e.Parameter == "LandingSinkRate" && e.Severity == ExceedanceSeverity.Warning);
    }

    [Fact]
    public void NormalLanding_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Landing, new TelemetryPayload
        {
            VerticalAccelerationG = 1.3f,
            VerticalSpeed = -200f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().BeEmpty();
    }

    [Fact]
    public void TailstrikeWarning_HighPitchLowRA()
    {
        _engine.ProcessFrame(FlightPhase.TakeoffRoll, new TelemetryPayload
        {
            PitchAngle = 11.0f,
            RadioAltimeter = 30f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().Contain(e =>
            e.Parameter == "Tailstrike" && e.Severity == ExceedanceSeverity.Warning);
    }
}
