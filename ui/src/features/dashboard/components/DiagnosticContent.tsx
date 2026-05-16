import {
  Activity,
  AlertCircle,
  CheckCircle,
  Clock,
  Database,
  FileText,
  RefreshCw,
  Server,
  Shield,
  Wifi,
  XCircle,
} from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { ipcService } from '../../../shared/services/ipc.service';

// ── Types ────────────────────────────────────────────────────────────────────

interface DbMigrations {
  passwordSalt: boolean;
  passwordHashVersion: boolean;
  comandaUsoStatus: boolean;
  comandaUsoTipoOrigem: boolean;
  controladoraAcesso: boolean;
}

interface DbInfo {
  status: 'ok' | 'error';
  latencyMs?: number;
  connectionString?: string;
  migrations?: DbMigrations;
  duplicateActiveUses?: number;
  hasUniqueIndex?: boolean;
  error?: string;
}

interface XmlInfo {
  configured: boolean;
  folder?: string;
  folderExists?: boolean;
  xmlFileCount?: number;
  lastWriteUtc?: string;
  error?: string;
}

interface RealtimeInfo {
  enabled: boolean;
  mode?: string;
  role?: string;
  serverAddress?: string;
  connectedClients?: number;
  connectedAt?: string;
  sentCount?: number;
  receivedCount?: number;
  lastEventAt?: string;
  error?: string;
}

interface UpdateInfo {
  version?: string;
  assemblyVersion?: string;
  error?: string;
}

interface LicenseInfo {
  isLicensed?: boolean;
  status?: string;
  expirationDate?: string;
  offlineGraceDays?: number;
  blocked?: boolean;
  error?: string;
}

interface DiagnosticData {
  collectedAt: string;
  database: DbInfo;
  xml: XmlInfo;
  realtime: RealtimeInfo;
  update: UpdateInfo;
  license: LicenseInfo;
}

// ── Helpers ───────────────────────────────────────────────────────────────────

function StatusIcon({ ok, warn }: { ok: boolean; warn?: boolean }) {
  if (ok) return <CheckCircle className="h-4 w-4 text-green-500" />;
  if (warn) return <AlertCircle className="h-4 w-4 text-yellow-500" />;
  return <XCircle className="h-4 w-4 text-red-500" />;
}

function Row({ label, value, ok, warn }: { label: string; value: React.ReactNode; ok?: boolean; warn?: boolean }) {
  return (
    <div className="flex items-center justify-between border-b border-gray-100 py-2 last:border-0">
      <span className="text-sm text-gray-500">{label}</span>
      <div className="flex items-center gap-2">
        <span className="text-sm font-medium text-gray-800 text-right max-w-xs truncate">{value}</span>
        {ok !== undefined && <StatusIcon ok={ok} warn={warn} />}
      </div>
    </div>
  );
}

function Section({ icon: Icon, title, children }: { icon: React.ElementType; title: string; children: React.ReactNode }) {
  return (
    <div className="rounded-xl border border-gray-200 bg-white p-4 shadow-sm">
      <div className="mb-3 flex items-center gap-2">
        <Icon className="h-5 w-5 text-blue-600" />
        <h3 className="font-semibold text-gray-700">{title}</h3>
      </div>
      {children}
    </div>
  );
}

function fmt(date: string | undefined) {
  if (!date) return '—';
  try { return new Date(date).toLocaleString('pt-BR'); } catch { return date; }
}

// ── Component ─────────────────────────────────────────────────────────────────

