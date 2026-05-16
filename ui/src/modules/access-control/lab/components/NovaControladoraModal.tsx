import { ControladoraForm } from './ControladoraForm';
import type { Controladora } from '../types';

interface Props {
  initial?:  Controladora;
  error?:    string | null;
  onSubmit:  (c: Controladora) => void;
  onClose:   () => void;
}

export function NovaControladoraModal({ initial, error, onSubmit, onClose }: Props) {
  const isEdit = !!initial;

  function handleBackdrop(e: React.MouseEvent<HTMLDivElement>) {
    if (e.target === e.currentTarget) onClose();
  }

  return (
    <div style={s.overlay} onClick={handleBackdrop}>
      <div style={s.modal}>
        <div style={s.header}>
          <span style={s.title}>
            {isEdit ? `Editar: ${initial!.descricao}` : 'Nova Controladora'}
          </span>
          <button style={s.closeBtn} onClick={onClose} title="Fechar">✕</button>
        </div>

        {/* Banner de erro exibido dentro do modal */}
        {error && (
          <div style={s.errorBanner}>
            ⚠ {error}
          </div>
        )}

        <div style={s.body}>
          <ControladoraForm initial={initial} onSubmit={onSubmit} onCancel={onClose} />
        </div>
      </div>
    </div>
  );
}

const s: Record<string, React.CSSProperties> = {
  errorBanner: {
    backgroundColor: '#fef2f2',
    borderTop: '1px solid #fca5a5',
    borderBottom: '1px solid #fca5a5',
    padding: '10px 24px',
    color: '#b91c1c',
    fontSize: 12,
    fontWeight: 500,
    flexShrink: 0,
  },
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
    maxWidth: 720,
    maxHeight: '90vh',
    display: 'flex',
    flexDirection: 'column',
    overflow: 'hidden',
  },
  header: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    padding: '20px 24px 16px',
    borderBottom: '1px solid #E2E8F0',
    flexShrink: 0,
  },
  title: {
    fontSize: 16,
    fontWeight: 700,
    color: '#122033',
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
  },
  body: {
    padding: '16px 24px 24px',
    overflowY: 'auto',
    flex: 1,
  },
};
