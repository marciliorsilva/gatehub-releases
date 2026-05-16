import { AlertCircle, AlertTriangle, ChevronDown, ChevronRight, FileText, Info, RefreshCw, Skull, Trash2 } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { ipcService } from '../../../shared/services/ipc.service';

interface LogEntry {
  timestamp: string;
  level: string;
  threadId: string;
  source: string;
  message: string;
  stackTrace: string;
  logFile: string;
}

interface LogsResponse {
  entries: LogEntry[];
  totalEntries: number;
  logFiles: string[];
  serilogDirectory: string;
  simpleDirectory: string;
}

type LevelFilter = '' | 'ERR' | 'WRN' | 'INF' | 'DBG' | 'FTL';

const LEVEL_STYLES: Record<string, { bg: string; text: string; icon: React.ElementType }> = {
  ERR: { bg: 'bg-red-100', text: 'text-red-700', icon: AlertCircle },
  FTL: { bg: 'bg-red-200', text: 'text-red-900', icon: Skull },
  WRN: { bg: 'bg-yellow-100', text: 'text-yellow-700', icon: AlertTriangle },
  INF: { bg: 'bg-blue-50', text: 'text-blue-700', icon: Info },
  DBG: { bg: 'bg-gray-100', text: 'text-gray-600', icon: FileText },
};

function levelStyle(level: string) {
  return LEVEL_STYLES[level] ?? LEVEL_STYLES['DBG'];
}

