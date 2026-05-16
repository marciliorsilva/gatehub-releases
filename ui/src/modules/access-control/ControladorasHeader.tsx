import { useEffect, useState } from 'react';
import { versionService } from '../../shared/services/versionService';
import { UpdateNotice } from '../../shared/components/UpdateNotice';

export function ControladorasHeader() {
  const [version, setVersion] = useState('...');

  useEffect(() => {
    versionService.getVersion().then(setVersion);
  }, []);

  return (
    <>
      {/* Barra principal */}
      <header style={s.bar}>
        <div style={s.brand}>
          <img src="/icon-comanda.ico" alt="" style={s.logo} />
          <span style={s.name}>MH Controladoras</span>
          <span style={s.version}>v{version}</span>
        </div>
      </header>

      {/* Banner de atualização — renderizado apenas quando há update disponível */}
      <UpdateNotice />
    </>
  );
}

const s: Record<string, React.CSSProperties> = {
  bar: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'space-between',
    height: 44,
    padding: '0 16px',
    backgroundColor: '#1E293B',
    borderBottom: '1px solid #0F172A',
    flexShrink: 0,
    userSelect: 'none',
  },
  brand: {
    display: 'flex',
    alignItems: 'center',
    gap: 8,
  },
  logo: {
    width: 22,
    height: 22,
    objectFit: 'contain',
    flexShrink: 0,
  },
  name: {
    fontSize: 13,
    fontWeight: 700,
    color: '#F1F5F9',
    letterSpacing: '0.01em',
  },
  version: {
    fontSize: 11,
    color: '#64748B',
    fontWeight: 500,
    marginLeft: 2,
  },
};