export function DiagnosticContent() {
  const [data, setData] = useState<DiagnosticData | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const fetch = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await ipcService.send<DiagnosticData>('getDiagnosticInfo', {});
      if (res.success && res.data) {
        setData(res.data);
      } else {
        setError(res.error ?? 'Erro ao carregar diagnóstico');
      }
    } catch {
      setError('Erro inesperado ao carregar diagnóstico');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { fetch(); }, [fetch]);

  return (
    <div className="h-full w-full overflow-y-auto bg-gray-50 p-6">
      <div className="mx-auto max-w-5xl">

        {/* Header */}
        <div className="mb-6 flex items-center justify-between">
          <div>
            <h2 className="text-2xl font-semibold text-gray-800">Diagnóstico Operacional</h2>
            <p className="mt-1 text-sm text-gray-500">
              {data ? `Coletado em ${fmt(data.collectedAt)}` : 'Carregando informações do sistema...'}
            </p>
          </div>
          <button
            onClick={fetch}
            disabled={loading}
            className="flex items-center gap-2 rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:opacity-50"
          >
            <RefreshCw className={`h-4 w-4 ${loading ? 'animate-spin' : ''}`} />
            Atualizar
          </button>
        </div>

        {error && (
          <div className="mb-4 flex items-center gap-2 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700">
            <AlertCircle className="h-4 w-4 flex-shrink-0" />
            {error}
          </div>
        )}

        {loading && !data && (
          <div className="flex items-center justify-center py-16 text-gray-400">
            <RefreshCw className="h-6 w-6 animate-spin mr-2" />
            Coletando diagnóstico...
          </div>
        )}

        {data && (
          <div className="grid grid-cols-1 gap-4 md:grid-cols-2">

            {/* Banco de dados */}
            <Section icon={Database} title="Banco de Dados">
              {data.database.status === 'error' ? (
                <div className="text-sm text-red-600">{data.database.error}</div>
              ) : (
                <>
                  <Row label="Status" value="Conectado" ok={true} />
                  <Row
                    label="Latência"
                    value={`${data.database.latencyMs} ms`}
                    ok={(data.database.latencyMs ?? 9999) < 500}
                    warn={(data.database.latencyMs ?? 0) >= 500}
                  />
                  <Row label="Connection String" value={data.database.connectionString ?? '—'} />
                  <Row
                    label="Índice único comanda_uso"
                    value={data.database.hasUniqueIndex ? 'Presente' : 'Ausente'}
                    ok={!!data.database.hasUniqueIndex}
                  />
                  <Row
                    label="Usos ativos duplicados"
                    value={data.database.duplicateActiveUses ?? 0}
                    ok={(data.database.duplicateActiveUses ?? 0) === 0}
                  />
                  {data.database.migrations && (
                    <>
                      <div className="mt-2 mb-1 text-xs font-semibold uppercase text-gray-400">Migrações</div>
                      <Row label="PasswordSalt" value={data.database.migrations.passwordSalt ? 'OK' : 'Pendente'} ok={data.database.migrations.passwordSalt} />
                      <Row label="PasswordHashVersion" value={data.database.migrations.passwordHashVersion ? 'OK' : 'Pendente'} ok={data.database.migrations.passwordHashVersion} />
                      <Row label="comanda_uso.status" value={data.database.migrations.comandaUsoStatus ? 'OK' : 'Pendente'} ok={data.database.migrations.comandaUsoStatus} />
                      <Row label="comanda_uso.tipo_origem" value={data.database.migrations.comandaUsoTipoOrigem ? 'OK' : 'Pendente'} ok={data.database.migrations.comandaUsoTipoOrigem} />
                      <Row label="controladora_acesso" value={data.database.migrations.controladoraAcesso ? 'OK' : 'Pendente'} ok={data.database.migrations.controladoraAcesso} />
                    </>
                  )}
                </>
              )}
            </Section>

            {/* XML */}
            <Section icon={FileText} title="Integração XML">
              {!data.xml.configured ? (
                <Row label="Pasta XML" value="Não configurada" ok={false} />
              ) : (
                <>
                  <Row label="Pasta configurada" value={data.xml.folder ?? '—'} />
                  <Row label="Pasta existe" value={data.xml.folderExists ? 'Sim' : 'Não'} ok={!!data.xml.folderExists} />
                  <Row label="Arquivos XML pendentes" value={data.xml.xmlFileCount ?? 0} ok={(data.xml.xmlFileCount ?? 0) === 0} />
                  <Row label="Última escrita" value={fmt(data.xml.lastWriteUtc)} />
                </>
              )}
            </Section>

            {/* Realtime */}
            <Section icon={Wifi} title="Realtime LAN">
              <Row label="Habilitado" value={data.realtime.enabled ? 'Sim' : 'Não'} ok={data.realtime.enabled} />
              {data.realtime.enabled && (
                <>
                  <Row label="Modo" value={data.realtime.mode ?? '—'} />
                  <Row label="Papel" value={data.realtime.role ?? '—'} ok={data.realtime.role === 'server' || data.realtime.role === 'client'} />
                  <Row label="Servidor" value={data.realtime.serverAddress ?? '—'} />
                  <Row label="Clientes conectados" value={data.realtime.connectedClients ?? 0} />
                  <Row label="Conectado desde" value={fmt(data.realtime.connectedAt)} />
                  <Row label="Enviados / Recebidos" value={`${data.realtime.sentCount ?? 0} / ${data.realtime.receivedCount ?? 0}`} />
                  <Row label="Último evento" value={fmt(data.realtime.lastEventAt)} />
                  {data.realtime.error && (
                    <Row label="Erro" value={data.realtime.error} ok={false} />
                  )}
                </>
              )}
            </Section>

            {/* Update / Versão */}
            <Section icon={Activity} title="Versão">
              {data.update.error ? (
                <div className="text-sm text-red-600">{data.update.error}</div>
              ) : (
                <>
                  <Row label="Versão informacional" value={data.update.version ?? '—'} />
                  <Row label="Versão do assembly" value={data.update.assemblyVersion ?? '—'} />
                </>
              )}
            </Section>

            {/* Licença */}
            <Section icon={Shield} title="Licença">
              {data.license.error ? (
                <div className="text-sm text-red-600">{data.license.error}</div>
              ) : (
                <>
                  <Row label="Status" value={data.license.status ?? '—'} ok={!!data.license.isLicensed} />
                  <Row label="Bloqueada" value={data.license.blocked ? 'Sim' : 'Não'} ok={!data.license.blocked} />
                  <Row label="Expiração" value={fmt(data.license.expirationDate)} />
                  <Row label="Grace offline" value={`${data.license.offlineGraceDays ?? 7} dias`} />
                </>
              )}
            </Section>

            {/* Horário da coleta */}
            <Section icon={Clock} title="Coleta">
              <Row label="Data/hora UTC" value={fmt(data.collectedAt)} />
              <Row label="Máquina" value={window.navigator.userAgent.includes('Win') ? 'Windows' : navigator.platform} />
            </Section>

          </div>
        )}
      </div>
    </div>
  );
}
