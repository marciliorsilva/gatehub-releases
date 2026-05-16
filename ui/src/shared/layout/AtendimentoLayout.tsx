import { Outlet, useNavigate } from 'react-router-dom';
import { DoorClosed, DoorOpen, Grid2x2, LogOut, User } from 'lucide-react';
import { useAuth, useLicense } from '../../app/contexts';
import { getRoleDisplayName } from '../../features/auth';
import { useEffect, useMemo, useState } from 'react';
import { useAppVersion } from '../../hooks/useAppVersion';
import { LicenseExpiryBanner } from '../components/LicenseExpiryBanner';
import { UpdateNotice } from '../components/UpdateNotice';
import { RealtimeStatusTray } from '../../features/realtime';

export function AtendimentoLayout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [currentTime, setCurrentTime] = useState(new Date());
  const [isCompactShell, setIsCompactShell] = useState(false);
  const { version } = useAppVersion();
  const { licenseStatus } = useLicense();
  const updatePolicy = licenseStatus?.updatePolicy;

  useEffect(() => {
    const timer = setInterval(() => {
      setCurrentTime(new Date());
    }, 1000);

    return () => clearInterval(timer);
  }, []);

  useEffect(() => {
    const updateCompactShell = () => {
      setIsCompactShell(window.innerWidth <= 1320 || window.innerHeight <= 820);
    };

    updateCompactShell();
    window.addEventListener('resize', updateCompactShell);

    return () => window.removeEventListener('resize', updateCompactShell);
  }, []);

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  const terminalLabel = useMemo(() => {
    if (!user) return 'Terminal';
    if (user.isOperadorSaida) return 'Estação de Liberação de Comandas';
    if (user.isOperadorEntrada) return 'Estação de Bloqueio de Comandas';
    return 'Estação de Operações';
  }, [user]);

  const terminalTipo = useMemo(() => {
    if (!user) return 'GERAL';
    if (user.isOperadorSaida) return 'SAÍDA';
    if (user.isOperadorEntrada) return 'ENTRADA';
    return 'GERAL';
  }, [user]);

  const terminalAccent = useMemo(() => {
    if (!user) return 'bg-primary-500';
    if (user.isOperadorSaida) return 'bg-success-500';
    if (user.isOperadorEntrada) return 'bg-warning-500';
    return 'bg-primary-500';
  }, [user]);

  const TerminalIcon = useMemo(() => {
    if (!user) return Grid2x2;
    if (user.isOperadorSaida) return DoorOpen;
    if (user.isOperadorEntrada) return DoorClosed;
    return Grid2x2;
  }, [user]);

  if (!user) {
    return null;
  }

  return (
    <div className="flex h-screen w-screen overflow-hidden bg-dark-50">
      {isCompactShell && (
        <aside className="flex w-20 flex-col border-r border-dark-700 bg-dark-800 text-white shadow-2xl">
          <div className="flex h-20 items-center justify-center border-b border-white/10 bg-dark-900">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-white p-1.5 shadow-sm ring-1 ring-primary-500/25">
              <img src="/icon-comanda.ico" alt="MH Acesso" className="h-full w-full object-contain" />
            </div>
          </div>

          <div className="flex flex-1 flex-col items-center gap-3 px-2 py-4">
            <div
              title={terminalLabel}
              className="flex h-12 w-12 items-center justify-center rounded-xl border border-white/10 bg-dark-700 shadow-sm"
            >
              <TerminalIcon className="h-5 w-5 text-primary-500" />
            </div>

            <div
              title={user.fullName || user.username}
              className="flex h-12 w-12 items-center justify-center rounded-xl border border-white/10 bg-white/5 shadow-sm"
            >
              <User className="h-5 w-5 text-dark-200" />
            </div>
          </div>

          <div className="space-y-3 border-t border-white/10 bg-dark-900 p-2">
            <div className="text-center text-xs text-dark-300">
              <p className="font-medium">v{version}</p>
            </div>
            <button
              type="button"
              title="Sair"
              onClick={handleLogout}
              className="flex w-full items-center justify-center rounded-xl px-2 py-3 text-dark-200 transition-all duration-200 hover:bg-white/10 hover:text-white"
            >
              <LogOut className="h-5 w-5" />
            </button>
          </div>
        </aside>
      )}

      <div className="flex flex-1 flex-col overflow-hidden">
        <header className="border-b border-dark-700 bg-dark-800 text-white shadow-sm">
          <div className={`${isCompactShell ? 'px-4 py-3' : 'px-6 py-4'} flex items-center justify-between gap-4`}>
            <div className="flex items-center gap-4">
              {!isCompactShell && (
                <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-white p-1.5 shadow-sm ring-1 ring-primary-500/25">
                  <img src="/icon-comanda.ico" alt="MH Acesso" className="h-full w-full object-contain" />
                </div>
              )}
              <div>
                <h1 className={`${isCompactShell ? 'text-lg' : 'text-xl'} font-bold text-white`}>MH ACESSO - Comandas</h1>
                <p className="text-xs text-dark-300">Sistema de Controle de Comandas</p>
              </div>
            </div>

            <div className="flex items-center gap-3 text-dark-300">
              <div className="flex h-10 w-10 items-center justify-center rounded-full border border-white/10 bg-dark-700/70 text-dark-100">
                <span className="text-sm font-semibold">⏱</span>
              </div>
              <div className="text-right">
                <p className="text-sm font-medium">
                  {currentTime.toLocaleDateString('pt-BR', {
                    day: '2-digit',
                    month: '2-digit',
                    year: 'numeric',
                  })}
                </p>
                <p className={`${isCompactShell ? 'text-base' : 'text-lg'} font-bold`}>
                  {currentTime.toLocaleTimeString('pt-BR', {
                    hour: '2-digit',
                    minute: '2-digit',
                    second: '2-digit',
                  })}
                </p>
              </div>
            </div>

            <div className="flex items-center gap-4">
              {!isCompactShell && (
                <div className="text-right">
                  <p className="text-sm font-medium text-white">{user.fullName || user.username}</p>
                  <p className="text-xs text-dark-300">{getRoleDisplayName(user.role)}</p>
                </div>
              )}

              <div className="flex h-10 w-10 items-center justify-center rounded-full bg-primary-100">
                <User className="h-5 w-5 text-primary-600" />
              </div>

              {!isCompactShell && (
                <button
                  type="button"
                  onClick={handleLogout}
                  className="flex items-center gap-2 rounded-lg px-4 py-2 text-sm font-medium text-dark-300 transition-all duration-200 hover:bg-white/10 hover:text-white"
                  title="Sair"
                >
                  <LogOut className="h-4 w-4" />
                  <span>Sair</span>
                </button>
              )}
            </div>
          </div>
        </header>

        <div className={`${isCompactShell ? 'px-4 py-2' : 'px-6 py-3'} border-b border-primary-200 bg-primary-50`}>
          <div className="flex items-center justify-between gap-3">
            <div className="flex items-center gap-3 min-w-0">
              <div className={`h-3 w-3 flex-shrink-0 rounded-full ${terminalAccent} animate-pulse`}></div>
              <p className="truncate text-sm font-medium text-primary-800">{terminalLabel}</p>
            </div>
            <p className="text-xs text-primary-600">Terminal: {terminalTipo}</p>
          </div>
        </div>

        <main className="flex-1 overflow-hidden">
          {licenseStatus?.isLicensed && updatePolicy && (!updatePolicy.allowed || updatePolicy.updateRequired || updatePolicy.updateAvailable) && (
            <div
              className={`border-b px-4 py-2 text-sm ${
                !updatePolicy.allowed || updatePolicy.updateRequired
                  ? 'border-warning-300 bg-warning-50 text-warning-800'
                  : 'border-primary-200 bg-primary-50 text-primary-800'
              }`}
            >
              {!updatePolicy.allowed || updatePolicy.updateRequired ? (
                <p className="font-medium">
                  {updatePolicy.reason === 'license_expired'
                    ? 'Atualizações indisponíveis enquanto a licença estiver expirada.'
                    : updatePolicy.reason === 'license_blocked'
                      ? 'Atualizações indisponíveis enquanto a licença estiver bloqueada.'
                      : 'Esta instalação ficou abaixo da política mínima suportada e precisa ser atualizada.'}
                  {updatePolicy.minimumSupportedVersion ? ` Mínima suportada: ${updatePolicy.minimumSupportedVersion}.` : ''}
                </p>
              ) : (
                <p className="font-medium">
                  Há uma versão mais recente liberada para esta licença.
                  {updatePolicy.latestVersion ? ` Última versão: ${updatePolicy.latestVersion}.` : ''}
                </p>
              )}
            </div>
          )}
          <UpdateNotice restrictToAdminMaster={false} />
          <LicenseExpiryBanner compact />
          <Outlet />
        </main>

        <footer className={`${isCompactShell ? 'px-4 py-2' : 'px-6 py-3'} border-t border-gray-200 bg-white`}>
          <div className="flex items-center justify-between gap-3">
            <p className="text-xs text-gray-500">© 2026 MH Acesso - Todos os direitos reservados</p>
            <div className="flex items-center gap-2">
              <RealtimeStatusTray variant="light" />
              <p className="text-xs text-gray-400">Versão {version}</p>
            </div>
          </div>
        </footer>
      </div>
    </div>
  );
}
