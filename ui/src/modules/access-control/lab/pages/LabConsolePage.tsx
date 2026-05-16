import { useState, useEffect, useCallback } from 'react';
import { labService } from '../services/labService';
import { ControladoraForm } from '../components/ControladoraForm';
import { ControladoraList } from '../components/ControladoraList';
import { ControladoraDetails } from '../components/ControladoraDetails';
import type { Controladora, ServerStatus } from '../types';

// =============================================================================
// LabConsolePage — Gestão de Controladoras (multi-sessão)
//
// Layout:
//   ┌──────────────────────────────────────────────────────┐
//   │  [+ Adicionar Controladora]   ← toggle form         │
//   │  ControladoraForm (se aberto)                       │
//   ├─────────────────┬────────────────────────────────────┤
//   │  ControladoraList│  ControladoraDetails              │
//   │  (sidebar 260px) │  (header + info + abas)           │
//   └─────────────────┴────────────────────────────────────┘
//
// Estado em memória:
//   - controladoras[]         array de controladoras cadastradas
//   - selectedId              controladora ativa no painel direito
//   - activeSessions          Record<controllerId, ServerStatus> — múltiplas sessões paralelas
//   - formOpen / editingId    controle do formulário de cadastro/edição
// =============================================================================

export function LabConsolePage() {
  // ── Controladoras ───────────────────────────────────────────────────────────
  const [controladoras, setControladoras] = useState<Controladora[]>([]);
  const [selectedId,    setSelectedId]    = useState<string | null>(null);
  const [dbLoading,     setDbLoading]     = useState(false);
  const [dbError,       setDbError]       = useState<string | null>(null);

  // ── Sessões ativas (multi-sessão) ───────────────────────────────────────────
  const [activeSessions,  setActiveSessions]  = useState<Record<string, ServerStatus>>({});
  const [sessionLoading,  setSessionLoading]  = useState<Record<string, boolean>>({});
  const [sessionError,    setSessionError]    = useState<string | null>(null);
  const [sessionMessage,  setSessionMessage]  = useState<string | null>(null);

  // ── Formulário ──────────────────────────────────────────────────────────────
  const [formOpen,    setFormOpen]    = useState(false);
  const [editingId,   setEditingId]   = useState<string | null>(null);

  const selected    = controladoras.find(c => c.id === selectedId) ?? null;
  const editingCtrl = editingId ? controladoras.find(c => c.id === editingId) : undefined;

  // ── Carregar controladoras e restaurar sessões ativas ───────────────────────
  const loadControladoras = useCallback(async () => {
    setDbLoading(true);
    setDbError(null);
    try {
      const list = await labService.listControladoras();
      setControladoras(list);
      // Restaura sessões que continuaram rodando em background (persiste entre navegações)
      const restored: Record<string, ServerStatus> = {};
      await Promise.all(list.map(async c => {
        try {
          const s = await labService.getServerStatus(c.id);
          if (s.running) restored[c.id] = s;
        } catch { /* silencioso */ }
      }));
      if (Object.keys(restored).length > 0) {
        setActiveSessions(restored);
      }
    } catch (e) {
      setDbError(e instanceof Error ? e.message : String(e));
    } finally {
      setDbLoading(false);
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
              // Parada inesperada (erro fatal no loop de background)
              if (s.lastError && prev[cid]) {
                const ctrl = controladoras.find(c => c.id === cid);
                const name = ctrl?.descricao ?? cid;
                setSessionError(`Servidor "${name}" parou inesperadamente: ${s.lastError}`);
              }
              const next = { ...prev };
              delete next[cid];
              return next;
            }
            return { ...prev, [cid]: s };
          });
        } catch { /* silencioso */ }
      }
    }, 2000);
    return () => clearInterval(id);
  }, [activeSessions, controladoras]);

  // ── Helpers de loading por controladora ─────────────────────────────────────
  function setLoading(id: string, loading: boolean) {
    setSessionLoading(prev => ({ ...prev, [id]: loading }));
  }

  // ── Handlers de CRUD ────────────────────────────────────────────────────────
  async function handleAddOrEdit(c: Controladora) {
    try {
      if (editingId) {
        await labService.updateControladora(c);
        setControladoras(prev => prev.map(x => x.id === editingId ? c : x));
        setSessionMessage(`Controladora "${c.descricao}" atualizada com sucesso.`);
        setTimeout(() => setSessionMessage(null), 4000);
      } else {
        const created = await labService.createControladora(c);
        setControladoras(prev => [...prev, created]);
        if (!selectedId) setSelectedId(created.id);
      }
      setFormOpen(false);
      setEditingId(null);
    } catch (e) {
      setSessionError(e instanceof Error ? e.message : String(e));
    }
  }

  function handleCancelForm() {
    setFormOpen(false);
    setEditingId(null);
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

  function handleSelect(id: string) {
    setSelectedId(id);
    if (editingId && editingId !== id) {
      setFormOpen(false);
      setEditingId(null);
    }
  }

  function openNewForm() {
    setEditingId(null);
    setFormOpen(prev => !prev);
  }

  // ── Handlers de Servidor ────────────────────────────────────────────────────
  async function handleStartServer(id: string) {
    const ctrl = controladoras.find(c => c.id === id);
    if (!ctrl) return;

    setLoading(id, true);
    setSessionError(null);
    setSessionMessage(null);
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
      setSessionError(`Falha ao iniciar servidor "${ctrl.descricao}": ${e instanceof Error ? e.message : String(e)}`);
    } finally {
      setLoading(id, false);
    }
  }

  async function handleStopServer(id: string) {
    const ctrl = controladoras.find(c => c.id === id);
    setLoading(id, true);
    setSessionError(null);
    setSessionMessage(null);
    try {
      await labService.stopServer(id);
      setActiveSessions(prev => {
        const next = { ...prev };
        delete next[id];
        return next;
      });
      // Limpa logs de comunicação e eventos XML da sessão encerrada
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

  // ── Computed props para ControladoraDetails ─────────────────────────────────
  const activeSessIds: Record<string, boolean> = Object.fromEntries(
    Object.entries(activeSessions).map(([k, v]) => [k, v.running])
  );

  // ── Render ──────────────────────────────────────────────────────────────────
  return (
    <div style={s.page}>

      {/* Animação de pulse */}
      <style>{`
        @keyframes pulse-green {
          0%   { box-shadow: 0 0 0 0 rgba(34,197,94,.6); }
          70%  { box-shadow: 0 0 0 8px rgba(34,197,94,0); }
          100% { box-shadow: 0 0 0 0 rgba(34,197,94,0); }
        }
      `}</style>

      {/* ── Barra superior ── */}
      <div style={s.topBar}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <h3 style={s.pageTitle}>Gestão de Controladoras</h3>
          <span style={{ color: '#334155', fontSize: 12 }}>
            {controladoras.length} controladora{controladoras.length !== 1 ? 's' : ''}
          </span>
          {Object.keys(activeSessions).length > 0 && (
            <span style={s.activeBadge}>
              {Object.keys(activeSessions).length} ativa{Object.keys(activeSessions).length !== 1 ? 's' : ''}
            </span>
          )}
        </div>
        <button
          style={{ ...s.btn, ...(formOpen && !editingId ? s.btnActive : s.btnPrimary) }}
          onClick={openNewForm}
        >
          {formOpen && !editingId ? '✕ Fechar' : '+ Adicionar Controladora'}
        </button>
      </div>

      {/* ── Formulário collapsível ── */}
      {formOpen && (
        <div style={s.formWrapper}>
          <div style={s.formHeader}>
            <span style={s.formTitle}>
              {editingId ? `Editando: ${editingCtrl?.descricao ?? ''}` : 'Nova Controladora'}
            </span>
          </div>
          <ControladoraForm
            initial={editingCtrl}
            onSubmit={handleAddOrEdit}
            onCancel={handleCancelForm}
          />
        </div>
      )}

      {/* ── Banner de erro de banco ── */}
      {dbError && (
        <div style={s.errorBanner}>
          ⚠ Erro ao carregar controladoras: {dbError}
          <button style={s.btnClose} onClick={() => setDbError(null)}>✕</button>
        </div>
      )}

      {/* ── Banner de erro de servidor ── */}
      {sessionError && (
        <div style={s.errorBanner}>
          ⚠ {sessionError}
          <button style={s.btnClose} onClick={() => setSessionError(null)}>✕</button>
        </div>
      )}

      {/* ── Banner de sucesso de servidor ── */}
      {sessionMessage && (
        <div style={s.successBanner}>
          ✓ {sessionMessage}
          <button style={{ ...s.btnClose, color: '#86efac' }} onClick={() => setSessionMessage(null)}>✕</button>
        </div>
      )}

      {/* ── Layout principal: sidebar + painel ── */}
      <div style={s.split}>

        {/* Sidebar */}
        <aside style={s.sidebar}>
          <div style={s.sidebarHeader}>
            <span style={s.sidebarTitle}>Controladoras</span>
          </div>
          <div style={s.sidebarScroll}>
            <ControladoraList
              controladoras={controladoras}
              selectedId={selectedId}
              activeSessions={activeSessIds}
              onSelect={handleSelect}
            />
          </div>
        </aside>

        {/* Painel de detalhes */}
        <main style={s.main}>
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
            <EmptyState hasControladoras={controladoras.length > 0} />
          )}
        </main>
      </div>
    </div>
  );
}

