/**
 * App.tsx - Ponto de entrada da aplicação
 * Configura rotas, providers e estrutura geral.
 *
 * Observacao:
 * A configuração inicial do banco deve ser validada pelo app em toda primeira
 * execução. Instaladores como Velopack não configuram banco/licença, então o
 * bootstrap precisa bloquear o login e direcionar para /license ou /setup.
 */

import { lazy, Suspense, useEffect, useState } from 'react';
import { HashRouter, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { AppSettingsProvider, AuthProvider, ConfigProvider, DatabaseProvider, LicenseProvider, SetupProvider, useAuth, useDatabase, useLicense, useSetup } from './app/contexts';
import { ensureStartupDependencies } from './app/services/dependencyService';
import { getApplicationStartupStatus, type ApplicationStartupStatus } from './app/services/startupService';
import { AppLoadingScreen, AtendimentoLayout, DependencyLoadingScreen, MainLayout, WelcomeScreen } from './shared';
import { DatabaseUnavailableScreen } from './shared/components/DatabaseUnavailableScreen';
import { ErrorBoundary } from './shared/components/ErrorBoundary';
import { LicenseNetworkErrorScreen } from './shared/components/LicenseNetworkErrorScreen';

// Code splitting por rota: cada feature carrega seu chunk separado.
// O chunk inicial fica menor — carregamento mais rápido no WebView2.
const BloqueioComandas = lazy(() => import('./features/atendimento').then(m => ({ default: m.BloqueioComandas })));
const LiberacaoComandas = lazy(() => import('./features/atendimento').then(m => ({ default: m.LiberacaoComandas })));
const TerminalOperadorGeral = lazy(() => import('./features/atendimento').then(m => ({ default: m.TerminalOperadorGeral })));
const ForcePasswordChangePage = lazy(() => import('./features/auth').then(m => ({ default: m.ForcePasswordChangePage })));
const LoginPage = lazy(() => import('./features/auth').then(m => ({ default: m.LoginPage })));
const LicenseActivation = lazy(() => import('./features/license').then(m => ({ default: m.LicenseActivation })));
const ResetPage = lazy(() => import('./features/setup').then(m => ({ default: m.ResetPage })));
const SetupPage = lazy(() => import('./features/setup').then(m => ({ default: m.SetupPage })));
const TerminalEntradaHibrido = lazy(() => import('./features/terminais').then(m => ({ default: m.TerminalEntradaHibrido })));

/**
 * Bloqueia rotas que precisam de banco até a verificação de saúde passar.
 *
 * Fluxo:
 * 1. Setup ainda carregando → tela de carregamento (evita passar antes de saber o estado)
 * 2. Setup não concluído    → passa direto (SetupProvider cuida de redirecionar para /setup)
 * 3. Setup concluído        → aguarda verificação de saúde do banco
 *    a. idle/checking       → tela de carregamento "Verificando banco..."
 *    b. unhealthy           → DatabaseUnavailableScreen com retry
 *    c. healthy             → renderiza filhos normalmente
 */
function RequireDatabase({ children }: { children: React.ReactNode }) {
  const { isSetupCompleted, isLoading: isSetupLoading } = useSetup();
  const { status, isChecking, isHealthy, healthResult, checkHealth } = useDatabase();

  // Setup ainda em andamento — não deixar nada passar até sabermos o estado real
  if (isSetupLoading) {
    return <AppLoadingScreen message="Verificando configuração..." />;
  }

  // Setup não concluído: primeira execução/reconfiguração, não permitir login
  if (!isSetupCompleted) {
    return <Navigate to="/setup" replace />;
  }

  if (isChecking || status === 'idle') {
    return <AppLoadingScreen message="Verificando banco de dados..." />;
  }

  if (!isHealthy) {
    return <DatabaseUnavailableScreen result={healthResult} onRetry={checkHealth} />;
  }

  return <>{children}</>;
}

function RequireLicense({ children }: { children: React.ReactNode }) {
  const { isLicensed, isChecking, licenseStatus, checkLicense } = useLicense();

  if (isChecking) {
    return <AppLoadingScreen message="Validando licença..." />;
  }

  if (isLicensed) {
    return <>{children}</>;
  }

  if (licenseStatus?.status === 'network_error') {
    return <LicenseNetworkErrorScreen status={licenseStatus} onRetry={checkLicense} />;
  }

  return <Navigate to="/license" replace />;
}

function RequireAuth({ children }: { children: React.ReactNode }) {
  const { isAuthenticated, isLoading } = useAuth();

  if (isLoading) {
    return <AppLoadingScreen message="Verificando autenticação..." />;
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  return <>{children}</>;
}

function RedirectIfAuth({ children }: { children: React.ReactNode }) {
  const { isAuthenticated, user } = useAuth();

  if (isAuthenticated && user) {
    if (user.isOperadorSaida) {
      return <Navigate to="/atendimento/liberacao" replace />;
    }

    if (user.isOperadorEntrada) {
      return <Navigate to="/atendimento/bloqueio" replace />;
    }

    if (user.isOperadorGeral) {
      return <Navigate to="/atendimento/geral" replace />;
    }

    return <Navigate to="/dashboard" replace />;
  }

  return <>{children}</>;
}

function AppRoutes() {
  return (
    <ErrorBoundary>
      <Suspense fallback={<AppLoadingScreen message="Carregando..." />}>
        <Routes>
          <Route path="/license" element={<LicenseActivation />} />

          <Route
            path="/setup"
            element={
              <RequireLicense>
                <SetupPage />
              </RequireLicense>
            }
          />

          <Route path="/reset" element={<ResetPage />} />

          <Route path="/change-password" element={<ForcePasswordChangePage />} />

          <Route
            path="/login"
            element={
              <RequireLicense>
                <RequireDatabase>
                  <RedirectIfAuth>
                    <LoginPage />
                  </RedirectIfAuth>
                </RequireDatabase>
              </RequireLicense>
            }
          />

          <Route
            path="/dashboard"
            element={
              <RequireLicense>
                <RequireDatabase>
                  <RequireAuth>
                    <MainLayout />
                  </RequireAuth>
                </RequireDatabase>
              </RequireLicense>
            }
          />

          <Route
            path="/atendimento"
            element={
              <RequireLicense>
                <RequireDatabase>
                  <RequireAuth>
                    <AtendimentoLayout />
                  </RequireAuth>
                </RequireDatabase>
              </RequireLicense>
            }
          >
            <Route path="bloqueio" element={<ErrorBoundary><BloqueioComandas /></ErrorBoundary>} />
            <Route path="liberacao" element={<ErrorBoundary><LiberacaoComandas /></ErrorBoundary>} />
            <Route path="geral" element={<ErrorBoundary><TerminalOperadorGeral /></ErrorBoundary>} />
            <Route path="consumo" element={<ErrorBoundary><TerminalEntradaHibrido /></ErrorBoundary>} />
          </Route>

          <Route path="/" element={<Navigate to="/login" replace />} />
          <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
      </Suspense>
    </ErrorBoundary>
  );
}

/**
 * Orquestra a sequência de inicialização de forma visível e sequencial:
 * 1. Welcome curto — janela abre com identidade visual do produto
 * 2. Preparando ambiente — aguarda status inicial do backend
 * 3. Validando licença — aguarda LicenseProvider concluir
 * 4. Verificando configuração — aguarda SetupProvider concluir
 * 5. Verificando banco de dados — aguarda DatabaseProvider concluir (apenas se setup ok)
 * 6. Renderiza <AppRoutes /> normalmente
 *
 * IMPORTANTE: após o startup inicial ser concluído (startupPassed = true),
 * este gate nunca mais bloqueia. Verificações mid-session (ex.: após o usuário
 * concluir o setup) são responsabilidade de RequireDatabase por rota, não
 * do StartupGate. Sem esse controle, o SetupPage seria desmontado durante o
 * health check pós-setup e remontaria do zero em /setup, mostrando SetupStart
 * ao invés de SetupComplete.
 */
function StartupGate({ children }: { children: React.ReactNode }) {
  const { isChecking: isLicenseChecking } = useLicense();
  const { isLoading: isSetupLoading, isSetupCompleted } = useSetup();
  const { status: dbStatus, isChecking: isDbChecking } = useDatabase();
  const location = useLocation();
  const [welcomeDone, setWelcomeDone] = useState(false);
  const [startupPassed, setStartupPassed] = useState(false);
  const [startupStatus, setStartupStatus] = useState<ApplicationStartupStatus | null>(null);
  const [startupError, setStartupError] = useState<string | null>(null);
  const [dependencyReady, setDependencyReady] = useState(false);
  const [dependencyStep, setDependencyStep] = useState<'checking' | 'installing' | 'error'>('checking');
  const [dependencyWarning, setDependencyWarning] = useState<string | null>(null);
  const [dependencyAttempt, setDependencyAttempt] = useState(0);

  useEffect(() => {
    const timer = setTimeout(() => setWelcomeDone(true), 1200);
    return () => clearTimeout(timer);
  }, []);

  useEffect(() => {
    if (!welcomeDone || dependencyReady || dependencyWarning || startupPassed) {
      return;
    }

    let cancelled = false;

    const ensureSqlLocalDb = async () => {
      try {
        setDependencyStep('checking');
        const status = await ensureStartupDependencies();

        if (cancelled) {
          return;
        }

        if (!status.success) {
          console.warn('[StartupGate] Aviso não bloqueante ao preparar dependências:', status.message);
          setDependencyStep('error');
          setDependencyWarning(status.message || 'Não foi possível validar o ambiente local. O sistema continuará utilizando a configuração atual.');
          return;
        }

        setDependencyReady(true);
        setDependencyWarning(null);
      } catch (error) {
        if (!cancelled) {
          const message = error instanceof Error ? error.message : String(error);
          console.error('[StartupGate] Erro não bloqueante ao preparar dependências:', message);
          setDependencyStep('error');
          setDependencyWarning('Não foi possível validar o ambiente local. O sistema continuará utilizando a configuração atual.');
        }
      }
    };

    ensureSqlLocalDb();

    return () => {
      cancelled = true;
    };
  }, [welcomeDone, dependencyReady, dependencyWarning, dependencyAttempt, startupPassed]);

  useEffect(() => {
    if (!welcomeDone || !dependencyReady || startupStatus || startupError) {
      return;
    }

    let cancelled = false;

    getApplicationStartupStatus()
      .then((status) => {
        if (!cancelled) {
          console.log('[StartupGate] Startup status:', status);
          setStartupStatus(status);
        }
      })
      .catch((error) => {
        if (!cancelled) {
          const message = error instanceof Error ? error.message : String(error);
          console.error('[StartupGate] Erro ao verificar startup:', message);
          setStartupError(message);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [welcomeDone, dependencyReady, startupStatus, startupError]);

  const startupTarget =
    startupStatus?.nextScreen === 'license'
      ? '/license'
      : startupStatus?.nextScreen === 'setupDatabase'
        ? '/setup'
        : null;

  const isBlocking =
    !welcomeDone ||
    !dependencyReady ||
    (!startupStatus && !startupError) ||
    isLicenseChecking ||
    isSetupLoading ||
    (isSetupCompleted && (dbStatus === 'idle' || isDbChecking));

  // Quando o bloqueio de startup limpar pela primeira vez, marca como passado.
  // A partir daí, nunca bloqueia novamente (mid-session).
  useEffect(() => {
    if (!isBlocking && !startupPassed && (!startupTarget || location.pathname === startupTarget)) {
      setStartupPassed(true);
    }
  }, [isBlocking, startupPassed, startupTarget, location.pathname]);

  // Startup já concluído: nunca bloquear novamente
  if (startupPassed) {
    return <>{children}</>;
  }

  if (!welcomeDone) {
    return <WelcomeScreen />;
  }

  if (dependencyWarning) {
    return (
      <div className="fixed inset-0 z-[9999] flex items-center justify-center bg-gradient-to-br from-dark-800 to-dark-900 px-6">
        <div className="w-full max-w-md rounded-lg border border-white/10 bg-white p-6 text-center shadow-xl animate-fade-in">
          <img src="/icon-comanda.ico" alt="MH Acesso" className="mx-auto mb-4 h-14 w-14 object-contain" />
          <h2 className="text-xl font-bold text-dark-900">Aviso de ambiente</h2>
          <p className="mt-3 text-sm text-dark-600">{dependencyWarning}</p>
          <div className="mt-6 flex justify-center gap-3">
            <button
              type="button"
              className="rounded-md border border-dark-200 px-4 py-2 text-sm font-semibold text-dark-700 transition hover:bg-dark-50"
              onClick={() => {
                setDependencyWarning(null);
                setDependencyReady(true);
              }}
            >
              Continuar
            </button>
            <button
              type="button"
              className="rounded-md bg-primary-500 px-4 py-2 text-sm font-semibold text-dark-950 transition hover:bg-primary-600"
              onClick={() => {
                setDependencyWarning(null);
                setDependencyStep('checking');
                setDependencyAttempt((value) => value + 1);
              }}
            >
              Tentar novamente
            </button>
          </div>
        </div>
      </div>
    );
  }

  if (!dependencyReady) {
    return (
      <DependencyLoadingScreen
        message={dependencyStep === 'installing' ? 'Instalando SQL LocalDB...' : 'Verificando componentes...'}
        progress={dependencyStep === 'installing' ? 65 : 35}
      />
    );
  }

  if (isLicenseChecking) {
    return <DependencyLoadingScreen message="Validando licença..." progress={55} />;
  }

  if (!startupStatus && !startupError) {
    return <DependencyLoadingScreen message="Verificando componentes..." progress={35} />;
  }

  if (startupTarget && location.pathname !== startupTarget) {
    return <Navigate to={startupTarget} replace />;
  }

  if (isSetupLoading) {
    return <DependencyLoadingScreen message="Verificando configuração..." progress={70} />;
  }

  if (isSetupCompleted && (dbStatus === 'idle' || isDbChecking)) {
    return <DependencyLoadingScreen message="Verificando banco de dados..." progress={85} />;
  }

  return <>{children}</>;
}

function App() {
  useEffect(() => {
    document.title = 'MH Acesso - Sistema de Comandas';

    const updateCompactMode = () => {
      const compactMode = window.innerWidth <= 1366 || window.innerHeight <= 820;
      document.body.classList.toggle('compact-ui', compactMode);
    };

    updateCompactMode();
    window.addEventListener('resize', updateCompactMode);

    return () => {
      window.removeEventListener('resize', updateCompactMode);
      document.body.classList.remove('compact-ui');
    };
  }, []);

  return (
    <HashRouter>
      <LicenseProvider>
        <SetupProvider>
          <DatabaseProvider>
            <ConfigProvider>
              <AppSettingsProvider>
                <AuthProvider>
                  <StartupGate>
                    <AppRoutes />
                  </StartupGate>
                </AuthProvider>
              </AppSettingsProvider>
            </ConfigProvider>
          </DatabaseProvider>
        </SetupProvider>
      </LicenseProvider>
    </HashRouter>
  );
}

export default App;
