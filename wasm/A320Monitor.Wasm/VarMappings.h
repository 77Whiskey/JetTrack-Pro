#ifndef VAR_MAPPINGS_H
#define VAR_MAPPINGS_H

#include <stddef.h>

typedef enum { VAR_FLOAT32, VAR_FLOAT64, VAR_BOOL } VarType;

typedef struct {
    const char* lvarName;
    size_t      payloadOffset;
    VarType     type;
} VarMapping;

// Offsets are relative to the start of TelemetryPayload
static const VarMapping VAR_MAPPINGS[] = {
    // Flight Controls
    {"L:A_FC_THROTTLE_LEFT_INPUT",   8,   VAR_FLOAT32},
    {"L:A_FC_THROTTLE_RIGHT_INPUT",  12,  VAR_FLOAT32},
    {"L:A_FC_SIDESTICK_PITCH",       16,  VAR_FLOAT32},
    {"L:A_FC_SIDESTICK_ROLL",        20,  VAR_FLOAT32},
    {"L:A_FC_RUDDER_PEDAL",          24,  VAR_FLOAT32},
    {"L:A_FC_SPEEDBRAKE_LEVER",      28,  VAR_FLOAT32},
    {"L:A_FC_FLAP_LEVER",            32,  VAR_FLOAT32},
    {"L:N_FC_CAPT_TILLER",           36,  VAR_FLOAT32},

    // Primary Flight Data
    {"L:A_ASI_IAS",                  48,  VAR_FLOAT32},
    {"L:A_ASI_TAS",                  52,  VAR_FLOAT32},
    {"L:A_ASI_GS",                   56,  VAR_FLOAT32},
    {"L:A_ASI_MACH",                 60,  VAR_FLOAT32},
    {"L:A_ALT_BARO",                 64,  VAR_FLOAT32},
    {"L:A_RA_ALTITUDE",              68,  VAR_FLOAT32},
    {"L:A_ADI_PITCH",                72,  VAR_FLOAT32},
    {"L:A_ADI_BANK",                 76,  VAR_FLOAT32},
    {"L:A_HDG_MAG",                  80,  VAR_FLOAT32},
    {"L:A_HDG_TRUE",                 84,  VAR_FLOAT32},
    {"L:A_VSI_VS",                   88,  VAR_FLOAT32},
    {"L:A_LOC_DEVIATION",            92,  VAR_FLOAT32},
    {"L:A_GS_DEVIATION",             96,  VAR_FLOAT32},
    {"L:A_FPA",                      100, VAR_FLOAT32},
    {"L:A_VERT_ACCEL_G",             104, VAR_FLOAT32},

    // Engine Parameters
    {"L:A_ENG1_N1",                  108, VAR_FLOAT32},
    {"L:A_ENG1_N2",                  112, VAR_FLOAT32},
    {"L:A_ENG1_EGT",                116, VAR_FLOAT32},
    {"L:A_ENG1_FF",                  120, VAR_FLOAT32},
    {"L:A_ENG2_N1",                  124, VAR_FLOAT32},
    {"L:A_ENG2_N2",                  128, VAR_FLOAT32},
    {"L:A_ENG2_EGT",                132, VAR_FLOAT32},
    {"L:A_ENG2_FF",                  136, VAR_FLOAT32},
    {"L:S_ENG_MASTER_1",             148, VAR_FLOAT32},
    {"L:S_ENG_MASTER_2",             152, VAR_FLOAT32},

    // Autoflight/FCU
    {"L:A_FC_AP1",                   156, VAR_FLOAT32},
    {"L:A_FC_AP2",                   160, VAR_FLOAT32},
    {"L:A_FC_ATHR",                  164, VAR_FLOAT32},
    {"L:E_FCU_ALTITUDE",             168, VAR_FLOAT32},
    {"L:E_FCU_SPEED",                172, VAR_FLOAT32},
    {"L:E_FCU_HEADING",              176, VAR_FLOAT32},
    {"L:E_FCU_VS",                   180, VAR_FLOAT32},
    {"L:A_FC_LOC",                   192, VAR_FLOAT32},
    {"L:A_FC_GS",                    196, VAR_FLOAT32},

    // Landing Gear
    {"L:S_MIP_GEAR",                 216, VAR_FLOAT32},
    {"L:A_GEAR_NOSE",                220, VAR_FLOAT32},
    {"L:A_GEAR_LEFT",                224, VAR_FLOAT32},
    {"L:A_GEAR_RIGHT",               228, VAR_FLOAT32},
    {"L:A_WOW_LEFT",                 232, VAR_FLOAT32},
    {"L:A_WOW_RIGHT",                236, VAR_FLOAT32},
    {"L:A_WOW_NOSE",                 240, VAR_FLOAT32},

    // Phase Triggers
    {"L:S_OH_ELEC_EXT_PWR",          248, VAR_FLOAT32},
    {"L:A_FC_PARK_BRAKE",            252, VAR_FLOAT32},
    {"L:S_OH_EXT_LT_BEACON",         256, VAR_FLOAT32},
};

#define VAR_MAPPINGS_COUNT (sizeof(VAR_MAPPINGS) / sizeof(VAR_MAPPINGS[0]))

#endif
