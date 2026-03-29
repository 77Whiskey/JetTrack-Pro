using A320Monitor.Core.Models;

namespace A320Monitor.IPC;

public class MockTelemetryInjector
{
    private readonly string _filePath;
    private TelemetryHeader _header;
    private TelemetryPayload _payload;

    public string FilePath => _filePath;

    public MockTelemetryInjector(string filePath)
    {
        _filePath = filePath;
        _header = TelemetryHeader.Create(version: 1, profileId: 1, sequenceId: 0);
        _payload = new TelemetryPayload();
    }

    public MockTelemetryInjector WithSimulationTime(double time)
    {
        _payload.SimulationTime = time;
        return this;
    }

    public MockTelemetryInjector WithPitch(float degrees)
    {
        _payload.PitchAngle = degrees;
        return this;
    }

    public MockTelemetryInjector WithBank(float degrees)
    {
        _payload.BankAngle = degrees;
        return this;
    }

    public MockTelemetryInjector WithAltitude(float feet)
    {
        _payload.BaroAltitude = feet;
        return this;
    }

    public MockTelemetryInjector WithRadioAltimeter(float feet)
    {
        _payload.RadioAltimeter = feet;
        return this;
    }

    public MockTelemetryInjector WithVerticalSpeed(float fpm)
    {
        _payload.VerticalSpeed = fpm;
        return this;
    }

    public MockTelemetryInjector WithIndicatedAirspeed(float knots)
    {
        _payload.IndicatedAirspeed = knots;
        return this;
    }

    public MockTelemetryInjector WithVerticalAccelerationG(float g)
    {
        _payload.VerticalAccelerationG = g;
        return this;
    }

    public MockTelemetryInjector WithGroundSpeed(float knots)
    {
        _payload.GroundSpeed = knots;
        return this;
    }

    public MockTelemetryInjector WithThrottleLeft(float value)
    {
        _payload.ThrottleLeftInput = value;
        return this;
    }

    public MockTelemetryInjector WithThrottleRight(float value)
    {
        _payload.ThrottleRightInput = value;
        return this;
    }

    public MockTelemetryInjector WithWeightOnWheels(bool left, bool right, bool nose)
    {
        _payload.WeightOnWheelsLeft = left ? 1.0f : 0.0f;
        _payload.WeightOnWheelsRight = right ? 1.0f : 0.0f;
        _payload.WeightOnWheelsNose = nose ? 1.0f : 0.0f;
        return this;
    }

    public MockTelemetryInjector WithGearLever(float position)
    {
        _payload.GearLeverPosition = position;
        return this;
    }

    public MockTelemetryInjector WithEngMasters(bool eng1, bool eng2)
    {
        _payload.EngMaster1 = eng1 ? 1.0f : 0.0f;
        _payload.EngMaster2 = eng2 ? 1.0f : 0.0f;
        return this;
    }

    public MockTelemetryInjector WithLocCaptured(bool captured)
    {
        _payload.LocCaptured = captured ? 1.0f : 0.0f;
        return this;
    }

    public MockTelemetryInjector WithGsCaptured(bool captured)
    {
        _payload.GsCaptured = captured ? 1.0f : 0.0f;
        return this;
    }

    public MockTelemetryInjector WithFcuAltitude(float feet)
    {
        _payload.FcuAltitudeTarget = feet;
        return this;
    }

    public MockTelemetryInjector WithParkingBrake(bool set)
    {
        _payload.ParkingBrake = set ? 1.0f : 0.0f;
        return this;
    }

    /// <summary>
    /// Writes the current frame to the file. Increments FrameSequenceId automatically.
    /// </summary>
    public void Write()
    {
        _header.FrameSequenceId++;
        var bytes = TelemetryFrame.Serialize(_header, _payload);
        File.WriteAllBytes(_filePath, bytes);
    }

    /// <summary>
    /// Resets all payload fields to zero, keeping the sequence counter.
    /// </summary>
    public MockTelemetryInjector Reset()
    {
        _payload = new TelemetryPayload();
        return this;
    }
}
