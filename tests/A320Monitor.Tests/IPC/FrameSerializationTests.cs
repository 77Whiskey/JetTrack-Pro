using System.Runtime.InteropServices;
using A320Monitor.Core;
using A320Monitor.Core.Models;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class FrameSerializationTests
{
    [Fact]
    public void TelemetryHeader_ShouldBe16Bytes()
    {
        Marshal.SizeOf<TelemetryHeader>().Should().Be(16);
    }

    [Fact]
    public void TelemetryHeader_MagicBytes_ShouldBeAtOffset0()
    {
        var offset = Marshal.OffsetOf<TelemetryHeader>(nameof(TelemetryHeader.Magic0));
        offset.ToInt32().Should().Be(0);
    }

    [Fact]
    public void TelemetryHeader_FrameSequenceID_ShouldBeAtOffset8()
    {
        var offset = Marshal.OffsetOf<TelemetryHeader>(nameof(TelemetryHeader.FrameSequenceId));
        offset.ToInt32().Should().Be(8);
    }

    [Fact]
    public void TelemetryPayload_ShouldBe512Bytes()
    {
        Marshal.SizeOf<TelemetryPayload>().Should().Be(512);
    }

    [Fact]
    public void TelemetryPayload_SimulationTime_ShouldBeAtOffset0()
    {
        var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.SimulationTime));
        offset.ToInt32().Should().Be(0);
    }

    [Fact]
    public void TelemetryPayload_ThrottleLeft_ShouldBeAtOffset8()
    {
        var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.ThrottleLeftInput));
        offset.ToInt32().Should().Be(8);
    }

    [Fact]
    public void TelemetryPayload_RadioAltimeter_ShouldBeAtOffset68()
    {
        var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.RadioAltimeter));
        offset.ToInt32().Should().Be(68);
    }

    [Fact]
    public void TelemetryPayload_ReservedPadding_ShouldStartAtOffset268()
    {
        var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.ReservedPadding0));
        offset.ToInt32().Should().Be(268);
    }

    [Fact]
    public void TelemetryFrame_ShouldBe532Bytes()
    {
        TelemetryFrame.FrameSize.Should().Be(532);
    }

    [Fact]
    public void TelemetryFrame_Serialize_ProducesCorrectLength()
    {
        var header = TelemetryHeader.Create(1, 1, 42);
        var payload = new TelemetryPayload { SimulationTime = 1.0, PitchAngle = 5.0f };
        var bytes = TelemetryFrame.Serialize(header, payload);
        bytes.Length.Should().Be(532);
    }

    [Fact]
    public void TelemetryFrame_Serialize_MagicBytesAtStart()
    {
        var header = TelemetryHeader.Create(1, 1, 1);
        var payload = new TelemetryPayload();
        var bytes = TelemetryFrame.Serialize(header, payload);
        bytes[0].Should().Be(0x46); // F
        bytes[1].Should().Be(0x4E); // N
        bytes[2].Should().Be(0x58); // X
        bytes[3].Should().Be(0x4D); // M
    }

    [Fact]
    public void TelemetryFrame_Deserialize_Roundtrips()
    {
        var header = TelemetryHeader.Create(1, 1, 99);
        var payload = new TelemetryPayload
        {
            SimulationTime = 123.456,
            PitchAngle = 7.5f,
            BankAngle = -3.2f,
            IndicatedAirspeed = 142.0f
        };
        var bytes = TelemetryFrame.Serialize(header, payload);
        var (deserializedHeader, deserializedPayload, crc) = TelemetryFrame.Deserialize(bytes);

        deserializedHeader.FrameSequenceId.Should().Be(99);
        deserializedPayload.PitchAngle.Should().Be(7.5f);
        deserializedPayload.BankAngle.Should().Be(-3.2f);
        deserializedPayload.IndicatedAirspeed.Should().Be(142.0f);
        deserializedPayload.SimulationTime.Should().Be(123.456);
    }
}
