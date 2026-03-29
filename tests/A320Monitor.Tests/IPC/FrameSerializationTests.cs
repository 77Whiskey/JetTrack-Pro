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
}
