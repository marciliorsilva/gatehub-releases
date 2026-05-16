import { useState, useEffect, useCallback } from 'react';
import { Settings } from 'lucide-react';
import { labService } from '../services/labService';
import { NovaControladoraModal } from '../components/NovaControladoraModal';
import { XmlConfigModal } from '../components/XmlConfigModal';
import { ControladoraList } from '../components/ControladoraList';
import { ControladoraDetails } from '../components/ControladoraDetails';
import type { Controladora, ServerStatus } from '../types';

// =============================================================================
// LabConsolePage — Gestão de Controladoras (multi-sessão)
//
// Layout:
//   ┌─ top bar (full width, dark) ──────────────────────────────────────────┐
//   │  MH Controladoras                                         v1.0.1      │
//   ├─ sidebar (dark, 248px) ──────┬─ main (light) ─────────────────────────┤
//   │  CONTROLADORAS               │  banners                               │
//   │  [search]                    │  ControladoraDetails ou EmptyState     │
//   │  [+ Nova Controladora]       │                                        │
//   │  lista...                    │                                        │
//   │  ──                          │                                        │
//   │  footer                      │                                        │
//   └──────────────────────────────┴────────────────────────────────────────┘
// =============================================================================

export function LabConsolePage() {
  // ── Controladoras ───────────────────────────────────────────────────────────
  const [controladoras, setControladoras] = useState<Controladora[]>([]);
  const [selectedId,    setSelectedId]    = useState<string | null>(null);
  const [dbError,       setDbError]       = useState<string | null>(null);

  // ── Sessões ativas (multi-sessão) ───────────────────────────────────────────
  const [activeSessions,  setActiveSessions]  = useState<Record<string, ServerStatus>>({});
  const [sessionLoading,  setSessionLoading]  = useState<Record<string, boolean>>({});
  const [sessionError,    setSessionError]    = useState<string | null>(null);
  const [sessionMessage,  setSessionMessage]  = useState<string | null>(null);

  // ── Modal de formulário ─────────────────────────────────────────────────────
  const [formOpen,   setFormOpen]   = useState(false);
  const [editingId,  setEditingId]  = useState<string | null>(null);
  const [formError,  setFormError]  = useState<string | null>(null);

  // ── Modal de config XML ─────────────────────────────────────────────────────
  const [xmlConfigOpen, setXmlConfigOpen] = useState(false);

  // ── Busca na sidebar ────────────────────────────────────────────────────────
  const [searchQuery, setSearchQuery] = useState('');

  const selected    = controladoras.find(c => c.id === selectedId) ?? null;
  const editingCtrl = editingId ? controladoras.find(c => c.id === editingId) : undefined;

  const filteredControladoras = searchQuery.trim()
    ? controladoras.filter(c =>
        c.descricao.toLowerCase().includes(searchQuery.toLowerCase()) ||
        c.ipAddress.includes(searchQuery)
      )
    : controladoras;

  // ── Carregar controladoras e restaurar sessões ativas ───────────────────────
  const loadControladoras = useCallback(async () => {
    setDbError(null);
    try {
      const list = await labService.listControladoras();
      setControladoras(list);
      const restored: Record<string, ServerStatus> = {};
      await Promise.all(list.map(async c => {
        try {
          const s = await labService.getServerStatus(c.id);
          if (s.running) restored[c.id] = s;
        } catch { /* silencioso */ }
      }));
      if (Object.keys(restored).length > 0) setActiveSessions(restored);
    } catch (e) {
      setDbError(e instanceof Error ? e.message : String(e));
    }
  }, []);

  useEffect(() => { loadControladoras(); }, [loadControladoras]);

  // ── Poll de status de todas as sessões ativas ───────────────────────────────
  useEffect(() => {
    const activeIds = Object.keys(activeSessions);
    if (activeIds.length === 0) return;
    const id = window.setInterval(async () => {
      for (const cid of activeIds) {
        try {
          const s = await labService.getServerStatus(cid);
          setActiveSessions(prev => {
            if (!s.running) {
              if (s.lastError && prev[cid]) {
                const ctrl = controladoras.find(c => c.id === cid);
                setSessionError(`Servidor "${ctrl?.descricao ?? cid}" parou: ${s.lastError}`);
              }
              const next = { ...prev }; delete next[cid]; return next;
            }
            return { ...prev, [cid]: s };
          });
        } catch { /* silencioso */ }
      }
    }, 2000);
    return () => clearInterval(id);
  }, [activeSessions, controladoras]);

  // ── Helpers ─────────────────────────────────────────────────────────────────
  function setLoading(id: string, loading: boolean) {
    setSessionLoading(prev => ({ ...prev, [id]: loading }));
  }

  // ── Handlers CRUD ───────────────────────────────────────────────────────────
  async function handleAddOrEdit(c: Controladora) {
    setFormError(null);
    try {
      if (editingId) {
        await labService.updateControladora(c);
        setControladoras(prev => prev.map(x => x.id === editingId ? c : x));
        setFormOpen(false);
        setEditingId(null);
        setSessionMessage(`Controladora "${c.descricao}" atualizada.`);
        setTimeout(() => setSessionMessage(null), 4000);
      } else {
        const created = await labService.createControladora(c);
        setControladoras(prev => [...prev, created]);
        if (!selectedId) setSelectedId(created.id);
        setFormOpen(false);
        setEditingId(null);
      }
    } catch (e) {
      // Erro permanece no modal — não fecha
      setFormError(e instanceof Error ? e.message : String(e));
    }
  }

  function handleEdit(id: string) {
    setEditingId(id);
    setFormOpen(true);
  }

  async function handleDelete(id: string) {
    if (activeSessions[id]) await handleStopServer(id);
    try {
      await labService.deleteControladora(id);
      setControladoras(prev => prev.filter(c => c.id !== id));
      if (selectedId === id) setSelectedId(null);
    } catch (e) {
      setSessionError(e instanceof Error ? e.message : String(e));
    }
  }

  // ── Handlers Servidor ───────────────────────────────────────────────────────
  async function handleStartServer(id: string) {
    const ctrl = controladoras.find(c => c.id === id);
    if (!ctrl) return;
    setLoading(id, true);
    setSessionError(null);
    try {
      const s = await labService.startServer(id, {
        ipAddress: ctrl.ipAddress,
        udpPort:   ctrl.udpPort,
        tcp1Port:  ctrl.tcp1Port,
        tcp2Port:  ctrl.tcp2Port,
      });
      setActiveSessions(prev => ({ ...prev, [id]: s }));
      setSessionMessage(`Conectando à controladora "${ctrl.descricao}"...`);
      setTimeout(() => setSessionMessage(null), 4000);
    } catch (e) {
      setSessionError(`Falha ao conectar "${ctrl.descricao}": ${e instanceof Error ? e.message : String(e)}`);
    } finally {
      setLoading(id, false);
    }
  }

  async function handleStopServer(id: string) {
    const ctrl = controladoras.find(c => c.id === id);
    setLoading(id, true);
    setSessionError(null);
    try {
      await labService.stopServer(id);
      setActiveSessions(prev => { const next = { ...prev }; delete next[id]; return next; });
      labService.clearEvents(id).catch(() => {});
      labService.clearXmlEvents(id).catch(() => {});
      if (ctrl) {
        setSessionMessage(`"${ctrl.descricao}" desconectada.`);
        setTimeout(() => setSessionMessage(null), 3000);
      }
    } catch (e) {
      setSessionError(e instanceof Error ? e.message : String(e));
    } finally {
      setLoading(id, false);
    }
  }

  const activeSessIds: Record<string, boolean> = Object.fromEntries(
    Object.entries(activeSessions).map(([k, v]) => [k, v.running])
  );
  const activeCount = Object.keys(activeSessions).length;

  // ── Render ──────────────────────────────────────────────────────────────────
  return (
    <div style={s.page}>
      <style>{`
        @keyframes pulse-green {
          0%   { box-shadow: 0 0 0 0 rgba(34,197,94,.6); }
          70%  { box-shadow: 0 0 0 8px rgba(34,197,94,0); }
          100% { box-shadow: 0 0 0 0 rgba(34,197,94,0); }
        }
        .sidebar-item:hover { background-color: rgba(255,255,255,0.05) !important; }
        .new-ctrl-btn:hover { opacity: 0.88; }
        .search-input::placeholder { color: #475569; }
        .search-input:focus { border-color: rgba(246,196,0,0.5) !important; outline: none; }
        .xml-config-btn:hover { background-color: rgba(255,255,255,0.08) !important; }
      `}</style>

      {/* Modal de formulário */}
      {formOpen && (
        <NovaControladoraModal
          initial={editingCtrl}
          error={formError}
          onSubmit={handleAddOrEdit}
          onClose={() => { setFormOpen(false); setEditingId(null); setFormError(null); }}
        />
      )}

      {/* Modal de configuração de pasta XML */}
      {xmlConfigOpen && (
        <XmlConfigModal onClose={() => setXmlConfigOpen(false)} />
      )}

      {/* ── Layout: sidebar + main ── */}
      <div style={s.split}>

        {/* Sidebar escura */}
        <aside style={s.sidebar}>

          <div style={s.sidebarTop}>
            {/* Seção */}
            <div style={s.sidebarSection}>
              <span style={s.sidebarLabel}>CONTROLADORAS</span>
              <button
                className="xml-config-btn"
                style={s.xmlConfigBtn}
                onClick={() => setXmlConfigOpen(true)}
                title="Configurar pasta de arquivos XML"
              >
                <Settings size={14} color="#64748b" strokeWidth={1.8} />
              </button>
            </div>

            {/* Busca */}
            <div style={s.searchWrapper}>
              <input
                className="search-input"
                style={s.searchInput}
                placeholder="Buscar controladora..."
                value={searchQuery}
                onChange={e => setSearchQuery(e.target.value)}
              />
            </div>

            {/* Botão nova controladora */}
            <div style={s.sidebarBtnWrapper}>
              <button
                className="new-ctrl-btn"
                style={s.newBtn}
                onClick={() => { setEditingId(null); setFormOpen(true); }}
              >
                + Nova Controladora
              </button>
            </div>
          </div>

          {/* Lista */}
          <div style={s.sidebarList}>
            <ControladoraList
              controladoras={filteredControladoras}
              selectedId={selectedId}
              activeSessions={activeSessIds}
              onSelect={id => setSelectedId(id)}
            />
          </div>

          {/* Footer */}
          <div style={s.sidebarFooter}>
            <span style={s.footerTitle}>Sistema de Comandas</span>
            <div style={s.footerStatus}>
              <span style={activeCount > 0 ? s.dotGreen : s.dotGray} />
              <span style={s.footerStatusText}>
                {activeCount > 0
                  ? `${activeCount} conexão${activeCount !== 1 ? 'ões' : ''} ativa${activeCount !== 1 ? 's' : ''}`
                  : 'Sem conexões ativas'}
              </span>
            </div>
          </div>
        </aside>

        {/* Área principal */}
        <main style={s.main}>

          {/* Banners */}
          {dbError && (
            <div style={s.bannerError}>
              ⚠ Erro ao carregar: {dbError}
              <button style={s.bannerClose} onClick={() => setDbError(null)}>✕</button>
            </div>
          )}
          {sessionError && (
            <div style={s.bannerError}>
              ⚠ {sessionError}
              <button style={s.bannerClose} onClick={() => setSessionError(null)}>✕</button>
            </div>
          )}
          {sessionMessage && (
            <div style={s.bannerSuccess}>
              ✓ {sessionMessage}
              <button style={{ ...s.bannerClose, color: '#166534' }} onClick={() => setSessionMessage(null)}>✕</button>
            </div>
          )}

          {selected ? (
            <ControladoraDetails
              controladora={selected}
              isRunning={activeSessions[selected.id]?.running === true}
              serverStatus={activeSessions[selected.id] ?? null}
              serverLoading={sessionLoading[selected.id] === true}
              onStart={() => handleStartServer(selected.id)}
              onStop={() => handleStopServer(selected.id)}
              onEdit={() => handleEdit(selected.id)}
              onDelete={() => handleDelete(selected.id)}
            />
          ) : (
            <EmptyState
              hasControladoras={controladoras.length > 0}
              onNew={() => { setEditingId(null); setFormOpen(true); }}
            />
          )}
        </main>
      </div>
    </div>
  );
}

