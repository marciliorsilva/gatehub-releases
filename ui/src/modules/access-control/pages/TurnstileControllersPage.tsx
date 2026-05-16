import { useState, useEffect, useCallback } from 'react';
import type { TurnstileConfig, ConnectionTestResult } from '../types';
import { accessControlService } from '../services/accessControlService';
import { ConnectionStatusBadge } from '../components/ConnectionStatusBadge';

interface ControllerRow extends TurnstileConfig {
  lastTest?: ConnectionTestResult | null;
  testing?: boolean;
}

export function TurnstileControllersPage() {
  const [controllers, setControllers] = useState<ControllerRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [showNewForm, setShowNewForm] = useState(false);

  const loadConfigs = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const configs = await accessControlService.getConfigs();
      setControllers(configs.map(c => ({ ...c, lastTest: null })));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao carregar controladoras');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadConfigs();
  }, [loadConfigs]);

  const handleTestConnection = async (id: number) => {
    setControllers(prev =>
      prev.map(c => c.id === id ? { ...c, testing: true } : c)
    );
    try {
      const config = controllers.find(c => c.id === id)!;
      const result = await accessControlService.testConnection(config);
      setControllers(prev =>
        prev.map(c => c.id === id ? { ...c, lastTest: result, testing: false } : c)
      );
    } catch (err) {
      setControllers(prev =>
        prev.map(c => c.id === id ? {
          ...c,
          testing: false,
          lastTest: {
            success: false,
            state: 'Disconnected',
            udpReachable: false,
            tcp1Reachable: false,
            tcp2Reachable: false,
            message: err instanceof Error ? err.message : 'Erro',
            testedAt: new Date().toISOString(),
          }
        } : c)
      );
    }
  };

  return (
    <div className="p-6 space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-xl font-semibold text-gray-800">Controladoras / Catracas</h1>
          <p className="text-sm text-gray-500 mt-1">
            Gerencie as controladoras SEC cadastradas no sistema
          </p>
        </div>
        <button
          onClick={() => setShowNewForm(true)}
          className="px-4 py-2 bg-blue-600 text-white text-sm rounded-lg hover:bg-blue-700 transition-colors"
        >
          + Nova Controladora
        </button>
      </div>

      {/* Aviso de módulo em desenvolvimento */}
      <div className="rounded-lg border border-yellow-200 bg-yellow-50 px-4 py-3 text-sm text-yellow-800">
        Módulo de controle de acesso em desenvolvimento. Funcionalidades básicas disponíveis para testes.
      </div>

      {/* Erro */}
      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          {error}
          <button onClick={loadConfigs} className="ml-2 underline hover:no-underline">
            Tentar novamente
          </button>
        </div>
      )}

      {/* Loading */}
      {loading && (
        <div className="text-center py-8 text-sm text-gray-500">
          <div className="w-6 h-6 border-2 border-blue-500 border-t-transparent rounded-full animate-spin mx-auto mb-2" />
          Carregando controladoras...
        </div>
      )}

      {/* Lista vazia */}
      {!loading && !error && controllers.length === 0 && (
        <div className="text-center py-12 border border-dashed border-gray-300 rounded-xl">
          <p className="text-gray-500 text-sm">Nenhuma controladora cadastrada.</p>
          <button
            onClick={() => setShowNewForm(true)}
            className="mt-3 text-sm text-blue-600 hover:underline"
          >
            Cadastrar primeira controladora
          </button>
        </div>
      )}

      {/* Tabela de controladoras */}
      {!loading && controllers.length > 0 && (
        <div className="overflow-x-auto rounded-lg border border-gray-200">
          <table className="w-full text-sm">
            <thead className="bg-gray-50 border-b border-gray-200">
              <tr>
                <th className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">Nome</th>
                <th className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">Endereço</th>
                <th className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">Portas</th>
                <th className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">Status</th>
                <th className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">Ações</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {controllers.map(ctrl => (
                <tr key={ctrl.id} className="hover:bg-gray-50 transition-colors">
                  <td className="px-4 py-3">
                    <p className="font-medium text-gray-800">{ctrl.name}</p>
                    {ctrl.description && (
                      <p className="text-xs text-gray-400">{ctrl.description}</p>
                    )}
                  </td>
                  <td className="px-4 py-3 font-mono text-xs text-gray-600">
                    {ctrl.ipAddress}
                  </td>
                  <td className="px-4 py-3 text-xs text-gray-500">
                    UDP:{ctrl.udpPort} TCP1:{ctrl.tcp1Port} TCP2:{ctrl.tcp2Port}
                  </td>
                  <td className="px-4 py-3">
                    <ConnectionStatusBadge
                      state={ctrl.lastTest?.state ?? null}
                      udpReachable={ctrl.lastTest?.udpReachable}
                      tcp1Reachable={ctrl.lastTest?.tcp1Reachable}
                      tcp2Reachable={ctrl.lastTest?.tcp2Reachable}
                      latencyMs={ctrl.lastTest?.udpLatencyMs}
                    />
                  </td>
                  <td className="px-4 py-3">
                    <button
                      onClick={() => handleTestConnection(ctrl.id)}
                      disabled={ctrl.testing}
                      className="text-xs px-3 py-1.5 rounded-md border border-gray-200 text-gray-600 hover:border-blue-300 hover:text-blue-600 disabled:opacity-50 transition-colors"
                    >
                      {ctrl.testing ? 'Testando...' : 'Testar'}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Formulário novo (stub — será expandido) */}
      {showNewForm && (
        <NewControllerForm
          onClose={() => setShowNewForm(false)}
          onSaved={() => { setShowNewForm(false); loadConfigs(); }}
        />
      )}
    </div>
  );
}