// ── Empty state ─────────────────────────────────────────────────────────────

function EmptyState({ hasControladoras }: { hasControladoras: boolean }) {
  return (
    <div style={{
      display: 'flex', flexDirection: 'column', alignItems: 'center',
      justifyContent: 'center', height: '100%', gap: 14,
    }}>
      <span style={{ fontSize: 44, opacity: 0.2 }}>⚡</span>
      <p style={{ color: '#475569', fontSize: 14, margin: 0, fontWeight: 600 }}>
        {hasControladoras ? 'Selecione uma controladora' : 'Nenhuma controladora cadastrada'}
      </p>
      <p style={{ color: '#334155', fontSize: 12, margin: 0, textAlign: 'center', maxWidth: 280 }}>
        {hasControladoras
          ? 'Clique em uma controladora na lista à esquerda para ver seus detalhes e logs de comunicação.'
          : 'Clique em "+ Adicionar Controladora" para cadastrar a primeira controladora do sistema.'}
      </p>
    </div>
  );
}

// =============================================================================
// Estilos
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  page: {
    display: 'flex',
    flexDirection: 'column',
    height: '100%',
    backgroundColor: '#f8fafc',
    color: '#1e293b',
    fontFamily: 'system-ui, sans-serif',
    overflow: 'hidden',
  },
  topBar: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    padding: '10px 16px',
    borderBottom: '1px solid #E2E8F0',
    backgroundColor: '#ffffff',
    flexShrink: 0,
    boxShadow: '0 1px 4px rgba(0,0,0,0.06)',
  },
  pageTitle: {
    margin: 0,
    fontSize: 14,
    fontWeight: 700,
    color: '#1e293b',
  },
  activeBadge: {
    backgroundColor: '#dcfce7',
    color: '#15803d',
    border: '1px solid #86efac',
    borderRadius: 4,
    padding: '1px 8px',
    fontSize: 11,
    fontWeight: 600,
  },
  formWrapper: {
    borderBottom: '1px solid #e2e8f0',
    padding: '0 16px 12px',
    backgroundColor: '#ffffff',
    flexShrink: 0,
  },
  formHeader: {
    padding: '10px 0 8px',
  },
  formTitle: {
    color: '#64748b',
    fontSize: 11,
    textTransform: 'uppercase' as const,
    letterSpacing: '0.05em',
    fontWeight: 600,
  },
  errorBanner: {
    backgroundColor: '#fef2f2',
    border: '1px solid #fca5a5',
    borderRadius: 0,
    padding: '8px 16px',
    color: '#b91c1c',
    fontSize: 12,
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    flexShrink: 0,
  },
  successBanner: {
    backgroundColor: '#f0fdf4',
    border: '1px solid #86efac',
    borderRadius: 0,
    padding: '8px 16px',
    color: '#15803d',
    fontSize: 12,
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    flexShrink: 0,
  },
  split: {
    display: 'flex',
    flex: 1,
    minHeight: 0,
    overflow: 'hidden',
  },
  sidebar: {
    width: 240,
    flexShrink: 0,
    display: 'flex',
    flexDirection: 'column',
    borderRight: '1px solid #E2E8F0',
    backgroundColor: '#ffffff',
    overflow: 'hidden',
  },
  sidebarHeader: {
    padding: '10px 14px 8px',
    borderBottom: '1px solid #E2E8F0',
    flexShrink: 0,
  },
  sidebarTitle: {
    color: '#64748b',
    fontSize: 10,
    fontWeight: 700,
    textTransform: 'uppercase' as const,
    letterSpacing: '0.07em',
  },
  sidebarScroll: {
    flex: 1,
    overflowY: 'auto',
    padding: '6px 6px',
  },
  main: {
    flex: 1,
    overflow: 'hidden',
    display: 'flex',
    flexDirection: 'column',
  },
  btn: {
    borderRadius: 6,
    padding: '5px 13px',
    cursor: 'pointer',
    fontSize: 12,
    fontWeight: 500,
    border: '1px solid transparent',
  },
  btnPrimary: {
    backgroundColor: '#2563eb',
    color: '#ffffff',
    border: '1px solid #2563eb',
  },
  btnActive: {
    backgroundColor: '#f1f5f9',
    color: '#374151',
    border: '1px solid #d1d5db',
  },
  btnClose: {
    background: 'none', border: 'none', color: '#b91c1c', cursor: 'pointer', marginLeft: 8, fontSize: 13,
  },
};
