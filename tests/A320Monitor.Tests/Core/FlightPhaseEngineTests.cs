using A320Monitor.Core.Engines;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class FlightPhaseEngineTests : IDisposable
{
    private readonly string _filePath;
    private readonly MockTelemetryInjector _injector;
    private readonly FlightPhaseEngine _engine;

    public FlightPhaseEngineTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
        _injector = new MockTelemetryInjector(_filePath);
        _engine = new FlightPhaseEngine(new FenixA320Profile());
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void InitialPhase_IsPreflight()
    {
        _engine.CurrentPhase.Should().Be(FlightPhase.Preflight);
    }

    [Fact]
    public void PreflightToTaxiOut_WhenEnginesStartedAndBrakeReleased()
    {
        var payload = new TelemetryPayload
        {
            EngMaster1 = 1.0f,
            EngMaster2 = 1.0f,
            ParkingBrake = 0.0f
        };

        _engine.ProcessFrame(payload);
        _engine.CurrentPhase.Should().Be(FlightPhase.TaxiOut);
    }

    [Fact]
    public void TaxiOutToTakeoffRoll_WhenTogaAndHighSpeed()
    {
        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 1.0f, EngMaster2 = 1.0f, ParkingBrake = 0.0f
        });

        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 1.0f, EngMaster2 = 1.0f, ParkingBrake = 0.0f,
            ThrottleLeftInput = 0.95f, GroundSpeed = 95f,
            WeightOnWheelsLeft = 1.0f
        });

        _engine.CurrentPhase.Should().Be(FlightPhase.TakeoffRoll);
    }

    [Fact]
    public void TakeoffRollToClimb_WhenAirborne()
    {
        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 1.0f, EngMaster2 = 1.0f, ParkingBrake = 0.0f
        });
        _engine.ProcessFrame(new TelemetryPayload
        {
            ThrottleLeftInput = 0.95f, GroundSpeed = 95f, WeightOnWheelsLeft = 1.0f,
            EngMaster1 = 1.0f, EngMaster2 = 1.0f
        });

        _engine.ProcessFrame(new TelemetryPayload
        {
            WeightOnWheelsLeft = 0.0f, WeightOnWheelsRight = 0.0f,
            VerticalSpeed = 1500f
        });

        _engine.CurrentPhase.Should().Be(FlightPhase.Climb);
    }

    [Fact]
    public void PhaseChange_FiresEvent()
    {
        FlightPhase? newPhase = null;
        _engine.PhaseChanged += (from, to) => newPhase = to;

        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 1.0f, EngMaster2 = 1.0f, ParkingBrake = 0.0f
        });

        newPhase.Should().Be(FlightPhase.TaxiOut);
    }

    [Fact]
    public void NoTransition_WhenConditionNotMet()
    {
        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 0.0f, EngMaster2 = 0.0f, ParkingBrake = 1.0f
        });

        _engine.CurrentPhase.Should().Be(FlightPhase.Preflight);
    }

    [Fact]
    public void CruiseDampening_IsSuppressedFor10SecondsAfterEntry()
    {
        // Advance to Cruise
        _engine.ProcessFrame(new TelemetryPayload { EngMaster1 = 1, EngMaster2 = 1, ParkingBrake = 0 });
        _engine.ProcessFrame(new TelemetryPayload { ThrottleLeftInput = 0.95f, GroundSpeed = 95f, WeightOnWheelsLeft = 1, EngMaster1 = 1, EngMaster2 = 1 });
        _engine.ProcessFrame(new TelemetryPayload { WeightOnWheelsLeft = 0, WeightOnWheelsRight = 0, VerticalSpeed = 1500f });
        _engine.ProcessFrame(new TelemetryPayload { BaroAltitude = 35000, FcuAltitudeTarget = 35000, VerticalSpeed = 0, SimulationTime = 100.0 });

        _engine.CurrentPhase.Should().Be(FlightPhase.Cruise);
        _engine.PhaseEntrySimTime.Should().Be(100.0);

        // Within 10s of cruise entry -- dampened
        _engine.IsCruiseDampened(105.0).Should().BeTrue();

        // After 10s -- no longer dampened
        _engine.IsCruiseDampened(111.0).Should().BeFalse();
    }
}