// ---------------------------------------------------------------------------
// Formulário inline de cadastro rápido
// ---------------------------------------------------------------------------

function NewControllerForm({ onClose, onSaved }: { onClose: () => void; onSaved: () => void }) {
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [form, setForm] = useState({
    name: '',
    description: '',
    ipAddress: '',
    udpPort: 4370,
    tcp1Port: 4000,
    tcp2Port: 4001,
    deviceAddress: 1,
  });

  const handleSave = async () => {
    if (!form.name.trim() || !form.ipAddress.trim()) {
      setError('Nome e endereço IP são obrigatórios.');
      return;
    }
    setSaving(true);
    setError(null);
    try {
      await accessControlService.saveConfig({
        id: 0,
        ...form,
        udpTimeoutMs: 3000,
        tcpTimeoutMs: 5000,
        keepAliveIntervalMs: 10000,
        enabled: true,
      });
      onSaved();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao salvar');
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 bg-black/30 flex items-center justify-center z-50">
      <div className="bg-white rounded-xl shadow-xl w-full max-w-md mx-4 p-6 space-y-4">
        <div className="flex items-center justify-between">
          <h2 className="text-base font-semibold text-gray-800">Nova Controladora</h2>
          <button onClick={onClose} className="text-gray-400 hover:text-gray-600 text-xl leading-none">&times;</button>
        </div>

        {error && (
          <div className="text-sm text-red-600 bg-red-50 rounded px-3 py-2">{error}</div>
        )}

        <div className="space-y-3">
          <Field label="Nome *">
            <input
              type="text" value={form.name} onChange={e => setForm(p => ({ ...p, name: e.target.value }))}
              placeholder="Ex: Entrada Principal"
              className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-blue-400"
            />
          </Field>
          <Field label="Descrição">
            <input
              type="text" value={form.description} onChange={e => setForm(p => ({ ...p, description: e.target.value }))}
              placeholder="Opcional"
              className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-blue-400"
            />
          </Field>
          <Field label="IP da Controladora *">
            <input
              type="text" value={form.ipAddress} onChange={e => setForm(p => ({ ...p, ipAddress: e.target.value }))}
              placeholder="192.168.1.100"
              className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm font-mono focus:outline-none focus:ring-1 focus:ring-blue-400"
            />
          </Field>
          <div className="grid grid-cols-3 gap-2">
            <Field label="UDP">
              <input
                type="number" value={form.udpPort} onChange={e => setForm(p => ({ ...p, udpPort: +e.target.value }))}
                className="w-full border border-gray-200 rounded-lg px-2 py-2 text-sm font-mono focus:outline-none focus:ring-1 focus:ring-blue-400"
              />
            </Field>
            <Field label="TCP1">
              <input
                type="number" value={form.tcp1Port} onChange={e => setForm(p => ({ ...p, tcp1Port: +e.target.value }))}
                className="w-full border border-gray-200 rounded-lg px-2 py-2 text-sm font-mono focus:outline-none focus:ring-1 focus:ring-blue-400"
              />
            </Field>
            <Field label="TCP2">
              <input
                type="number" value={form.tcp2Port} onChange={e => setForm(p => ({ ...p, tcp2Port: +e.target.value }))}
                className="w-full border border-gray-200 rounded-lg px-2 py-2 text-sm font-mono focus:outline-none focus:ring-1 focus:ring-blue-400"
              />
            </Field>
          </div>
        </div>

        <div className="flex gap-2 pt-2">
          <button
            onClick={handleSave}
            disabled={saving}
            className="flex-1 py-2 bg-blue-600 text-white text-sm rounded-lg hover:bg-blue-700 disabled:opacity-50 transition-colors"
          >
            {saving ? 'Salvando...' : 'Salvar'}
          </button>
          <button
            onClick={onClose}
            className="px-4 py-2 border border-gray-200 text-sm rounded-lg text-gray-600 hover:bg-gray-50 transition-colors"
          >
            Cancelar
          </button>
        </div>
      </div>
    </div>
  );
}

function Field({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div>
      <label className="block text-xs font-medium text-gray-600 mb-1">{label}</label>
      {children}
    </div>
  );
}
