import {
  Activity,
  CircuitBoard,
  FileText,
  Home,
  LayoutGrid,
  LogOut,
  PanelLeftClose,
  PanelLeftOpen,
  Settings,
  Shield,
  User,
  Users,
} from 'lucide-react';
import { RealtimeStatusTray } from '../../features/realtime';
import { lazy, Suspense, useEffect, useMemo, useState } from 'react';
import { useAuth, useLicense } from '../../app/contexts';
import { getRoleDisplayName } from '../../features/auth';
import { useAppVersion } from '../../hooks/useAppVersion';
import { ConfiguracoesContent, DashboardContent, DashboardUpsell, DiagnosticContent, SystemLogsContent, UsersManagementContent } from '../../features/dashboard';
import { AcessosEstabelecimentoContent } from '../../features/admin/components';
import { LicenseExpiryBanner } from '../components/LicenseExpiryBanner';
import { UpdateNotice } from '../components/UpdateNotice';

// Lab Mode é gateado por variável de build — desabilitado apenas quando VITE_ENABLE_LAB_MODE=false
// Padrão: habilitado (build interno). Uso: npm run build:public seta false via .env.public
const LAB_MODE_ENABLED = import.meta.env.VITE_ENABLE_LAB_MODE !== 'false';

const LabConsolePage = LAB_MODE_ENABLED
  ? lazy(() =>
      import('../../modules/access-control/lab/pages/LabConsolePage').then(m => ({
        default: m.LabConsolePage,
      }))
    )
  : null;

interface NavItem {
  icon: React.ElementType;
  label: string;
  id: string;
  section?: string;
  requiredRoles?: string[];
  badge?: number;
  /** Chave de entitlement que deve ser true (ADMIN_MASTER sempre passa) */
  requiredEntitlement?: string;
}

interface MainLayoutProps {
  onLogout?: () => void;
}