// ── Empty state ──────────────────────────────────────────────────────────────

function EmptyState({ hasControladoras, onNew }: { hasControladoras: boolean; onNew: () => void }) {
  return (
    <div style={{
      display: 'flex', flexDirection: 'column', alignItems: 'center',
      justifyContent: 'center', height: '100%', gap: 16, padding: 32,
    }}>
      <span style={{ fontSize: 48, opacity: 0.15 }}>⚡</span>
      <p style={{ color: '#334155', fontSize: 15, margin: 0, fontWeight: 600 }}>
        {hasControladoras ? 'Selecione uma controladora' : 'Nenhuma controladora cadastrada'}
      </p>
      <p style={{ color: '#667085', fontSize: 13, margin: 0, textAlign: 'center', maxWidth: 320, lineHeight: 1.6 }}>
        {hasControladoras
          ? 'Clique em uma controladora na lista à esquerda para ver seus detalhes e logs de comunicação.'
          : 'Clique em "+ Nova Controladora" na sidebar para cadastrar a primeira controladora do sistema.'}
      </p>
      {!hasControladoras && (
        <button style={emptyBtn} onClick={onNew}>
          + Nova Controladora
        </button>
      )}
    </div>
  );
}

const emptyBtn: React.CSSProperties = {
  marginTop: 8,
  backgroundColor: '#f6c400',
  color: '#122033',
  border: '1px solid #e6b800',
  borderRadius: 7,
  padding: '8px 20px',
  fontSize: 13,
  fontWeight: 700,
  cursor: 'pointer',
};

