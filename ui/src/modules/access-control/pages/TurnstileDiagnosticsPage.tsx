import { useState } from 'react';
import type { TurnstileConfig, DiagnosticsReport, CommandResult } from '../types';
import { defaultTurnstileConfig } from '../types';
import { accessControlService } from '../services/accessControlService';
import { ConnectionStatusBadge } from '../components/ConnectionStatusBadge';
import { StatusPanel } from '../components/StatusPanel';

export function TurnstileDiagnosticsPage() {
  const [config, setConfig] = useState<Omit<TurnstileConfig, 'id' | 'createdAt' | 'updatedAt'>>({
    ...defaultTurnstileConfig,
    name: 'Teste de bancada',
  });

  const [running, setRunning] = useState(false);
  const [report, setReport] = useState<DiagnosticsReport | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [commandResult, setCommandResult] = useState<CommandResult | null>(null);
  const [sendingCmd, setSendingCmd] = useState(false);
  const [displayText, setDisplayText] = useState('Bem-vindo');

  // ---------------------------------------------------------------------------

  const handleRunDiagnostics = async () => {
    setRunning(true);
    setReport(null);
    setError(null);
    try {
      const r = await accessControlService.runDiagnostics(config);
      setReport(r);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro no diagnóstico');
    } finally {
      setRunning(false);
    }
  };

  const sendCommand = async (fn: () => Promise<CommandResult>) => {
    setSendingCmd(true);
    setCommandResult(null);
    try {
      const result = await fn();
      setCommandResult(result);
    } catch (err) {
      setCommandResult({
        success: false,
        commandType: 'unknown',
        commandDescription: 'Comando',
        ackReceived: false,
        message: err instanceof Error ? err.message : 'Erro',
        executedAt: new Date().toISOString(),
      });
    } finally {
      setSendingCmd(false);
    }
  };

  const fullConfig = { id: 0, ...config } as TurnstileConfig;
  const canSendCommands = !sendingCmd && config.ipAddress.trim() !== '';

  // ---------------------------------------------------------------------------

  return (
    <div className="p-6 max-w-3xl space-y-6">
      <div>
        <h1 className="text-xl font-semibold text-gray-800">Diagnóstico de Controladora</h1>
        <p className="text-sm text-gray-500 mt-1">
          Ferramenta de bancada para testar e diagnosticar a placa/catraca SEC
        </p>
      </div>

      {/* Configuração rápida */}
      <div className="rounded-xl border border-gray-200 bg-white p-5 space-y-4">
        <h2 className="text-sm font-semibold text-gray-700">Alvo</h2>

        <div className="grid grid-cols-4 gap-3">
          <div className="col-span-2">
            <label className="block text-xs font-medium text-gray-600 mb-1">IP da Controladora</label>
            <input
              type="text"
              value={config.ipAddress}
              onChange={e => setConfig(p => ({ ...p, ipAddress: e.target.value }))}
              placeholder="192.168.1.100"
              className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm font-mono focus:outline-none focus:ring-1 focus:ring-blue-400"
            />
          </div>
          <div>
            <label className="block text-xs font-medium text-gray-600 mb-1">UDP</label>
            <input
              type="number"
              value={config.udpPort}
              onChange={e => setConfig(p => ({ ...p, udpPort: +e.target.value }))}
              className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm font-mono focus:outline-none focus:ring-1 focus:ring-blue-400"
            />
          </div>
          <div>
            <label className="block text-xs font-medium text-gray-600 mb-1">TCP1</label>
            <input
              type="number"
              value={config.tcp1Port}
              onChange={e => setConfig(p => ({ ...p, tcp1Port: +e.target.value }))}
              className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm font-mono focus:outline-none focus:ring-1 focus:ring-blue-400"
            />
          </div>
        </div>

        <button
          onClick={handleRunDiagnostics}
          disabled={running || !config.ipAddress.trim()}
          className="px-4 py-2 bg-blue-600 text-white text-sm rounded-lg hover:bg-blue-700 disabled:opacity-50 transition-colors"
        >
          {running ? 'Executando diagnóstico...' : 'Executar Diagnóstico Completo'}
        </button>
      </div>

      {/* Relatório */}
      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          {error}
        </div>
      )}

      {running && (
        <div className="text-center py-8 text-sm text-gray-500">
          <div className="w-6 h-6 border-2 border-blue-500 border-t-transparent rounded-full animate-spin mx-auto mb-2" />
          Executando testes de conectividade...
        </div>
      )}

      {report && !running && (
        <div className="rounded-xl border border-gray-200 bg-white p-5 space-y-4">
          <div className="flex items-center justify-between">
            <h2 className="text-sm font-semibold text-gray-700">Relatório de Diagnóstico</h2>
            <span className="text-xs text-gray-400">{report.durationMs.toFixed(0)}ms</span>
          </div>

          {/* Resumo */}
          <div className="grid grid-cols-3 gap-3">
            <DiagCard label="UDP" ok={report.udpReachable} detail={report.udpLatencyMs ? `${report.udpLatencyMs.toFixed(1)}ms` : undefined} />
            <DiagCard label="TCP1" ok={report.tcp1Reachable} />
            <DiagCard label="TCP2" ok={report.tcp2Reachable} />
          </div>

          <ConnectionStatusBadge
            state={report.isFullyOperational ? 'FullyConnected' : report.udpReachable ? 'UdpOnly' : 'Disconnected'}
            udpReachable={report.udpReachable}
            tcp1Reachable={report.tcp1Reachable}
            tcp2Reachable={report.tcp2Reachable}
            latencyMs={report.udpLatencyMs}
          />

          <p className="text-sm text-gray-600">{report.connectionTestMessage}</p>

          {report.statusSnapshot && (
            <div>
              <p className="text-xs font-semibold text-gray-500 uppercase tracking-wide mb-2">Status do Dispositivo</p>
              <StatusPanel status={report.statusSnapshot} />
            </div>
          )}
        </div>
      )}

      {/* Painel de comandos manuais */}
      <div className="rounded-xl border border-gray-200 bg-white p-5 space-y-4">
        <h2 className="text-sm font-semibold text-gray-700">Comandos Manuais</h2>
        <p className="text-xs text-gray-400">
          Requer TCP1 conectado na controladora. Os comandos abaixo conectam automaticamente antes de enviar.
        </p>

        {/* Relés */}
        <div>
          <p className="text-xs font-semibold text-gray-500 uppercase tracking-wide mb-2">Relés</p>
          <div className="flex flex-wrap gap-2">
            {([1, 2] as const).map(r => (
              <>
                <CmdButton key={`r${r}on`} label={`Relé ${r} ON`} disabled={!canSendCommands}
                  onClick={() => sendCommand(() => accessControlService.turnOnRelay(fullConfig, r))} />
                <CmdButton key={`r${r}off`} label={`Relé ${r} OFF`} disabled={!canSendCommands}
                  onClick={() => sendCommand(() => accessControlService.turnOffRelay(fullConfig, r))} />
                <CmdButton key={`r${r}timed`} label={`Relé ${r} 500ms`} disabled={!canSendCommands}
                  onClick={() => sendCommand(() => accessControlService.timedRelay(fullConfig, r, 500))} />
              </>
            ))}
          </div>
        </div>

        {/* LEDs */}
        <div>
          <p className="text-xs font-semibold text-gray-500 uppercase tracking-wide mb-2">LEDs</p>
          <div className="flex flex-wrap gap-2">
            {([2, 3] as const).map(l => (
              <>
                <CmdButton key={`l${l}on`} label={`LED ${l} ON`} disabled={!canSendCommands}
                  onClick={() => sendCommand(() => accessControlService.turnOnLed(fullConfig, l))} />
                <CmdButton key={`l${l}off`} label={`LED ${l} OFF`} disabled={!canSendCommands}
                  onClick={() => sendCommand(() => accessControlService.turnOffLed(fullConfig, l))} />
              </>
            ))}
          </div>
        </div>

        {/* Display */}
        <div>
          <p className="text-xs font-semibold text-gray-500 uppercase tracking-wide mb-2">Display</p>
          <div className="flex gap-2">
            <input
              type="text"
              value={displayText}
              onChange={e => setDisplayText(e.target.value)}
              maxLength={32}
              className="flex-1 border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-blue-400"
              placeholder="Texto para o display (máx. 32 caracteres)"
            />
            <CmdButton
              label="Enviar"
              disabled={!canSendCommands || !displayText.trim()}
              onClick={() => sendCommand(() => accessControlService.sendDisplay(fullConfig, displayText))}
            />
          </div>
        </div>

        {/* Resultado do comando */}
        {(sendingCmd || commandResult) && (
          <div className={`rounded-lg border px-4 py-3 text-sm ${
            sendingCmd ? 'border-gray-200 bg-gray-50 text-gray-500'
            : commandResult?.success ? 'border-green-200 bg-green-50 text-green-700'
            : 'border-red-200 bg-red-50 text-red-700'
          }`}>
            {sendingCmd ? (
              <span className="flex items-center gap-2">
                <span className="w-3 h-3 border-2 border-current border-t-transparent rounded-full animate-spin" />
                Enviando comando...
              </span>
            ) : (
              <>
                <p className="font-medium">{commandResult?.commandDescription}</p>
                <p>{commandResult?.message}</p>
                {commandResult?.ackHex && (
                  <p className="text-xs mt-1 font-mono opacity-70">ACK: {commandResult.ackHex}</p>
                )}
                {commandResult?.latencyMs && (
                  <p className="text-xs opacity-70">{commandResult.latencyMs.toFixed(1)}ms</p>
                )}
              </>
            )}
          </div>
        )}
      </div>
    </div>
  );
}

// ---------------------------------------------------------------------------
// Componentes auxiliares
// ---------------------------------------------------------------------------

function DiagCard({ label, ok, detail }: { label: string; ok: boolean; detail?: string }) {
  return (
    <div className={`rounded-lg border p-3 text-center ${ok ? 'border-green-200 bg-green-50' : 'border-red-200 bg-red-50'}`}>
      <p className="text-xs font-semibold text-gray-600">{label}</p>
      <p className={`text-lg font-bold mt-1 ${ok ? 'text-green-600' : 'text-red-500'}`}>
        {ok ? '✓' : '✗'}
      </p>
      {detail && <p className="text-xs text-gray-400 mt-0.5">{detail}</p>}
    </div>
  );
}

function CmdButton({ label, onClick, disabled }: {
  label: string;
  onClick: () => void;
  disabled?: boolean;
}) {
  return (
    <button
      onClick={onClick}
      disabled={disabled}
      className="px-3 py-1.5 text-xs border border-gray-200 rounded-md text-gray-700 hover:border-blue-300 hover:text-blue-600 disabled:opacity-40 transition-colors"
    >
      {label}
    </button>
  );
}
