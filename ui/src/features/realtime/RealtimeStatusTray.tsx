import { useCallback, useEffect, useRef, useState } from 'react';
import { Activity, Check, ChevronDown, ChevronUp, Copy, RefreshCw, Server, X } from 'lucide-react';
import { realtimeService } from './realtimeService';
import { realtimeStore } from './realtimeStore';
import type { RealtimeLogEntry, RealtimeLogLevel, RealtimeRole, RealtimeStatusInfo } from './types';

// ─── helpers ────────────────────────────────────────────────────────────────

function fmtTime(iso: string | null | undefined): string {
  if (!iso) return '—';
  return new Date(iso).toLocaleTimeString('pt-BR', { hour12: false });
}

function fmtDateTime(iso: string | null | undefined): string {
  if (!iso) return '—';
  const d = new Date(iso);
  return d.toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'medium' });
}

const ROLE_LABEL: Record<RealtimeRole, string> = {
  server:       'Servidor',
  client:       'Cliente',
  connecting:   'Conectando…',
  reconnecting: 'Reconectando…',
  discovering:  'Buscando servidor…',
  error:        'Erro',
  disabled:     'Desabilitado',
};

const ROLE_DOT: Record<RealtimeRole, string> = {
  server:       'bg-green-500',
  client:       'bg-blue-400',
  connecting:   'bg-yellow-400 animate-pulse',
  reconnecting: 'bg-orange-400 animate-pulse',
  discovering:  'bg-yellow-400 animate-pulse',
  error:        'bg-red-400',
  disabled:     'bg-gray-500',
};

const ROLE_ICON_COLOR: Record<RealtimeRole, string> = {
  server:       'text-green-400',
  client:       'text-blue-400',
  connecting:   'text-yellow-400',
  reconnecting: 'text-orange-400',
  discovering:  'text-yellow-400',
  error:        'text-red-400',
  disabled:     'text-dark-400',
};

const LOG_LEVEL_COLOR: Record<RealtimeLogLevel, string> = {
  info:     'text-dark-300',
  sent:     'text-blue-400',
  received: 'text-green-400',
  error:    'text-red-400',
};

const LOG_LEVEL_PREFIX: Record<RealtimeLogLevel, string> = {
  info:     '',
  sent:     '↑ ',
  received: '↓ ',
  error:    '✕ ',
};

const TOOLTIP: Record<RealtimeRole, string> = {
  server:       'Realtime online — servidor',
  client:       'Realtime online — cliente',
  connecting:   'Realtime — conectando…',
  reconnecting: 'Realtime — reconectando ao servidor…',
  discovering:  'Realtime — buscando servidor na rede…',
  error:        'Realtime — erro de conexão',
  disabled:     'Realtime desabilitado',
};

// ─── sub-components ─────────────────────────────────────────────────────────

function Row({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="flex items-start justify-between gap-3 py-0.5">
      <span className="shrink-0 text-[11px] text-dark-400">{label}</span>
      <span className="text-right text-[11px] font-medium text-dark-100 break-all">{children}</span>
    </div>
  );
}

function StatBox({ label, value }: { label: string; value: number }) {
  return (
    <div className="flex flex-col items-center rounded-lg border border-dark-600 bg-dark-900/60 px-3 py-2">
      <span className="text-base font-bold tabular-nums text-white">{value}</span>
      <span className="text-[10px] text-dark-400">{label}</span>
    </div>
  );
}

function LogLine({ log }: { log: RealtimeLogEntry }) {
  const time = fmtTime(log.timestamp);
  const level = (log.level as RealtimeLogLevel) ?? 'info';
  return (
    <div className="flex gap-2 font-mono text-[10px] leading-relaxed">
      <span className="shrink-0 text-dark-500">[{time}]</span>
      <span className={LOG_LEVEL_COLOR[level] ?? 'text-dark-300'}>
        {LOG_LEVEL_PREFIX[level]}{log.message}
      </span>
    </div>
  );
}

// ─── main component ──────────────────────────────────────────────────────────

