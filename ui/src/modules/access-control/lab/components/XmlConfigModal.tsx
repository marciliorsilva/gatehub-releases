import { useState, useEffect } from 'react';
import { FolderOpen } from 'lucide-react';
import { labService } from '../services/labService';

// =============================================================================
// XmlConfigModal — configuração da pasta de arquivos XML
//
// Lê e salva a chave CAMINHO_PASTA_XML via IPC (get-app-setting / update-app-setting).
// Permite seleção via diálogo nativo (select-folder) ou digitação manual.
// =============================================================================

interface Props {
  onClose: () => void;
}

export function XmlConfigModal({ onClose }: Props) {
  const [path,    setPath]    = useState('');
  const [loading, setLoading] = useState(true);
  const [saving,  setSaving]  = useState(false);
  const [picking, setPicking] = useState(false);
  const [error,   setError]   = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Carrega o caminho atual ao abrir
  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const result = await labService.getAppSetting('CAMINHO_PASTA_XML');
        if (!cancelled) setPath(result.value ?? '');
      } catch {
        // Chave ainda não configurada — campo vazio é aceitável
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();
    return () => { cancelled = true; };
  }, []);

  // Abre o seletor de pasta nativo
  async function handleSelectFolder() {
    setPicking(true);
    setError(null);
    try {
      const result = await labService.selectFolder(path || undefined);
      setPath(result.path);
      setSuccess(null);
    } catch (e) {
      const msg = e instanceof Error ? e.message : String(e);
      // "Seleção cancelada" não é erro — usuário fechou o diálogo
      if (!msg.toLowerCase().includes('cancelad')) setError(msg);
    } finally {
      setPicking(false);
    }
  }

  // Salva o caminho no banco
  async function handleSave() {
    if (!path.trim()) {
      setError('Informe o caminho da pasta XML.');
      return;
    }
    setSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const result = await labService.updateAppSetting('CAMINHO_PASTA_XML', path.trim());
      setSuccess(result.message ?? 'Configuração salva com sucesso.');
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    } finally {
      setSaving(false);
    }
  }

  function handleBackdrop(e: React.MouseEvent<HTMLDivElement>) {
    if (e.target === e.currentTarget) onClose();
  }

  return (
    <div style={s.overlay} onClick={handleBackdrop}>
      <div style={s.modal}>

        {/* Cabeçalho */}
        <div style={s.header}>
          <div>
            <div style={s.title}>Configuração de Pasta XML</div>
            <div style={s.subtitle}>
              Caminho onde os arquivos XML de comando são gerados pelo sistema de caixa.
            </div>
          </div>
          <button style={s.closeBtn} onClick={onClose} title="Fechar">✕</button>
        </div>

        {/* Corpo */}
        <div style={s.body}>

          {loading ? (
            <div style={s.loadingRow}>Carregando configuração...</div>
          ) : (
            <>
              <label style={s.label}>Pasta de arquivos XML</label>

              {/* Input + botão selecionar */}
              <div style={s.inputRow}>
                <input
                  style={{ ...s.input, ...(error ? s.inputError : {}) }}
                  value={path}
                  onChange={e => { setPath(e.target.value); setError(null); setSuccess(null); }}
                  placeholder="Ex: \\servidor\compartilhamento\xmls ou C:\XMLs"
                  disabled={saving || picking}
                />
                <button
                  style={{ ...s.folderBtn, ...(picking ? s.folderBtnDisabled : {}) }}
                  onClick={handleSelectFolder}
                  disabled={saving || picking}
                  title="Selecionar pasta via diálogo"
                >
                  <FolderOpen size={15} strokeWidth={1.8} />
                  <span>{picking ? 'Aguardando...' : 'Selecionar'}</span>
                </button>
              </div>

              {/* Texto de ajuda */}
              <p style={s.hint}>
                Aceita caminho local (<code style={s.code}>C:\XMLs</code>) ou de rede (
                <code style={s.code}>\\servidor\pasta</code>). O monitor de XML será
                atualizado na próxima conexão com a controladora.
              </p>

              {/* Feedback */}
              {error && (
                <div style={s.errorBanner}>⚠ {error}</div>
              )}
              {success && (
                <div style={s.successBanner}>✓ {success}</div>
              )}
            </>
          )}
        </div>

        {/* Rodapé */}
        <div style={s.footer}>
          <button style={s.btnCancel} onClick={onClose}>Fechar</button>
          <button
            style={{ ...s.btnSave, ...(saving || loading ? s.btnDisabled : {}) }}
            onClick={handleSave}
            disabled={saving || loading}
          >
            {saving ? 'Salvando...' : 'Salvar'}
          </button>
        </div>

      </div>
    </div>
  );
}

