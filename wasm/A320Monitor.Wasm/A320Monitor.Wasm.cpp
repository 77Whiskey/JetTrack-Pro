// A320Monitor WASM Module for MSFS 2024
// Reads Fenix LVARs via Vars API v2 and writes telemetry.bin at 20Hz
//
// NOTE: This is a structural stub. Full compilation requires the MSFS 2024 SDK
// headers (MSFS/MSFS.h, MSFS/MSFS_Render.h) which are not available in this
// dev environment. The C# MockTelemetryInjector replaces this module for testing.

#include <cstdio>
#include <cstring>
#include "TelemetryPayload.h"
#include "Crc32.h"
#include "VarMappings.h"

// MSFS SDK stubs — replace with actual SDK includes for production build:
// #include <MSFS/MSFS.h>
// #include <MSFS/MSFS_Render.h>

static TelemetryFrame g_frame;
static FILE* g_file = nullptr;
static uint64_t g_sequenceId = 0;

// Forward declarations for MSFS SDK functions (stubbed)
// void register_timer_event(float interval_seconds, void(*callback)(float));
// double fsVarsAircraftVarGet(int handle);

void write_frame() {
    if (!g_file) return;

    g_frame.header.magic[0] = 0x46;
    g_frame.header.magic[1] = 0x4E;
    g_frame.header.magic[2] = 0x58;
    g_frame.header.magic[3] = 0x4D;
    g_frame.header.structVersion = 1;
    g_frame.header.aircraftProfileId = 1;
    g_frame.header.frameSequenceId = ++g_sequenceId;

    // TODO: Read actual LVARs via Vars API v2 handles
    // For each VarMapping, call fsVarsAircraftVarGet and write to payload offset

    // Compute CRC32 over header + payload (528 bytes)
    g_frame.crc32 = crc32_compute(
        (const uint8_t*)&g_frame,
        sizeof(TelemetryHeader) + sizeof(TelemetryPayload)
    );

    fseek(g_file, 0, SEEK_SET);
    fwrite(&g_frame, sizeof(TelemetryFrame), 1, g_file);
    fflush(g_file);
}

// Called by MSFS on module load
extern "C" void module_init() {
    memset(&g_frame, 0, sizeof(g_frame));

    // Open telemetry.bin in the WASM work folder
    g_file = fopen("telemetry.bin", "wb");

    // TODO: Subscribe to LVARs via Vars API v2
    // TODO: Register 20Hz timer: register_timer_event(0.05f, timer_callback);
}

// Called by MSFS on module unload
extern "C" void module_deinit() {
    if (g_file) {
        fclose(g_file);
        g_file = nullptr;
    }
}

// 20Hz timer callback — called by MSFS every 50ms
void timer_callback(float dt) {
    // TODO: Read all LVAR handles via fsVarsAircraftVarGet
    // Pack values into g_frame.payload
    // g_frame.payload.simulationTime = get_simulation_time();

    write_frame();
}