export function SystemLogsContent() {
  const [entries, setEntries] = useState<LogEntry[]>([]);
  const [totalEntries, setTotalEntries] = useState(0);
  const [logFiles, setLogFiles] = useState<string[]>([]);
  const [filterLevel, setFilterLevel] = useState<LevelFilter>('ERR');
  const [filterDate, setFilterDate] = useState('');
  const [loading, setLoading] = useState(false);
  const [clearing, setClearing] = useState(false);
  const [confirmClear, setConfirmClear] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [expandedRows, setExpandedRows] = useState<Set<number>>(new Set());

  const fetchLogs = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await ipcService.send<LogsResponse>('getSystemLogs', {
        maxEntries: 500,
        filterLevel: filterLevel || undefined,
        filterDate: filterDate || undefined,
      });
      if (res.success && res.data) {
        setEntries(res.data.entries);
        setTotalEntries(res.data.totalEntries);
        setLogFiles(res.data.logFiles);
      } else {
        setError(res.error ?? 'Erro ao carregar logs');
      }
    } catch (e) {
      setError('Erro inesperado ao carregar logs');
    } finally {
      setLoading(false);
    }
  }, [filterLevel, filterDate]);

  useEffect(() => {
    fetchLogs();
  }, [fetchLogs]);

  const handleClearLogs = useCallback(async () => {
    setConfirmClear(false);
    setClearing(true);
    setError(null);
    try {
      const res = await ipcService.send<{ deleted: number; errors: string[] }>('clearSystemLogs', {});
      if (res.success) {
        setEntries([]);
        setTotalEntries(0);
        setLogFiles([]);
      } else {
        setError(res.error ?? 'Erro ao apagar logs');
      }
    } catch {
      setError('Erro inesperado ao apagar logs');
    } finally {
      setClearing(false);
    }
  }, []);

  const toggleRow = (idx: number) => {
    setExpandedRows(prev => {
      const next = new Set(prev);
      next.has(idx) ? next.delete(idx) : next.add(idx);
      return next;
    });
  };

  const today = new Date().toISOString().slice(0, 10);

  return (
    <div className="h-full w-full overflow-y-auto bg-gray-50 p-6">
      <div className="max-w-6xl mx-auto">
        <div className="mb-6 flex items-center justify-between">
          <div>
            <h2 className="text-2xl font-semibold text-gray-800">Logs do Sistema</h2>
            <p className="mt-1 text-gray-500">Registros de erro e eventos do backend</p>
          </div>
          <div className="flex items-center gap-2">
            <button
              onClick={fetchLogs}
              disabled={loading || clearing}
              className="flex items-center gap-2 rounded-lg bg-primary-600 px-4 py-2 text-sm font-medium text-white hover:bg-primary-700 disabled:opacity-50"
            >
              <RefreshCw className={`h-4 w-4 ${loading ? 'animate-spin' : ''}`} />
              Atualizar
            </button>
            <button
              onClick={() => setConfirmClear(true)}
              disabled={loading || clearing}
              className="flex items-center gap-2 rounded-lg border border-red-300 bg-white px-4 py-2 text-sm font-medium text-red-600 hover:bg-red-50 disabled:opacity-50"
            >
              <Trash2 className={`h-4 w-4 ${clearing ? 'animate-pulse' : ''}`} />
              Apagar logs
            </button>
          </div>
        </div>

        {/* Filtros */}
        <div className="mb-4 flex flex-wrap gap-3">
          <div className="flex items-center gap-2">
            <label className="text-sm text-gray-600">Nível:</label>
            <select
              value={filterLevel}
              onChange={e => setFilterLevel(e.target.value as LevelFilter)}
              className="rounded-lg border border-gray-200 bg-white px-3 py-1.5 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-primary-500"
            >
              <option value="">Todos</option>
              <option value="ERR">Erro (ERR)</option>
              <option value="FTL">Fatal (FTL)</option>
              <option value="WRN">Aviso (WRN)</option>
              <option value="INF">Info (INF)</option>
              <option value="DBG">Debug (DBG)</option>
            </select>
          </div>
          <div className="flex items-center gap-2">
            <label className="text-sm text-gray-600">Data:</label>
            <input
              type="date"
              max={today}
              value={filterDate}
              onChange={e => setFilterDate(e.target.value)}
              className="rounded-lg border border-gray-200 bg-white px-3 py-1.5 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-primary-500"
            />
            {filterDate && (
              <button
                onClick={() => setFilterDate('')}
                className="text-xs text-gray-400 hover:text-gray-600"
              >
                Limpar
              </button>
            )}
          </div>
          {totalEntries > 0 && (
            <span className="ml-auto self-center text-sm text-gray-500">
              {entries.length} de {totalEntries} registros
            </span>
          )}
        </div>

        {/* Arquivos detectados */}
        {logFiles.length > 0 && (
          <div className="mb-4 rounded-lg border border-gray-200 bg-white px-4 py-3 shadow-sm">
            <p className="mb-1 text-xs font-medium uppercase tracking-wide text-gray-400">Arquivos de log encontrados</p>
            <div className="flex flex-wrap gap-2">
              {logFiles.map(f => (
                <span key={f} className="rounded bg-gray-100 px-2 py-0.5 font-mono text-xs text-gray-600">{f}</span>
              ))}
            </div>
          </div>
        )}

        {/* Estado de erro */}
        {error && (
          <div className="mb-4 flex items-center gap-3 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
            <AlertCircle className="h-4 w-4 flex-shrink-0" />
            {error}
          </div>
        )}

        {/* Tabela */}
        <div className="rounded-xl border border-gray-200 bg-white shadow-sm overflow-hidden">
          {entries.length === 0 && !loading ? (
            <div className="flex flex-col items-center justify-center py-16 text-gray-400">
              <FileText className="mb-3 h-10 w-10 opacity-40" />
              <p className="text-sm font-medium">Nenhum registro encontrado</p>
              <p className="mt-1 text-xs">Ajuste os filtros ou aguarde novos eventos</p>
            </div>
          ) : (
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-gray-100 bg-gray-50 text-left text-xs font-medium uppercase tracking-wide text-gray-500">
                  <th className="w-6 px-3 py-3"></th>
                  <th className="px-3 py-3">Timestamp</th>
                  <th className="px-3 py-3">Nível</th>
                  <th className="px-3 py-3">Fonte</th>
                  <th className="px-4 py-3">Mensagem</th>
                  <th className="px-3 py-3">Arquivo</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-50">
                {entries.map((entry, idx) => {
                  const style = levelStyle(entry.level);
                  const LevelIcon = style.icon;
                  const expanded = expandedRows.has(idx);
                  const hasStack = !!entry.stackTrace;

                  return (
                    <>
                      <tr
                        key={idx}
                        onClick={() => hasStack && toggleRow(idx)}
                        className={`transition-colors ${hasStack ? 'cursor-pointer hover:bg-gray-50' : ''} ${expanded ? 'bg-gray-50' : ''}`}
                      >
                        <td className="px-3 py-2 text-gray-300">
                          {hasStack && (
                            expanded
                              ? <ChevronDown className="h-3.5 w-3.5 text-gray-400" />
                              : <ChevronRight className="h-3.5 w-3.5 text-gray-400" />
                          )}
                        </td>
                        <td className="whitespace-nowrap px-3 py-2 font-mono text-xs text-gray-500">
                          {entry.timestamp}
                        </td>
                        <td className="px-3 py-2">
                          <span className={`inline-flex items-center gap-1 rounded px-2 py-0.5 text-xs font-semibold ${style.bg} ${style.text}`}>
                            <LevelIcon className="h-3 w-3" />
                            {entry.level}
                          </span>
                        </td>
                        <td className="max-w-[140px] truncate px-3 py-2 font-mono text-xs text-gray-500" title={entry.source}>
                          {entry.source || '—'}
                        </td>
                        <td className="max-w-xs px-4 py-2 text-gray-700">
                          <span className={`${!expanded ? 'line-clamp-2' : ''}`}>{entry.message}</span>
                        </td>
                        <td className="whitespace-nowrap px-3 py-2 font-mono text-xs text-gray-400">
                          {entry.logFile}
                        </td>
                      </tr>
                      {expanded && hasStack && (
                        <tr key={`stack-${idx}`} className="bg-gray-50">
                          <td colSpan={6} className="px-6 pb-3 pt-0">
                            <pre className="overflow-x-auto rounded bg-gray-900 p-3 font-mono text-xs leading-relaxed text-gray-200 whitespace-pre-wrap break-all">
                              {entry.stackTrace}
                            </pre>
                          </td>
                        </tr>
                      )}
                    </>
                  );
                })}
              </tbody>
            </table>
          )}
        </div>
      </div>

      {/* Confirm clear dialog */}
      {confirmClear && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50">
          <div className="w-full max-w-sm rounded-xl bg-white p-6 shadow-2xl">
            <div className="mb-3 flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-full bg-red-100">
                <Trash2 className="h-5 w-5 text-red-600" />
              </div>
              <h3 className="font-semibold text-gray-800">Apagar todos os logs?</h3>
            </div>
            <p className="mb-5 text-sm text-gray-500">
              Esta ação remove todos os arquivos de log (.txt e .log) desta máquina. Não é possível desfazer.
            </p>
            <div className="flex justify-end gap-3">
              <button
                onClick={() => setConfirmClear(false)}
                className="rounded-lg border border-gray-200 px-4 py-2 text-sm font-medium text-gray-600 hover:bg-gray-50"
              >
                Cancelar
              </button>
              <button
                onClick={handleClearLogs}
                className="rounded-lg bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-700"
              >
                Apagar
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
