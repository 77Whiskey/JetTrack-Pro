#ifndef TELEMETRY_PAYLOAD_H
#define TELEMETRY_PAYLOAD_H

#include <stdint.h>

#pragma pack(push, 1)

typedef struct {
    uint8_t  magic[4];          // "FNXM" = {0x46, 0x4E, 0x58, 0x4D}
    uint16_t structVersion;
    uint16_t aircraftProfileId;
    uint64_t frameSequenceId;
} TelemetryHeader;             // 16 bytes

typedef struct {
    // SimulationTime (offset 0)
    double simulationTime;

    // Flight Controls (offset 8)
    float throttleLeftInput;
    float throttleRightInput;
    float sidestickPitchInput;
    float sidestickRollInput;
    float rudderPedalInput;
    float speedbrakeLever;
    float flapLeverPosition;
    float captainTiller;
    float throttleLeftAngle;
    float throttleRightAngle;

    // Primary Flight Data (offset 48)
    float indicatedAirspeed;
    float trueAirspeed;
    float groundSpeed;
    float machNumber;
    float baroAltitude;
    float radioAltimeter;
    float pitchAngle;
    float bankAngle;
    float headingMagnetic;
    float headingTrue;
    float verticalSpeed;
    float locDeviation;
    float gsDeviation;
    float flightPathAngle;
    float verticalAccelerationG;

    // Engine Parameters (offset 108)
    float engine1N1;
    float engine1N2;
    float engine1EGT;
    float engine1FuelFlow;
    float engine2N1;
    float engine2N2;
    float engine2EGT;
    float engine2FuelFlow;
    float thrustLeverAngleLeft;
    float thrustLeverAngleRight;
    float engMaster1;
    float engMaster2;

    // Autoflight/FCU (offset 156)
    float ap1Engaged;
    float ap2Engaged;
    float athrEngaged;
    float fcuAltitudeTarget;
    float fcuSpeedTarget;
    float fcuHeadingTarget;
    float fcuVsTarget;
    float lateralModeActive;
    float verticalModeActive;
    float locCaptured;
    float gsCaptured;
    float athrMode;
    float fcuExpedite;
    float managedSpeedFlag;
    float managedAltitudeFlag;

    // Landing Gear & Ground (offset 216)
    float gearLeverPosition;
    float noseGearPosition;
    float leftGearPosition;
    float rightGearPosition;
    float weightOnWheelsLeft;
    float weightOnWheelsRight;
    float weightOnWheelsNose;
    float groundSpeedGear;

    // Phase Trigger Switches (offset 248)
    float extPowerSwitch;
    float parkingBrake;
    float beaconLight;
    float landingMemoActive;
    float seatbeltSign;

    // Reserved Padding (offset 268)
    uint8_t reservedPadding[244]; // [0] = WASM error bitmask
} TelemetryPayload;            // 512 bytes

typedef struct {
    TelemetryHeader header;    // 16 bytes
    TelemetryPayload payload;  // 512 bytes
    uint32_t crc32;            // 4 bytes
} TelemetryFrame;              // 532 bytes

#pragma pack(pop)

#endif
