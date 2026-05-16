import { createContext, useCallback, useContext, useEffect, useState, ReactNode } from 'react';
import {
  checkDatabaseHealth,
  DatabaseHealthCheckResult,
  DatabaseHealthState,
} from '../../features/setup/services/databaseSetupService';
import { useSetup } from './SetupContext';

// ── Tipos ──────────────────────────────────────────────────────────────────────

export type DbCheckStatus = 'idle' | 'checking' | 'healthy' | 'unhealthy';

interface DatabaseContextType {
  /** Estado atual da verificação */
  status: DbCheckStatus;
  /** Atalho: true somente quando status === 'healthy' */
  isHealthy: boolean;
  /** Atalho: true enquanto a verificação está em andamento */
  isChecking: boolean;
  /** Resultado completo da última verificação (null = ainda não verificado) */
  healthResult: DatabaseHealthCheckResult | null;
  /** Timestamp da última verificação */
  lastCheckedAt: Date | null;
  /** Dispara nova verificação manualmente (ex.: botão "Tentar novamente") */
  checkHealth: () => Promise<void>;
}

// ── Contexto ──────────────────────────────────────────────────────────────────

const DatabaseContext = createContext<DatabaseContextType | undefined>(undefined);

// ── Provider ──────────────────────────────────────────────────────────────────

interface DatabaseProviderProps {
  children: ReactNode;
}

export function DatabaseProvider({ children }: DatabaseProviderProps) {
  const { isSetupCompleted, isLoading: isSetupLoading } = useSetup();

  const [status, setStatus] = useState<DbCheckStatus>('idle');
  const [healthResult, setHealthResult] = useState<DatabaseHealthCheckResult | null>(null);
  const [lastCheckedAt, setLastCheckedAt] = useState<Date | null>(null);

  const checkHealth = useCallback(async () => {
    console.log('[DatabaseContext] Iniciando verificação de saúde do banco...');
    setStatus('checking');

    try {
      const result = await checkDatabaseHealth();
      console.log('[DatabaseContext] Resultado:', result.state, '| Saudável:', result.isHealthy);
      setHealthResult(result);
      setStatus(result.isHealthy ? 'healthy' : 'unhealthy');
      setLastCheckedAt(new Date());
    } catch (err) {
      console.error('[DatabaseContext] Erro inesperado:', err);
      const fallback: DatabaseHealthCheckResult = {
        isHealthy: false,
        state: 'UnknownError' as DatabaseHealthState,
        message: 'Erro inesperado ao verificar o banco de dados.',
        technicalDetail: err instanceof Error ? err.message : String(err),
      };
      setHealthResult(fallback);
      setStatus('unhealthy');
      setLastCheckedAt(new Date());
    }
  }, []);

  // Disparar automaticamente quando o setup estiver concluído
  useEffect(() => {
    if (!isSetupLoading && isSetupCompleted) {
      checkHealth();
    }
  }, [isSetupCompleted, isSetupLoading, checkHealth]);

  return (
    <DatabaseContext.Provider
      value={{
        status,
        isHealthy: status === 'healthy',
        isChecking: status === 'checking',
        healthResult,
        lastCheckedAt,
        checkHealth,
      }}
    >
      {children}
    </DatabaseContext.Provider>
  );
}

// ── Hooks ─────────────────────────────────────────────────────────────────────

export function useDatabase() {
  const ctx = useContext(DatabaseContext);
  if (!ctx) {
    throw new Error('useDatabase must be used within DatabaseProvider');
  }
  return ctx;
}