interface Props {
  /** 'dark' = sidebar dark bg | 'light' = white footer bg */
  variant?: 'dark' | 'light';
}

export function RealtimeStatusTray({ variant = 'dark' }: Props) {
  const [status, setStatus] = useState<RealtimeStatusInfo | null>(() => realtimeStore.getStatus());
  const [open, setOpen] = useState(false);
  const [loading, setLoading] = useState(false);
  const [showLogs, setShowLogs] = useState(false);
  const [copied, setCopied] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);

  // ── subscribe to push updates + initial fetch ─────────────────────────────
  const fetchStatus = useCallback(async () => {
    try {
      const s = await realtimeService.getStatus();
      // Populate the store so other subscribers (and this component) stay in sync
      realtimeStore.setStatus(s);
    } catch {
      // experimental — silent failure
    }
  }, []);

  useEffect(() => {
    fetchStatus(); // seed initial state
    return realtimeStore.onStatus(setStatus); // reactive updates via push
  }, [fetchStatus]);

  // ── click-outside ─────────────────────────────────────────────────────────
  useEffect(() => {
    if (!open) return;
    const handler = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    document.addEventListener('mousedown', handler);
    return () => document.removeEventListener('mousedown', handler);
  }, [open]);

  // ── actions ───────────────────────────────────────────────────────────────
  const handleRefresh = async () => {
    setLoading(true);
    await fetchStatus();
    setLoading(false);
  };

  const handleCopy = () => {
    if (!status) return;
    navigator.clipboard.writeText(JSON.stringify(status, null, 2)).then(() => {
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    });
  };

  // ── guard ─────────────────────────────────────────────────────────────────
  if (!status || !status.enabled) return null;

  const role = status.role;

  // ── icon button styles ────────────────────────────────────────────────────
  const btnBase =
    'relative flex items-center justify-center rounded-md p-1.5 transition-colors duration-150 focus:outline-none';
  const btnDark  = 'text-dark-400 hover:bg-white/10 hover:text-dark-200';
  const btnLight = 'text-gray-400 hover:bg-gray-100 hover:text-gray-600';
  const btnCls   = `${btnBase} ${variant === 'light' ? btnLight : btnDark}`;

  // sidebar (dark) → popover abre para a direita (left-0)
  // footer (light)  → popover abre para a esquerda (right-0)
  const popoverAlign = variant === 'dark' ? 'left-0' : 'right-0';

  return (
    <div ref={containerRef} className="relative">
      {/* ── tray icon ── */}
      <button
        type="button"
        title={TOOLTIP[role]}
        aria-label="Status do servidor realtime"
        onClick={() => setOpen(o => !o)}
        className={btnCls}
      >
        <Server className={`h-3.5 w-3.5 ${ROLE_ICON_COLOR[role]}`} />
        {/* state dot — bottom-right corner of the icon */}
        <span
          className={`absolute bottom-1 right-1 h-1.5 w-1.5 rounded-full ring-1 ${
            variant === 'light' ? 'ring-white' : 'ring-dark-900'
          } ${ROLE_DOT[role]}`}
        />
      </button>

      {/* ── popover ── */}
      {open && (
        <div
          className={`absolute bottom-full ${popoverAlign} z-50 mb-2 w-72 overflow-hidden rounded-xl border border-dark-600 bg-dark-800 shadow-2xl ring-1 ring-black/20`}
          style={{ minWidth: '17rem' }}
        >
          {/* header */}
          <div className="flex items-center justify-between border-b border-dark-700 px-4 py-2.5">
            <div className="flex items-center gap-2">
              <Server className="h-4 w-4 text-primary-400" />
              <span className="text-sm font-semibold text-white">Servidor em tempo real</span>
            </div>
            <button
              type="button"
              onClick={() => setOpen(false)}
              className="rounded p-0.5 text-dark-400 hover:text-white"
              aria-label="Fechar"
            >
              <X className="h-3.5 w-3.5" />
            </button>
          </div>

          {/* status section */}
          <div className="px-4 py-3 space-y-0.5">
            <div className="flex items-center justify-between py-0.5">
              <span className="text-[11px] text-dark-400">Estado</span>
              <span className={`inline-flex items-center gap-1.5 text-[11px] font-medium ${ROLE_ICON_COLOR[role]}`}>
                <span className={`h-1.5 w-1.5 rounded-full ${ROLE_DOT[role]}`} />
                {role === 'server' || role === 'client' ? 'Online' : ROLE_LABEL[role]}
              </span>
            </div>

            <Row label="Papel">{ROLE_LABEL[role]}</Row>
            <Row label="IP local">{status.localIp ?? '—'}</Row>
            <Row label="Porta">{status.port}</Row>

            {role === 'server' && (
              <Row label="Clientes conectados">{status.connectedClients}</Row>
            )}
            {role === 'client' && (
              <Row label="Servidor">{status.serverAddress ?? '—'}</Row>
            )}

            <Row label="Modo">Descoberta automática (UDP)</Row>

            {status.connectedAt && (
              <Row label="Conectado em">{fmtDateTime(status.connectedAt)}</Row>
            )}
            {status.error && (
              <Row label="Último erro">
                <span className="text-red-400">{status.error}</span>
              </Row>
            )}
            {status.suggestion && (
              <div className="mt-1.5 rounded-md border border-yellow-500/20 bg-yellow-500/10 px-2.5 py-1.5">
                <p className="text-[10px] leading-relaxed text-yellow-300">{status.suggestion}</p>
              </div>
            )}
          </div>

          {/* stats */}
          <div className="grid grid-cols-2 gap-2 border-t border-dark-700 px-4 py-3">
            <StatBox label="Enviados" value={status.sentEventsCount} />
            <StatBox label="Recebidos" value={status.receivedEventsCount} />
          </div>

          {status.lastEventAt && (
            <div className="border-t border-dark-700 px-4 py-2">
              <Row label="Último evento">{fmtDateTime(status.lastEventAt)}</Row>
            </div>
          )}

          {/* logs toggle */}
          <div className="border-t border-dark-700">
            <button
              type="button"
              onClick={() => setShowLogs(s => !s)}
              className="flex w-full items-center justify-between px-4 py-2 text-[11px] text-dark-300 hover:bg-white/5 transition-colors"
            >
              <span className="flex items-center gap-1.5">
                <Activity className="h-3 w-3" />
                Logs recentes ({status.recentLogs.length})
              </span>
              {showLogs ? (
                <ChevronUp className="h-3.5 w-3.5" />
              ) : (
                <ChevronDown className="h-3.5 w-3.5" />
              )}
            </button>

            {showLogs && (
              <div className="max-h-36 overflow-y-auto bg-dark-900/60 px-4 py-2 space-y-0.5">
                {status.recentLogs.length === 0 ? (
                  <p className="text-[10px] text-dark-500 italic">Nenhum log disponível.</p>
                ) : (
                  [...status.recentLogs].reverse().map((log, i) => (
                    <LogLine key={i} log={log} />
                  ))
                )}
              </div>
            )}
          </div>

          {/* actions */}
          <div className="flex items-center gap-2 border-t border-dark-700 px-4 py-2.5">
            <button
              type="button"
              onClick={handleRefresh}
              disabled={loading}
              className="flex items-center gap-1.5 rounded-md border border-dark-600 bg-dark-700 px-2.5 py-1 text-[11px] text-dark-200 hover:bg-dark-600 disabled:opacity-50 transition-colors"
            >
              <RefreshCw className={`h-3 w-3 ${loading ? 'animate-spin' : ''}`} />
              Recarregar
            </button>

            <button
              type="button"
              onClick={handleCopy}
              className="flex items-center gap-1.5 rounded-md border border-dark-600 bg-dark-700 px-2.5 py-1 text-[11px] text-dark-200 hover:bg-dark-600 transition-colors"
            >
              {copied ? (
                <Check className="h-3 w-3 text-green-400" />
              ) : (
                <Copy className="h-3 w-3" />
              )}
              {copied ? 'Copiado!' : 'Copiar diagnóstico'}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
