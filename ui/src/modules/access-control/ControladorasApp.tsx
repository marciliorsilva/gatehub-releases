import { ControladorasHeader } from './ControladorasHeader';
import { LabConsolePage } from './lab/pages/LabConsolePage';

export function ControladorasApp() {
  return (
    <div style={{ display: 'flex', flexDirection: 'column', height: '100vh', overflow: 'hidden' }}>
      <ControladorasHeader />
      <div style={{ flex: 1, minHeight: 0, overflow: 'hidden' }}>
        <LabConsolePage />
      </div>
    </div>
  );
}