// =============================================================================
// Estilos
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  page: {
    display: 'flex',
    flexDirection: 'column',
    height: '100%',
    backgroundColor: '#f6f8fb',
    color: '#122033',
    fontFamily: 'system-ui, sans-serif',
    overflow: 'hidden',
  },
  // ── Split ──
  split: {
    display: 'flex',
    flex: 1,
    minHeight: 0,
    overflow: 'hidden',
  },
  // ── Sidebar ──
  sidebar: {
    width: 248,
    flexShrink: 0,
    display: 'flex',
    flexDirection: 'column',
    backgroundColor: '#0f1b2d',
    borderRight: '1px solid rgba(255,255,255,0.07)',
    overflow: 'hidden',
  },
  sidebarTop: {
    flexShrink: 0,
  },
  sidebarSection: {
    padding: '14px 14px 8px',
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  sidebarLabel: {
    color: '#4b6075',
    fontSize: 10,
    fontWeight: 700,
    letterSpacing: '0.09em',
    textTransform: 'uppercase' as const,
  },
  xmlConfigBtn: {
    background: 'none',
    border: 'none',
    borderRadius: 5,
    padding: '3px 5px',
    cursor: 'pointer',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    transition: 'background-color 0.15s',
  },
  searchWrapper: {
    padding: '0 12px 8px',
  },
  searchInput: {
    width: '100%',
    boxSizing: 'border-box' as const,
    backgroundColor: 'rgba(255,255,255,0.06)',
    border: '1px solid rgba(255,255,255,0.1)',
    borderRadius: 7,
    padding: '7px 10px',
    color: '#e2e8f0',
    fontSize: 12,
    outline: 'none',
    fontFamily: 'system-ui, sans-serif',
  },
  sidebarBtnWrapper: {
    padding: '0 12px 10px',
  },
  newBtn: {
    width: '100%',
    backgroundColor: '#f6c400',
    color: '#122033',
    border: 'none',
    borderRadius: 7,
    padding: '8px 0',
    fontSize: 12,
    fontWeight: 700,
    cursor: 'pointer',
    transition: 'opacity 0.15s',
  },
  sidebarList: {
    flex: 1,
    overflowY: 'auto',
    padding: '2px 6px 6px',
  },
  sidebarFooter: {
    padding: '10px 14px 13px',
    borderTop: '1px solid rgba(255,255,255,0.06)',
    flexShrink: 0,
    display: 'flex',
    flexDirection: 'column',
    gap: 5,
  },
  footerTitle: {
    color: '#334155',
    fontSize: 10,
    fontWeight: 600,
    textTransform: 'uppercase' as const,
    letterSpacing: '0.07em',
  },
  footerStatus: {
    display: 'flex',
    alignItems: 'center',
    gap: 6,
  },
  footerStatusText: {
    color: '#4b6075',
    fontSize: 11,
  },
  dotGreen: {
    display: 'inline-block',
    width: 6,
    height: 6,
    borderRadius: '50%',
    backgroundColor: '#22c55e',
    flexShrink: 0,
  },
  dotGray: {
    display: 'inline-block',
    width: 6,
    height: 6,
    borderRadius: '50%',
    backgroundColor: '#334155',
    flexShrink: 0,
  },
  // ── Main ──
  main: {
    flex: 1,
    overflow: 'hidden',
    display: 'flex',
    flexDirection: 'column',
    backgroundColor: '#f6f8fb',
  },
  bannerError: {
    backgroundColor: '#fef2f2',
    borderBottom: '1px solid #fca5a5',
    padding: '8px 16px',
    color: '#b91c1c',
    fontSize: 12,
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    flexShrink: 0,
  },
  bannerSuccess: {
    backgroundColor: '#f0fdf4',
    borderBottom: '1px solid #86efac',
    padding: '8px 16px',
    color: '#15803d',
    fontSize: 12,
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    flexShrink: 0,
  },
  bannerClose: {
    background: 'none',
    border: 'none',
    color: '#b91c1c',
    cursor: 'pointer',
    marginLeft: 8,
    fontSize: 13,
  },
};