export function MainLayout({ onLogout }: MainLayoutProps) {
  const [activePage, setActivePage] = useState('dashboard');
  const [isCompactSidebar, setIsCompactSidebar] = useState(false);
  const { user, logout, isAdmin, isAdminMaster } = useAuth();
  const { licenseStatus } = useLicense();
  const { version } = useAppVersion();

  const dashboardPremiumEnabled =
    licenseStatus?.entitlements?.dashboardPremium ?? licenseStatus?.dashboardEnabled ?? false;
  const dashboardAtivo = isAdminMaster || (user?.role === 'ADMIN' && dashboardPremiumEnabled);
  const adminAdvancedEnabled = isAdminMaster || (licenseStatus?.entitlements?.adminAdvanced ?? false);
  const updatePolicy = licenseStatus?.updatePolicy;

  useEffect(() => {
    const updateSidebarMode = () => {
      setIsCompactSidebar(window.innerWidth <= 1320 || window.innerHeight <= 820);
    };

    updateSidebarMode();
    window.addEventListener('resize', updateSidebarMode);

    return () => window.removeEventListener('resize', updateSidebarMode);
  }, []);

  const navItems: NavItem[] = [
    { icon: Home, label: 'Painel Geral', id: 'dashboard' },
    {
      icon: LayoutGrid,
      label: 'Acessos',
      id: 'acessos',
      section: 'Cadastros',
      requiredRoles: ['ADMIN', 'ADMIN_MASTER'],
    },
    {
      icon: Users,
      label: 'Usuários',
      id: 'usuarios',
      section: 'Sistema',
      requiredRoles: ['ADMIN', 'ADMIN_MASTER'],
      requiredEntitlement: 'adminAdvanced',
    },
    {
      icon: Settings,
      label: 'Configurações',
      id: 'configuracoes',
      section: 'Sistema',
      requiredRoles: ['ADMIN', 'ADMIN_MASTER'],
      requiredEntitlement: 'adminAdvanced',
    },
    ...(LAB_MODE_ENABLED ? [{
      icon: CircuitBoard,
      label: 'Controladoras',
      id: 'lab-mode',
      section: 'Sistema',
      requiredRoles: ['ADMIN_MASTER'],
    } as NavItem] : []),
    {
      icon: FileText,
      label: 'Logs do Sistema',
      id: 'system-logs',
      section: 'Sistema',
      requiredRoles: ['ADMIN_MASTER'],
    },
    {
      icon: Activity,
      label: 'Diagnóstico',
      id: 'diagnostic',
      section: 'Sistema',
      requiredRoles: ['ADMIN_MASTER'],
    },
  ];

  const visibleNavItems = navItems.filter(item => {
    if (item.requiredRoles && !item.requiredRoles.includes(user?.role || '')) return false;
    // ADMIN_MASTER bypassa verificação de entitlement; ADMIN precisa do entitlement
    if (item.requiredEntitlement && !isAdminMaster) {
      const ent = licenseStatus?.entitlements as Record<string, boolean> | undefined;
      return ent?.[item.requiredEntitlement] ?? false;
    }
    return true;
  });

  const groupedItems = visibleNavItems.reduce((acc, item) => {
    const section = item.section || 'Principal';
    if (!acc[section]) acc[section] = [];
    acc[section].push(item);
    return acc;
  }, {} as Record<string, NavItem[]>);

  const activeItemLabel = useMemo(
    () => visibleNavItems.find(item => item.id === activePage)?.label ?? 'Painel Geral',
    [activePage, visibleNavItems]
  );

  const handleLogout = () => {
    logout();
    onLogout?.();
  };

  const handleNavigate = (itemId: string, requiredRoles?: string[]) => {
    if (requiredRoles && user && !requiredRoles.includes(user.role)) {
      console.warn('[MainLayout] Acesso negado à página:', itemId);
      return;
    }

    setActivePage(itemId);
  };

  const getUserInitials = () => {
    if (user?.fullName) {
      const names = user.fullName.split(' ');
      if (names.length >= 2) {
        return (names[0][0] + names[names.length - 1][0]).toUpperCase();
      }
      return names[0].substring(0, 2).toUpperCase();
    }

    if (user?.username) {
      return user.username.substring(0, 2).toUpperCase();
    }

    return 'U';
  };

  const renderPage = () => {
    if (activePage === 'dashboard') {
      return dashboardAtivo ? <DashboardContent /> : <DashboardUpsell />;
    }

    if (activePage === 'acessos' && (isAdmin || isAdminMaster)) {
      return <AcessosEstabelecimentoContent />;
    }

    if (activePage === 'usuarios' && (isAdminMaster || (isAdmin && adminAdvancedEnabled))) {
      return <UsersManagementContent />;
    }

    if (activePage === 'configuracoes' && (isAdminMaster || (isAdmin && adminAdvancedEnabled))) {
      return <ConfiguracoesContent />;
    }

    if (LAB_MODE_ENABLED && LabConsolePage && activePage === 'lab-mode' && isAdminMaster) {
      return (
        <Suspense fallback={null}>
          <LabConsolePage />
        </Suspense>
      );
    }

    if (activePage === 'system-logs' && isAdminMaster) {
      return <SystemLogsContent />;
    }

    if (activePage === 'diagnostic' && isAdminMaster) {
      return <DiagnosticContent />;
    }

    return null;
  };

  return (
    <div className="flex h-screen w-screen overflow-hidden bg-dark-100 text-dark-700">
      <aside className={`${isCompactSidebar ? 'w-20' : 'w-64'} flex flex-col border-r border-dark-700 bg-dark-800 text-dark-100 shadow-2xl transition-all duration-300`}>
        <div className={`flex h-20 items-center border-b border-white/10 bg-dark-900 ${isCompactSidebar ? 'justify-center px-2' : 'px-4'}`}>
          <div className={`flex items-center ${isCompactSidebar ? 'justify-center' : 'gap-3'} animate-fade-in`}>
            <div className="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-lg bg-white p-1 shadow-sm ring-1 ring-primary-500/25 transition-transform duration-300 hover:scale-110">
              <img src="/icon-comanda.ico" alt="MH Acesso" className="h-full w-full object-contain" />
            </div>
            {!isCompactSidebar && (
              <div className="flex flex-col">
                <span className="text-sm font-bold leading-tight tracking-tight text-white">MH ACESSO - Comandas</span>
                <span className="text-[10px] leading-tight text-dark-300">Sistema de Controle de Comandas</span>
              </div>
            )}
          </div>
        </div>

        <nav className={`flex-1 overflow-y-auto ${isCompactSidebar ? 'px-2 py-4' : 'px-4 py-6'}`}>
          {Object.entries(groupedItems).map(([section, items], sectionIndex) => (
            <div key={section} className="mb-4">
              {section !== 'Principal' && !isCompactSidebar && (
                <p className="mb-2 px-3 text-xs font-semibold uppercase tracking-wider text-dark-300">{section}</p>
              )}
              <ul className="space-y-1">
                {items.map((item, index) => {
                  const isActive = activePage === item.id;
                  return (
                    <li
                      key={item.id}
                      className="animate-fade-in"
                      style={{ animationDelay: `${(sectionIndex * 3 + index) * 50}ms` }}
                    >
                      <button
                        type="button"
                        title={item.label}
                        onClick={() => handleNavigate(item.id, item.requiredRoles)}
                        className={`relative flex w-full items-center rounded-lg text-sm font-medium transition-all duration-200 ${
                          isCompactSidebar ? 'justify-center px-2 py-3' : 'gap-3 px-3 py-2.5'
                        } ${
                          isActive
                            ? 'bg-dark-700 text-white shadow-sm'
                            : 'text-dark-300 hover:translate-x-1 hover:bg-dark-900/45 hover:text-white'
                        }`}
                      >
                        {isActive && (
                          <div className="absolute left-0 top-1/2 h-6 w-1 -translate-y-1/2 animate-slide-in rounded-r-full bg-primary-500" />
                        )}
                        <item.icon
                          className={`h-5 w-5 transition-all duration-200 ${isActive ? 'scale-110 text-primary-500' : 'text-dark-400'}`}
                          strokeWidth={2}
                        />
                        {!isCompactSidebar && <span className="flex-1 text-left">{item.label}</span>}
                        {item.badge !== undefined && item.badge > 0 && !isCompactSidebar && (
                          <span className={`rounded-full px-2 py-0.5 text-xs font-semibold ${
                            isActive ? 'bg-primary-500 text-dark-900' : 'bg-warning-100 text-warning-700'
                          }`}>
                            {item.badge}
                          </span>
                        )}
                        {item.requiredRoles && !item.badge && !isCompactSidebar && (
                          <Shield className="h-3 w-3 text-dark-400" />
                        )}
                      </button>
                    </li>
                  );
                })}
              </ul>
            </div>
          ))}
        </nav>

        <div className={`${isCompactSidebar ? 'p-2' : 'p-4'} space-y-3 border-t border-white/10 bg-dark-900 animate-fade-in`}>
          {user && (
            <div className={`${isCompactSidebar ? 'px-2 py-3' : 'px-3 py-2'} mb-2 rounded-lg border border-white/10 bg-white/5`}>
              <div className={`flex items-center ${isCompactSidebar ? 'justify-center' : 'mb-2 gap-2'}`}>
                <div className={`flex h-6 w-6 flex-shrink-0 items-center justify-center rounded-full ${
                  user.role === 'ADMIN_MASTER'
                    ? 'bg-error-500'
                    : user.role === 'ADMIN'
                      ? 'bg-primary-500'
                      : user.role === 'LIBERADOR'
                        ? 'bg-success-500'
                        : user.role === 'BLOQUEADOR'
                          ? 'bg-warning-500'
                          : 'bg-gray-500'
                }`}>
                  <span className="text-xs font-bold text-dark-900">{getUserInitials()}</span>
                </div>
                {!isCompactSidebar && (
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-xs font-medium text-white">{user.fullName || user.username}</p>
                  </div>
                )}
              </div>
              {!isCompactSidebar && (
                <div className={`rounded-full border px-2 py-0.5 text-center text-[10px] font-medium ${
                  user.role === 'ADMIN_MASTER'
                    ? 'border-error-200 bg-error-50 text-error-700'
                    : user.role === 'ADMIN'
                      ? 'border-primary-500/30 bg-primary-500/15 text-primary-300'
                      : user.role === 'LIBERADOR'
                        ? 'border-success-200 bg-success-50 text-success-700'
                        : user.role === 'BLOQUEADOR'
                          ? 'border-warning-200 bg-warning-50 text-warning-700'
                          : 'border-gray-200 bg-gray-50 text-gray-700'
                }`}>
                  {getRoleDisplayName(user.role)}
                </div>
              )}
            </div>
          )}

          <button
            type="button"
            onClick={handleLogout}
            title="Sair"
            className={`flex w-full items-center rounded-lg text-sm font-medium text-dark-200 transition-all duration-200 hover:bg-white/10 hover:text-white group ${isCompactSidebar ? 'justify-center px-2 py-3' : 'gap-3 px-3 py-2.5'}`}
          >
            <LogOut className="h-5 w-5 transition-transform duration-200 group-hover:scale-110" strokeWidth={2} />
            {!isCompactSidebar && <span>Sair</span>}
          </button>

          <div className={`text-xs text-dark-300 ${isCompactSidebar ? 'text-center' : ''}`}>
            <div className={`flex items-center gap-1.5 ${isCompactSidebar ? 'justify-center' : ''}`}>
              <p className="font-medium">{isCompactSidebar ? `v${version}` : `Versão ${version}`}</p>
              <RealtimeStatusTray variant="dark" />
            </div>
            {!isCompactSidebar && <p className="mt-1">© 2026 MH ACESSO</p>}
          </div>
        </div>
      </aside>

      <div className="flex flex-1 flex-col overflow-hidden">
        <header className={`flex h-14 items-center justify-between border-b border-dark-700 bg-dark-800 text-white shadow-sm animate-slide-in-right ${isCompactSidebar ? 'px-4' : 'px-6'}`}>
          <div className="flex items-center gap-3">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/10 bg-dark-700">
              {isCompactSidebar ? (
                <PanelLeftClose className="h-4 w-4 text-primary-500" />
              ) : (
                <PanelLeftOpen className="h-4 w-4 text-primary-500" />
              )}
            </div>
            <span className="text-base font-semibold tracking-tight text-white">{activeItemLabel}</span>
          </div>

          <div className="flex items-center gap-3">
            <div className="flex items-center gap-2 rounded-md border border-success-100 bg-success-50 px-2.5 py-1 transition-all duration-200 hover:shadow-sm">
              <div className="h-1.5 w-1.5 animate-pulse rounded-full bg-success-500"></div>
              <span className="text-xs font-medium text-success-700">Online</span>
            </div>
            {user && !isCompactSidebar && (
              <>
                <div className="h-4 w-px bg-white/15"></div>
                <div className="flex items-center gap-2 text-sm text-dark-300">
                  <User className="h-4 w-4" />
                  <span className="font-medium">{user.username}</span>
                </div>
              </>
            )}
            <div className="flex h-7 w-7 cursor-pointer items-center justify-center rounded-full border border-primary-200 bg-primary-100 transition-all duration-200 hover:scale-110 hover:shadow-sm">
              <span className="text-xs font-semibold text-dark-900">{getUserInitials()}</span>
            </div>
          </div>
        </header>

        <main className="flex-1 overflow-y-auto bg-dark-50">
          <UpdateNotice />
          {licenseStatus?.isLicensed && updatePolicy && (!updatePolicy.allowed || updatePolicy.updateRequired || updatePolicy.updateAvailable) && (
            <div
              className={`border-b px-6 py-3 text-sm ${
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
          <LicenseExpiryBanner />
          <div className="h-full w-full">
            <div key={activePage} className="h-full animate-fade-in">
              {renderPage()}
            </div>
          </div>
        </main>
      </div>
    </div>
  );
}
