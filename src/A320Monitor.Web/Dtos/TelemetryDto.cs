using A320Monitor.Core.Models;

namespace A320Monitor.Web.Dtos;

public sealed record TelemetryDto
{
    public float ThrottleL { get; init; }
    public float ThrottleR { get; init; }
    public float Ias { get; init; }
    public float Altitude { get; init; }
    public float Ra { get; init; }
    public float Pitch { get; init; }
    public float Bank { get; init; }
    public float Vs { get; init; }
    public float Gs { get; init; }
    public float Mach { get; init; }
    public float HdgMag { get; init; }
    public float LocDev { get; init; }
    public float GsDev { get; init; }
    public float GLoad { get; init; }
    public float N1L { get; init; }
    public float N1R { get; init; }
    public float EgtL { get; init; }
    public float EgtR { get; init; }
    public bool Ap1 { get; init; }
    public bool Ap2 { get; init; }
    public bool Athr { get; init; }
    public float FcuAlt { get; init; }
    public float FcuSpd { get; init; }
    public float FcuHdg { get; init; }
    public float FcuVs { get; init; }
    public float GearLever { get; init; }
    public bool Wow { get; init; }
    public double SimTime { get; init; }
    public ulong FrameId { get; init; }

    public static TelemetryDto FromPayload(TelemetryPayload p, ulong frameId) => new()
    {
        ThrottleL = p.ThrottleLeftInput,
        ThrottleR = p.ThrottleRightInput,
        Ias = p.IndicatedAirspeed,
        Altitude = p.BaroAltitude,
        Ra = p.RadioAltimeter,
        Pitch = p.PitchAngle,
        Bank = p.BankAngle,
        Vs = p.VerticalSpeed,
        Gs = p.GroundSpeed,
        Mach = p.MachNumber,
        HdgMag = p.HeadingMagnetic,
        LocDev = p.LocDeviation,
        GsDev = p.GsDeviation,
        GLoad = p.VerticalAccelerationG,
        N1L = p.Engine1N1,
        N1R = p.Engine2N1,
        EgtL = p.Engine1EGT,
        EgtR = p.Engine2EGT,
        Ap1 = p.Ap1Engaged > 0.5f,
        Ap2 = p.Ap2Engaged > 0.5f,
        Athr = p.AthrEngaged > 0.5f,
        FcuAlt = p.FcuAltitudeTarget,
        FcuSpd = p.FcuSpeedTarget,
        FcuHdg = p.FcuHeadingTarget,
        FcuVs = p.FcuVsTarget,
        GearLever = p.GearLeverPosition,
        Wow = p.WeightOnWheelsLeft > 0.5f || p.WeightOnWheelsRight > 0.5f,
        SimTime = p.SimulationTime,
        FrameId = frameId
    };
}
