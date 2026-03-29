using System.Runtime.InteropServices;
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
}
