using System.Runtime.InteropServices;

namespace A320Monitor.Core.Models;

/// <summary>
/// 512-byte fixed-width payload containing all telemetry fields.
/// Offsets are absolute within the payload (payload starts at frame offset 16).
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = 512, Pack = 1)]
public struct TelemetryPayload
{
    // === SimulationTime (offset 0, 8 bytes) ===
    [FieldOffset(0)] public double SimulationTime;

    // === Flight Controls (offset 8, ~40 bytes) ===
    [FieldOffset(8)]  public float ThrottleLeftInput;       // A_FC_THROTTLE_LEFT_INPUT
    [FieldOffset(12)] public float ThrottleRightInput;      // A_FC_THROTTLE_RIGHT_INPUT
    [FieldOffset(16)] public float SidestickPitchInput;
    [FieldOffset(20)] public float SidestickRollInput;
    [FieldOffset(24)] public float RudderPedalInput;
    [FieldOffset(28)] public float SpeedbrakeLever;         // A_FC_SPEEDBRAKE_LEVER
    [FieldOffset(32)] public float FlapLeverPosition;
    [FieldOffset(36)] public float CaptainTiller;           // N_FC_CAPT_TILLER
    [FieldOffset(40)] public float ThrottleLeftAngle;       // thrust lever angle
    [FieldOffset(44)] public float ThrottleRightAngle;

    // === Primary Flight Data (offset 48, ~60 bytes) ===
    [FieldOffset(48)] public float IndicatedAirspeed;
    [FieldOffset(52)] public float TrueAirspeed;
    [FieldOffset(56)] public float GroundSpeed;
    [FieldOffset(60)] public float MachNumber;
    [FieldOffset(64)] public float BaroAltitude;
    [FieldOffset(68)] public float RadioAltimeter;
    [FieldOffset(72)] public float PitchAngle;
    [FieldOffset(76)] public float BankAngle;
    [FieldOffset(80)] public float HeadingMagnetic;
    [FieldOffset(84)] public float HeadingTrue;
    [FieldOffset(88)] public float VerticalSpeed;
    [FieldOffset(92)] public float LocDeviation;
    [FieldOffset(96)] public float GsDeviation;
    [FieldOffset(100)] public float FlightPathAngle;
    [FieldOffset(104)] public float VerticalAccelerationG;   // G-load

    // === Engine Parameters (offset 108, ~48 bytes) ===
    [FieldOffset(108)] public float Engine1N1;
    [FieldOffset(112)] public float Engine1N2;
    [FieldOffset(116)] public float Engine1EGT;
    [FieldOffset(120)] public float Engine1FuelFlow;
    [FieldOffset(124)] public float Engine2N1;
    [FieldOffset(128)] public float Engine2N2;
    [FieldOffset(132)] public float Engine2EGT;
    [FieldOffset(136)] public float Engine2FuelFlow;
    [FieldOffset(140)] public float ThrustLeverAngleLeft;
    [FieldOffset(144)] public float ThrustLeverAngleRight;
    [FieldOffset(148)] public float EngMaster1;             // S_ENG_MASTER_1
    [FieldOffset(152)] public float EngMaster2;             // S_ENG_MASTER_2

    // === Autoflight/FCU (offset 156, ~60 bytes) ===
    [FieldOffset(156)] public float Ap1Engaged;
    [FieldOffset(160)] public float Ap2Engaged;
    [FieldOffset(164)] public float AthrEngaged;
    [FieldOffset(168)] public float FcuAltitudeTarget;      // E_FCU_ALTITUDE
    [FieldOffset(172)] public float FcuSpeedTarget;
    [FieldOffset(176)] public float FcuHeadingTarget;
    [FieldOffset(180)] public float FcuVsTarget;
    [FieldOffset(184)] public float LateralModeActive;
    [FieldOffset(188)] public float VerticalModeActive;
    [FieldOffset(192)] public float LocCaptured;
    [FieldOffset(196)] public float GsCaptured;
    [FieldOffset(200)] public float AthrMode;
    [FieldOffset(204)] public float FcuExpedite;
    [FieldOffset(208)] public float ManagedSpeedFlag;
    [FieldOffset(212)] public float ManagedAltitudeFlag;

    // === Landing Gear & Ground (offset 216, ~32 bytes) ===
    [FieldOffset(216)] public float GearLeverPosition;      // S_MIP_GEAR
    [FieldOffset(220)] public float NoseGearPosition;
    [FieldOffset(224)] public float LeftGearPosition;
    [FieldOffset(228)] public float RightGearPosition;
    [FieldOffset(232)] public float WeightOnWheelsLeft;
    [FieldOffset(236)] public float WeightOnWheelsRight;
    [FieldOffset(240)] public float WeightOnWheelsNose;
    [FieldOffset(244)] public float GroundSpeedGear;

    // === Phase Trigger Switches (offset 248, ~20 bytes) ===
    [FieldOffset(248)] public float ExtPowerSwitch;         // S_OH_ELEC_EXT_PWR
    [FieldOffset(252)] public float ParkingBrake;
    [FieldOffset(256)] public float BeaconLight;
    [FieldOffset(260)] public float LandingMemoActive;
    [FieldOffset(264)] public float SeatbeltSign;

    // === Reserved Padding (offset 268, 244 bytes) ===
    // ReservedPadding[0] = WASM error status bitmask
    // ReservedPadding[1..243] = zero-padded expansion zone
    [FieldOffset(268)] public byte ReservedPadding0;        // WASM error bitmask

    // Remaining padding is implicit via Size=512
    // Total used: 268 + 1 = 269 bytes, padded to 512
}