// =============================================================================
// Estilos
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  overlay: {
    position: 'fixed',
    inset: 0,
    backgroundColor: 'rgba(10,20,40,0.65)',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 2000,
    padding: 24,
  },
  modal: {
    backgroundColor: '#ffffff',
    borderRadius: 12,
    boxShadow: '0 24px 64px rgba(0,0,0,0.28)',
    width: '100%',
    maxWidth: 560,
    display: 'flex',
    flexDirection: 'column',
    overflow: 'hidden',
  },
  header: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    gap: 12,
    padding: '20px 24px 14px',
    borderBottom: '1px solid #E2E8F0',
    flexShrink: 0,
  },
  title: {
    fontSize: 15,
    fontWeight: 700,
    color: '#122033',
  },
  subtitle: {
    fontSize: 12,
    color: '#667085',
    marginTop: 3,
    lineHeight: 1.5,
  },
  closeBtn: {
    background: 'none',
    border: '1px solid #E2E8F0',
    borderRadius: 6,
    color: '#667085',
    cursor: 'pointer',
    fontSize: 13,
    padding: '3px 9px',
    lineHeight: '18px',
    flexShrink: 0,
  },
  body: {
    padding: '20px 24px 16px',
    display: 'flex',
    flexDirection: 'column',
    gap: 10,
  },
  loadingRow: {
    color: '#94a3b8',
    fontSize: 13,
    padding: '8px 0',
  },
  label: {
    fontSize: 12,
    fontWeight: 600,
    color: '#374151',
    textTransform: 'uppercase' as const,
    letterSpacing: '0.04em',
  },
  inputRow: {
    display: 'flex',
    gap: 8,
    alignItems: 'stretch',
  },
  input: {
    flex: 1,
    backgroundColor: '#ffffff',
    color: '#122033',
    border: '1px solid #d9e1ec',
    borderRadius: 7,
    padding: '9px 12px',
    fontSize: 13,
    outline: 'none',
    fontFamily: 'monospace',
    minWidth: 0,
  },
  inputError: {
    borderColor: '#ef4444',
  },
  folderBtn: {
    display: 'flex',
    alignItems: 'center',
    gap: 6,
    backgroundColor: '#f6f8fb',
    color: '#374151',
    border: '1px solid #d9e1ec',
    borderRadius: 7,
    padding: '0 14px',
    fontSize: 12,
    fontWeight: 600,
    cursor: 'pointer',
    flexShrink: 0,
    whiteSpace: 'nowrap' as const,
  },
  folderBtnDisabled: {
    opacity: 0.5,
    cursor: 'not-allowed',
  },
  hint: {
    margin: 0,
    fontSize: 11,
    color: '#94a3b8',
    lineHeight: 1.6,
  },
  code: {
    fontFamily: 'monospace',
    backgroundColor: '#f1f5f9',
    borderRadius: 3,
    padding: '1px 4px',
    color: '#475569',
  },
  errorBanner: {
    backgroundColor: '#fef2f2',
    border: '1px solid #fca5a5',
    borderRadius: 7,
    padding: '9px 14px',
    fontSize: 12,
    color: '#b91c1c',
    fontWeight: 500,
  },
  successBanner: {
    backgroundColor: '#f0fdf4',
    border: '1px solid #86efac',
    borderRadius: 7,
    padding: '9px 14px',
    fontSize: 12,
    color: '#15803d',
    fontWeight: 500,
  },
  footer: {
    display: 'flex',
    justifyContent: 'flex-end',
    gap: 8,
    padding: '14px 24px 18px',
    borderTop: '1px solid #E2E8F0',
    flexShrink: 0,
  },
  btnCancel: {
    backgroundColor: 'transparent',
    color: '#374151',
    border: '1px solid #d9e1ec',
    borderRadius: 7,
    padding: '7px 18px',
    fontSize: 13,
    fontWeight: 500,
    cursor: 'pointer',
  },
  btnSave: {
    backgroundColor: '#f6c400',
    color: '#122033',
    border: '1px solid #e6b800',
    borderRadius: 7,
    padding: '7px 20px',
    fontSize: 13,
    fontWeight: 700,
    cursor: 'pointer',
  },
  btnDisabled: {
    opacity: 0.45,
    cursor: 'not-allowed',
  },
};
