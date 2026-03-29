using A320Monitor.Core;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class Crc32Tests
{
    [Fact]
    public void Compute_EmptyBuffer_ReturnsZero()
    {
        Crc32.Compute(Array.Empty<byte>(), 0, 0).Should().Be(0u);
    }

    [Fact]
    public void Compute_KnownInput_ReturnsKnownCrc()
    {
        // "123456789" has a well-known CRC32 of 0xCBF43926
        var input = System.Text.Encoding.ASCII.GetBytes("123456789");
        Crc32.Compute(input, 0, input.Length).Should().Be(0xCBF43926u);
    }

    [Fact]
    public void Compute_DifferentInputs_ReturnDifferentCrcs()
    {
        var a = new byte[] { 1, 2, 3, 4 };
        var b = new byte[] { 1, 2, 3, 5 };
        Crc32.Compute(a, 0, a.Length).Should().NotBe(Crc32.Compute(b, 0, b.Length));
    }

    [Fact]
    public void Compute_SubsetOfBuffer_ComputesOnlyRange()
    {
        var buffer = new byte[] { 0xFF, 1, 2, 3, 4, 0xFF };
        var crcFull = Crc32.Compute(new byte[] { 1, 2, 3, 4 }, 0, 4);
        var crcSubset = Crc32.Compute(buffer, 1, 4);
        crcSubset.Should().Be(crcFull);
    }
}
