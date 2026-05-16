/**
 * App.tsx - Ponto de entrada da aplicação MH Controladoras
 *
 * Fluxo de startup sem login:
 * 1. Welcome → Dependencies → getApplicationStartupStatus
 * 2. nextScreen = 'license'       → /license
 * 3. nextScreen = 'setupDatabase' → /setup
 * 4. nextScreen = null            → /controladoras (tela principal)
 *
 * Nota: App.tsx será refatorado na Fase 4 com ControladorasApp próprio.
 * Por ora redireciona para o LabConsolePage (acessado via /controladoras).
 */

import { lazy, Suspense, useEffect, useState } from 'react';
import { HashRouter, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { AppSettingsProvider, ConfigProvider, DatabaseProvider, LicenseProvider, SetupProvider, useDatabase, useLicense, useSetup } from './app/contexts';
import { ensureStartupDependencies } from './app/services/dependencyService';
import { getApplicationStartupStatus, type ApplicationStartupStatus } from './app/services/startupService';
import { AppLoadingScreen, DependencyLoadingScreen, WelcomeScreen } from './shared';
import { DatabaseUnavailableScreen } from './shared/components/DatabaseUnavailableScreen';
import { ErrorBoundary } from './shared/components/ErrorBoundary';
import { LicenseNetworkErrorScreen } from './shared/components/LicenseNetworkErrorScreen';

const LicenseActivation = lazy(() => import('./features/license').then(m => ({ default: m.LicenseActivation })));
const ResetPage = lazy(() => import('./features/setup').then(m => ({ default: m.ResetPage })));
const SetupPage = lazy(() => import('./features/setup').then(m => ({ default: m.SetupPage })));
const LabConsolePage = lazy(() => import('./modules/access-control/lab/pages/LabConsolePage').then(m => ({ default: m.LabConsolePage })));

function RequireDatabase({ children }: { children: React.ReactNode }) {
  const { isSetupCompleted, isLoading: isSetupLoading } = useSetup();
  const { status, isChecking, isHealthy, healthResult, checkHealth } = useDatabase();

  if (isSetupLoading) {
    return <AppLoadingScreen message="Verificando configuração..." />;
  }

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

          <Route
            path="/controladoras"
            element={
              <RequireLicense>
                <RequireDatabase>
                  <ErrorBoundary>
                    <LabConsolePage />
                  </ErrorBoundary>
                </RequireDatabase>
              </RequireLicense>
            }
          />

          <Route path="/" element={<Navigate to="/controladoras" replace />} />
          <Route path="*" element={<Navigate to="/controladoras" replace />} />
        </Routes>
      </Suspense>
    </ErrorBoundary>
  );
}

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
    if (!welcomeDone || dependencyReady || dependencyWarning || startupPassed) return;

    let cancelled = false;

    const ensureSqlLocalDb = async () => {
      try {
        setDependencyStep('checking');
        const status = await ensureStartupDependencies();
        if (cancelled) return;
        if (!status.success) {
          setDependencyStep('error');
          setDependencyWarning(status.message || 'Não foi possível validar o ambiente local.');
          return;
        }
        setDependencyReady(true);
        setDependencyWarning(null);
      } catch (error) {
        if (!cancelled) {
          setDependencyStep('error');
          setDependencyWarning('Não foi possível validar o ambiente local. O sistema continuará utilizando a configuração atual.');
        }
      }
    };

    ensureSqlLocalDb();
    return () => { cancelled = true; };
  }, [welcomeDone, dependencyReady, dependencyWarning, dependencyAttempt, startupPassed]);

  useEffect(() => {
    if (!welcomeDone || !dependencyReady || startupStatus || startupError) return;

    let cancelled = false;

    getApplicationStartupStatus()
      .then((status) => { if (!cancelled) setStartupStatus(status); })
      .catch((error) => {
        if (!cancelled) setStartupError(error instanceof Error ? error.message : String(error));
      });

    return () => { cancelled = true; };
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

  useEffect(() => {
    if (!isBlocking && !startupPassed && (!startupTarget || location.pathname === startupTarget)) {
      setStartupPassed(true);
    }
  }, [isBlocking, startupPassed, startupTarget, location.pathname]);

  if (startupPassed) return <>{children}</>;

  if (!welcomeDone) return <WelcomeScreen />;

  if (dependencyWarning) {
    return (
      <div className="fixed inset-0 z-[9999] flex items-center justify-center bg-gradient-to-br from-dark-800 to-dark-900 px-6">
        <div className="w-full max-w-md rounded-lg border border-white/10 bg-white p-6 text-center shadow-xl animate-fade-in">
          <img src="/icon-comanda.ico" alt="MH Controladoras" className="mx-auto mb-4 h-14 w-14 object-contain" />
          <h2 className="text-xl font-bold text-dark-900">Aviso de ambiente</h2>
          <p className="mt-3 text-sm text-dark-600">{dependencyWarning}</p>
          <div className="mt-6 flex justify-center gap-3">
            <button type="button" className="rounded-md border border-dark-200 px-4 py-2 text-sm font-semibold text-dark-700 transition hover:bg-dark-50"
              onClick={() => { setDependencyWarning(null); setDependencyReady(true); }}>
              Continuar
            </button>
            <button type="button" className="rounded-md bg-primary-500 px-4 py-2 text-sm font-semibold text-dark-950 transition hover:bg-primary-600"
              onClick={() => { setDependencyWarning(null); setDependencyStep('checking'); setDependencyAttempt((v) => v + 1); }}>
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

  if (isLicenseChecking) return <DependencyLoadingScreen message="Validando licença..." progress={55} />;
  if (!startupStatus && !startupError) return <DependencyLoadingScreen message="Verificando componentes..." progress={35} />;
  if (startupTarget && location.pathname !== startupTarget) return <Navigate to={startupTarget} replace />;
  if (isSetupLoading) return <DependencyLoadingScreen message="Verificando configuração..." progress={70} />;
  if (isSetupCompleted && (dbStatus === 'idle' || isDbChecking)) return <DependencyLoadingScreen message="Verificando banco de dados..." progress={85} />;

  return <>{children}</>;
}

function App() {
  useEffect(() => {
    document.title = 'MH Controladoras';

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
                <StartupGate>
                  <AppRoutes />
                </StartupGate>
              </AppSettingsProvider>
            </ConfigProvider>
          </DatabaseProvider>
        </SetupProvider>
      </LicenseProvider>
    </HashRouter>
  );
}

export default App;
