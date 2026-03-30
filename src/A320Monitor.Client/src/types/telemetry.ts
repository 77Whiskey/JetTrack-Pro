export interface TelemetryDto {
  throttleL: number;
  throttleR: number;
  ias: number;
  altitude: number;
  ra: number;
  pitch: number;
  bank: number;
  vs: number;
  gs: number;
  mach: number;
  hdgMag: number;
  locDev: number;
  gsDev: number;
  gLoad: number;
  n1L: number;
  n1R: number;
  egtL: number;
  egtR: number;
  ap1: boolean;
  ap2: boolean;
  athr: boolean;
  fcuAlt: number;
  fcuSpd: number;
  fcuHdg: number;
  fcuVs: number;
  gearLever: number;
  wow: boolean;
  simTime: number;
  frameId: number;
}

export interface ExceedanceDto {
  timestamp: string;
  simTime: number;
  phase: string;
  severity: 'Caution' | 'Warning';
  parameter: string;
  value: number;
  threshold: number;
  breachMagnitude: number;
}

export interface PhaseChangeDto {
  fromPhase: string;
  toPhase: string;
  timestamp: string;
}

export interface HealthDto {
  wasmAlive: boolean;
  errorCount: number;
  lastFrameId: number;
  timestamp: string;
}
