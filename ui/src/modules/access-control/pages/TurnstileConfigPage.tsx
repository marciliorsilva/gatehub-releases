import { useState } from 'react';
import type { TurnstileConfig, ConnectionTestResult } from '../types';
import { defaultTurnstileConfig } from '../types';
import { accessControlService } from '../services/accessControlService';
import { ConnectionStatusBadge } from '../components/ConnectionStatusBadge';
import { StatusPanel } from '../components/StatusPanel';
import type { TurnstileStatus } from '../types';

export function TurnstileConfigPage() {
  const [config, setConfig] = useState<Omit<TurnstileConfig, 'id' | 'createdAt' | 'updatedAt'>>({
    ...defaultTurnstileConfig,
  });

  const [saving, setSaving] = useState(false);
  const [testing, setTesting] = useState(false);
  const [loadingStatus, setLoadingStatus] = useState(false);

  const [saveMessage, setSaveMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null);
  const [testResult, setTestResult] = useState<ConnectionTestResult | null>(null);
  const [status, setStatus] = useState<TurnstileStatus | null>(null);

  // ---------------------------------------------------------------------------

  const handleSave = async () => {
    setSaving(true);
    setSaveMessage(null);
    try {
      await accessControlService.saveConfig({ id: 0, ...config });
      setSaveMessage({ type: 'success', text: 'Configuração salva com sucesso.' });
    } catch (err) {
      setSaveMessage({
        type: 'error',
        text: err instanceof Error ? err.message : 'Erro ao salvar configuração.',
      });
    } finally {
      setSaving(false);
    }
  };

  const handleTestConnection = async () => {
    setTesting(true);
    setTestResult(null);
    try {
      const result = await accessControlService.testConnection(config);
      setTestResult(result);
    } catch (err) {
      setTestResult({
        success: false,
        state: 'Disconnected',
        udpReachable: false,
        tcp1Reachable: false,
        tcp2Reachable: false,
        message: err instanceof Error ? err.message : 'Erro no teste',
        testedAt: new Date().toISOString(),
      });
    } finally {
      setTesting(false);
    }
  };

  const handleReadStatus = async () => {
    setLoadingStatus(true);
    setStatus(null);
    try {
      const s = await accessControlService.getStatus(config);
      setStatus(s);
    } catch (err) {
      setStatus({
        isValid: false,
        readAt: new Date().toISOString(),
        funcao: 0,
        relay1Active: false, relay2Active: false,
        led1On: false, led2On: false, led3On: false,
        button1Pressed: false, button2Pressed: false,
        tcp1Connected: false, tcp2Connected: false,
        errorMessage: err instanceof Error ? err.message : 'Erro ao ler status',
        summary: '',
      });
    } finally {
      setLoadingStatus(false);
    }
  };

  // ---------------------------------------------------------------------------

  const set = (field: keyof typeof config, value: unknown) =>
    setConfig(prev => ({ ...prev, [field]: value }));

  return (
    <div className="p-6 max-w-2xl space-y-6">
      <div>
        <h1 className="text-xl font-semibold text-gray-800">Configuração de Controladora</h1>
        <p className="text-sm text-gray-500 mt-1">
          Configure e teste a conexão com a placa/catraca SEC
        </p>
      </div>

      {/* Aviso */}
      <div className="rounded-lg border border-yellow-200 bg-yellow-50 px-4 py-3 text-sm text-yellow-800">
        Esta é a tela de configuração individual. Para gerenciar múltiplas controladoras, acesse a lista de controladoras.
      </div>

      {/* Formulário de configuração */}
      <div className="rounded-xl border border-gray-200 bg-white p-5 space-y-4">
        <h2 className="text-sm font-semibold text-gray-700">Parâmetros de Conexão</h2>

        <div className="grid grid-cols-2 gap-4">
          <FormField label="Nome" className="col-span-2">
            <input
              type="text" value={config.name} onChange={e => set('name', e.target.value)}
              placeholder="Ex: Entrada Principal"
              className={inputClass}
            />
          </FormField>

          <FormField label="Endereço IP" className="col-span-2">
            <input
              type="text" value={config.ipAddress} onChange={e => set('ipAddress', e.target.value)}
              placeholder="192.168.1.100"
              className={`${inputClass} font-mono`}
            />
          </FormField>

          <FormField label="Porta UDP">
            <input
              type="number" value={config.udpPort} onChange={e => set('udpPort', +e.target.value)}
              className={`${inputClass} font-mono`}
            />
          </FormField>

          <FormField label="Endereço Dispositivo">
            <input
              type="number" value={config.deviceAddress} onChange={e => set('deviceAddress', +e.target.value)}
              min={0} max={255}
              className={`${inputClass} font-mono`}
            />
          </FormField>

          <FormField label="Porta TCP1 (Comandos)">
            <input
              type="number" value={config.tcp1Port} onChange={e => set('tcp1Port', +e.target.value)}
              className={`${inputClass} font-mono`}
            />
          </FormField>

          <FormField label="Porta TCP2 (Monitoramento)">
            <input
              type="number" value={config.tcp2Port} onChange={e => set('tcp2Port', +e.target.value)}
              className={`${inputClass} font-mono`}
            />
          </FormField>
        </div>

        {/* Timeouts (expansível) */}
        <details>
          <summary className="text-xs text-gray-500 cursor-pointer hover:text-gray-700">
            Opções avançadas (timeouts)
          </summary>
          <div className="mt-3 grid grid-cols-3 gap-3">
            <FormField label="Timeout UDP (ms)">
              <input
                type="number" value={config.udpTimeoutMs} onChange={e => set('udpTimeoutMs', +e.target.value)}
                className={`${inputClass} font-mono`}
              />
            </FormField>
            <FormField label="Timeout TCP (ms)">
              <input
                type="number" value={config.tcpTimeoutMs} onChange={e => set('tcpTimeoutMs', +e.target.value)}
                className={`${inputClass} font-mono`}
              />
            </FormField>
            <FormField label="Keep-alive (ms)">
              <input
                type="number" value={config.keepAliveIntervalMs} onChange={e => set('keepAliveIntervalMs', +e.target.value)}
                className={`${inputClass} font-mono`}
              />
            </FormField>
          </div>
        </details>

        {/* Ações */}
        <div className="flex gap-3 pt-2">
          <button
            onClick={handleSave}
            disabled={saving}
            className="px-4 py-2 bg-blue-600 text-white text-sm rounded-lg hover:bg-blue-700 disabled:opacity-50 transition-colors"
          >
            {saving ? 'Salvando...' : 'Salvar Configuração'}
          </button>
          <button
            onClick={handleTestConnection}
            disabled={testing || !config.ipAddress}
            className="px-4 py-2 border border-gray-200 text-sm rounded-lg text-gray-700 hover:border-blue-300 hover:text-blue-600 disabled:opacity-50 transition-colors"
          >
            {testing ? 'Testando...' : 'Testar Conexão'}
          </button>
          <button
            onClick={handleReadStatus}
            disabled={loadingStatus || !config.ipAddress}
            className="px-4 py-2 border border-gray-200 text-sm rounded-lg text-gray-700 hover:border-blue-300 hover:text-blue-600 disabled:opacity-50 transition-colors"
          >
            {loadingStatus ? 'Lendo...' : 'Ler Status'}
          </button>
        </div>

        {/* Feedback de salvamento */}
        {saveMessage && (
          <p className={`text-sm ${saveMessage.type === 'success' ? 'text-green-600' : 'text-red-600'}`}>
            {saveMessage.text}
          </p>
        )}
      </div>

      {/* Resultado do teste de conexão */}
      {testResult && (
        <div className="rounded-xl border border-gray-200 bg-white p-5 space-y-3">
          <h2 className="text-sm font-semibold text-gray-700">Resultado do Teste</h2>
          <ConnectionStatusBadge
            state={testResult.state}
            udpReachable={testResult.udpReachable}
            tcp1Reachable={testResult.tcp1Reachable}
            tcp2Reachable={testResult.tcp2Reachable}
            latencyMs={testResult.udpLatencyMs}
          />
          <p className={`text-sm ${testResult.success ? 'text-green-700' : 'text-red-600'}`}>
            {testResult.message}
          </p>
          {testResult.errorDetails && (
            <details>
              <summary className="text-xs text-gray-400 cursor-pointer">Detalhes técnicos</summary>
              <pre className="mt-1 text-xs text-gray-500 bg-gray-50 p-2 rounded overflow-x-auto whitespace-pre-wrap">
                {testResult.errorDetails}
              </pre>
            </details>
          )}
          {testResult.statusSnapshot && (
            <StatusPanel status={testResult.statusSnapshot} />
          )}
        </div>
      )}

      {/* Status atual */}
      {(status || loadingStatus) && (
        <div className="rounded-xl border border-gray-200 bg-white p-5 space-y-3">
          <h2 className="text-sm font-semibold text-gray-700">Status Atual</h2>
          <StatusPanel
            status={status}
            loading={loadingStatus}
            onRefresh={handleReadStatus}
          />
        </div>
      )}
    </div>
  );
}

const inputClass = 'w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-blue-400';

function FormField({ label, children, className }: {
  label: string;
  children: React.ReactNode;
  className?: string;
}) {
  return (
    <div className={className}>
      <label className="block text-xs font-medium text-gray-600 mb-1">{label}</label>
      {children}
    </div>
  );
}
