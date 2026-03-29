using System.Runtime.InteropServices;

namespace A320Monitor.Core.Models;

/// <summary>
/// 16-byte binary header for the telemetry frame.
/// Layout: MagicBytes(4) + StructVersion(2) + AircraftProfileID(2) + FrameSequenceID(8) = 16 bytes
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = 16, Pack = 1)]
public struct TelemetryHeader
{
    // Magic bytes: 0x46 0x4E 0x58 0x4D ("FNXM")
    [FieldOffset(0)] public byte Magic0;
    [FieldOffset(1)] public byte Magic1;
    [FieldOffset(2)] public byte Magic2;
    [FieldOffset(3)] public byte Magic3;

    [FieldOffset(4)] public ushort StructVersion;
    [FieldOffset(6)] public ushort AircraftProfileId;
    [FieldOffset(8)] public ulong FrameSequenceId;

    public static readonly byte[] MagicSignature = { 0x46, 0x4E, 0x58, 0x4D }; // "FNXM"

    public bool HasValidMagic() =>
        Magic0 == 0x46 && Magic1 == 0x4E && Magic2 == 0x58 && Magic3 == 0x4D;

    public static TelemetryHeader Create(ushort version, ushort profileId, ulong sequenceId) => new()
    {
        Magic0 = 0x46,
        Magic1 = 0x4E,
        Magic2 = 0x58,
        Magic3 = 0x4D,
        StructVersion = version,
        AircraftProfileId = profileId,
        FrameSequenceId = sequenceId
    };
}
