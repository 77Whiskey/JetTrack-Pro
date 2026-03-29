using System.Runtime.InteropServices;

namespace A320Monitor.Core.Models;

public static class TelemetryFrame
{
    public const int HeaderSize = 16;
    public const int PayloadSize = 512;
    public const int ChecksumSize = 4;
    public const int FrameSize = HeaderSize + PayloadSize + ChecksumSize; // 532

    public static byte[] Serialize(TelemetryHeader header, TelemetryPayload payload)
    {
        var buffer = new byte[FrameSize];

        // Write header (bytes 0-15) and payload (bytes 16-527)
        unsafe
        {
            fixed (byte* ptr = buffer)
            {
                Marshal.StructureToPtr(header, (IntPtr)ptr, false);
                Marshal.StructureToPtr(payload, (IntPtr)(ptr + HeaderSize), false);
            }
        }

        // Compute CRC32 over bytes 0-527 and write to footer
        var crc = Crc32.Compute(buffer, 0, HeaderSize + PayloadSize);
        BitConverter.GetBytes(crc).CopyTo(buffer, HeaderSize + PayloadSize);

        return buffer;
    }

    public static (TelemetryHeader header, TelemetryPayload payload, uint crc32) Deserialize(byte[] buffer)
    {
        if (buffer.Length < FrameSize)
            throw new ArgumentException($"Buffer must be at least {FrameSize} bytes, got {buffer.Length}");

        TelemetryHeader header;
        TelemetryPayload payload;

        unsafe
        {
            fixed (byte* ptr = buffer)
            {
                header = Marshal.PtrToStructure<TelemetryHeader>((IntPtr)ptr);
                payload = Marshal.PtrToStructure<TelemetryPayload>((IntPtr)(ptr + HeaderSize));
            }
        }

        var crc = BitConverter.ToUInt32(buffer, HeaderSize + PayloadSize);
        return (header, payload, crc);
    }

    public static bool ValidateCrc(byte[] buffer)
    {
        if (buffer.Length < FrameSize) return false;
        var computed = Crc32.Compute(buffer, 0, HeaderSize + PayloadSize);
        var stored = BitConverter.ToUInt32(buffer, HeaderSize + PayloadSize);
        return computed == stored;
    }
}
