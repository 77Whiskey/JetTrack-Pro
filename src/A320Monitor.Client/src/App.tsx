import { useSignalR } from './hooks/useSignalR';
import { Header } from './components/Header';
import { ExceedancePanel } from './components/ExceedancePanel';
import { StatusBar } from './components/StatusBar';
import { AttitudeIndicator } from './components/instruments/AttitudeIndicator';
import { AirspeedTape } from './components/instruments/AirspeedTape';
import { AltitudeTape } from './components/instruments/AltitudeTape';
import { VerticalSpeedGauge } from './components/instruments/VerticalSpeedGauge';
import { RadioAltimeter } from './components/instruments/RadioAltimeter';

export default function App() {
  useSignalR();

  return (
    <div className="flex flex-col h-screen bg-black text-white select-none">
      <Header />

      <div className="flex flex-1 overflow-hidden">
        {/* Primary Flight Display */}
        <div className="flex-1 flex flex-col p-2 gap-2">
          <div className="flex flex-1 gap-2">
            {/* Airspeed Tape */}
            <div className="w-20">
              <AirspeedTape />
            </div>

            {/* Attitude Indicator */}
            <div className="flex-1">
              <AttitudeIndicator />
            </div>

            {/* Altitude Tape */}
            <div className="w-24">
              <AltitudeTape />
            </div>
          </div>

          {/* Bottom instruments row */}
          <div className="flex gap-2" style={{ height: '120px' }}>
            <div className="flex-1">
              <VerticalSpeedGauge />
            </div>
            <div className="flex-1">
              <RadioAltimeter />
            </div>
          </div>
        </div>

        {/* Exceedance Panel */}
        <div className="w-72">
          <ExceedancePanel />
        </div>
      </div>

      <StatusBar />
    </div>
  );
}
