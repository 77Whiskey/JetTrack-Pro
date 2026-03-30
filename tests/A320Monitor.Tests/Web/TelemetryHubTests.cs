using A320Monitor.Core.Models;
using A320Monitor.Web.Dtos;
using FluentAssertions;

namespace A320Monitor.Tests.Web;

public class TelemetryHubTests
{
    [Fact]
    public void TelemetryDto_FromPayload_MapsAllFields()
    {
        var payload = new TelemetryPayload
        {
            IndicatedAirspeed = 142f,
            BaroAltitude = 3500f,
            PitchAngle = 5.0f,
            BankAngle = -2.0f,
            VerticalSpeed = -700f,
            RadioAltimeter = 800f,
            Engine1N1 = 85.5f,
            Engine2N1 = 86.0f,
            Ap1Engaged = 1.0f,
            FcuAltitudeTarget = 4000f,
            WeightOnWheelsLeft = 0.0f,
            SimulationTime = 500.0
        };

        var dto = TelemetryDto.FromPayload(payload, 42);

        dto.Ias.Should().Be(142f);
        dto.Altitude.Should().Be(3500f);
        dto.Pitch.Should().Be(5.0f);
        dto.Bank.Should().Be(-2.0f);
        dto.Vs.Should().Be(-700f);
        dto.Ra.Should().Be(800f);
        dto.N1L.Should().Be(85.5f);
        dto.N1R.Should().Be(86.0f);
        dto.Ap1.Should().BeTrue();
        dto.FcuAlt.Should().Be(4000f);
        dto.Wow.Should().BeFalse();
        dto.FrameId.Should().Be(42UL);
    }

    [Fact]
    public void ExceedanceDto_FromEvent_FormatsCorrectly()
    {
        var evt = new ExceedanceEvent
        {
            Timestamp = new DateTime(2026, 3, 29, 12, 0, 0, DateTimeKind.Utc),
            SimulationTime = 100.5,
            FlightPhase = FlightPhase.Approach,
            Severity = ExceedanceSeverity.Warning,
            Parameter = "SinkRate",
            Value = 1250f,
            Threshold = 1200f
        };

        var dto = ExceedanceDto.FromEvent(evt);

        dto.Severity.Should().Be("Warning");
        dto.Parameter.Should().Be("SinkRate");
        dto.Value.Should().Be(1250f);
        dto.Threshold.Should().Be(1200f);
        dto.BreachMagnitude.Should().Be(50f);
        dto.Phase.Should().Be("Approach");
    }

    [Fact]
    public void TelemetryDto_WowFlag_TrueWhenEitherMainGearOnGround()
    {
        var payload = new TelemetryPayload
        {
            WeightOnWheelsLeft = 1.0f,
            WeightOnWheelsRight = 0.0f,
        };

        var dto = TelemetryDto.FromPayload(payload, 1);
        dto.Wow.Should().BeTrue();
    }
}
