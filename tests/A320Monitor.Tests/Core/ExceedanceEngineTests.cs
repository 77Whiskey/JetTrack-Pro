using A320Monitor.Core.Engines;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class ExceedanceEngineTests
{
    private readonly FenixA320Profile _profile = new();
    private readonly ExceedanceEngine _engine;
    private readonly List<ExceedanceEvent> _events = new();

    public ExceedanceEngineTests()
    {
        _engine = new ExceedanceEngine(_profile);
        _engine.ExceedanceDetected += e => _events.Add(e);
    }

    [Fact]
    public void SinkRate_999fpm_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            VerticalSpeed = -999f,
            RadioAltimeter = 800f,
            IndicatedAirspeed = 137f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().BeEmpty();
    }

    [Fact]
    public void SinkRate_1000fpm_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            VerticalSpeed = -1000f,
            RadioAltimeter = 800f,
            IndicatedAirspeed = 137f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().ContainSingle()
            .Which.Severity.Should().Be(ExceedanceSeverity.Caution);
        _events[0].Parameter.Should().Be("SinkRate");
    }

    [Fact]
    public void SinkRate_1200fpm_WarningTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            VerticalSpeed = -1200f,
            RadioAltimeter = 800f,
            IndicatedAirspeed = 137f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Severity == ExceedanceSeverity.Warning && e.Parameter == "SinkRate");
    }

    [Fact]
    public void PitchHigh_10Degrees_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            PitchAngle = 10.0f,
            RadioAltimeter = 800f,
            IndicatedAirspeed = 137f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "PitchHigh" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void PitchLow_Negative2Point5_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            PitchAngle = -2.5f,
            RadioAltimeter = 800f,
            IndicatedAirspeed = 137f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "PitchLow" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void BankAngle_7Degrees_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            BankAngle = 7.0f,
            RadioAltimeter = 800f,
            IndicatedAirspeed = 137f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "BankAngle" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void BankAngle_10Degrees_WarningTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            BankAngle = 10.0f,
            RadioAltimeter = 800f,
            IndicatedAirspeed = 137f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "BankAngle" && e.Severity == ExceedanceSeverity.Warning);
    }

    [Fact]
    public void NotArmed_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            VerticalSpeed = -1500f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().BeEmpty();
    }
}
