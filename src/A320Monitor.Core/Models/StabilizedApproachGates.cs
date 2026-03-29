namespace A320Monitor.Core.Models;

public sealed record StabilizedApproachGates
{
    public required float ImcAltitudeAal { get; init; }
    public required float VmcAltitudeAal { get; init; }
}
