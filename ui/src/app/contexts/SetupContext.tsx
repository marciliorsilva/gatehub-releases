import { createContext, useContext, useState, useEffect, ReactNode } from 'react';
import { checkSetupCompleted } from '../../features/setup/services/databaseSetupService';

export type DatabaseType = 'local' | 'network';

export type SetupStatus = 
  | 'not-started'
  | 'in-progress'
  | 'completed'
  | 'error';

export interface DatabaseConfig {
  type: DatabaseType;
  localPath?: string;
  servidor?: string;
  porta?: string; // Porta opcional (padrão: 1433)
  banco?: string;
  usuario?: string;
}

export interface SetupState {
  status: SetupStatus;
  databaseType: DatabaseType | null;
  databaseConfig: DatabaseConfig | null;
  startedAt: string | null;
  completedAt: string | null;
  errorMessage: string | null;
}

interface SetupContextType {
  setupState: SetupState;
  isSetupCompleted: boolean;
  isSetupInProgress: boolean;
  isLoading: boolean;
  startSetup: (databaseType: DatabaseType) => void;
  updateDatabaseConfig: (config: DatabaseConfig) => void;
  completeSetup: () => void;
  setSetupError: (errorMessage: string) => void;
  resetSetup: () => void;
}

const INITIAL_STATE: SetupState = {
  status: 'not-started',
  databaseType: null,
  databaseConfig: null,
  startedAt: null,
  completedAt: null,
  errorMessage: null,
};

const STORAGE_KEY = 'mhacesso:setup-state';

const SetupContext = createContext<SetupContextType | undefined>(undefined);

interface SetupProviderProps {
  children: ReactNode;
}

export function SetupProvider({ children }: SetupProviderProps) {
  // IMPORTANTE: Iniciar com isLoading=true para evitar redirecionamentos prematuros
  const [setupState, setSetupState] = useState<SetupState>(INITIAL_STATE);
  const [isLoading, setIsLoading] = useState(true);
  const [backendChecked, setBackendChecked] = useState(false);

  // Verificar backend na inicialização
  useEffect(() => {
    verifyBackendSetup();
  }, []);

  // Salvar no localStorage apenas após verificação do backend
  useEffect(() => {
    if (backendChecked && !isLoading) {
      try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(setupState));
        console.log('[SetupContext] Estado salvo no localStorage:', setupState.status);
      } catch (e) {
        console.error('[SetupContext] Erro ao salvar localStorage:', e);
      }
    }
  }, [setupState, isLoading, backendChecked]);

  /**
   * VERIFICA O BACKEND PRIMEIRO - fonte de verdade
   */
  const verifyBackendSetup = async () => {
    console.log('[SetupContext] === INICIANDO VERIFICACAO DO BACKEND ===');
    setIsLoading(true);
    
    try {
      // Verificar backend
      console.log('[SetupContext] Chamando checkSetupCompleted...');
      const result = await checkSetupCompleted();
      console.log('[SetupContext] Resultado do backend:', result);

      if (result.setupCompleted === true) {
        // Backend confirma que setup está completo
        console.log('[SetupContext] BACKEND CONFIRMOU: Setup completo');
        const completedState: SetupState = {
          status: 'completed',
          databaseType: result.databaseType?.toLowerCase() === 'network' ? 'network' : 'local',
          databaseConfig: { type: result.databaseType?.toLowerCase() === 'network' ? 'network' : 'local' },
          startedAt: null,
          completedAt: new Date().toISOString(),
          errorMessage: null,
        };
        setSetupState(completedState);
      } else {
        // Backend diz que setup NAO está completo - LIMPAR localStorage
        console.log('[SetupContext] BACKEND CONFIRMOU: Setup NAO completo');
        console.log('[SetupContext] Limpando localStorage para garantir consistencia...');
        localStorage.removeItem(STORAGE_KEY);
        setSetupState(INITIAL_STATE);
      }
    } catch (error) {
      // Em caso de erro, assumir setup não completo
      console.error('[SetupContext] ERRO ao verificar backend:', error);
      console.log('[SetupContext] Assumindo setup NAO completo por seguranca');
      localStorage.removeItem(STORAGE_KEY);
      setSetupState(INITIAL_STATE);
    } finally {
      setBackendChecked(true);
      setIsLoading(false);
      console.log('[SetupContext] === VERIFICACAO CONCLUIDA ===');
    }
  };

  const startSetup = (databaseType: DatabaseType) => {
    console.log('[SetupContext] Iniciando setup:', databaseType);
    setSetupState({
      status: 'in-progress',
      databaseType,
      databaseConfig: { type: databaseType },
      startedAt: new Date().toISOString(),
      completedAt: null,
      errorMessage: null,
    });
  };

  const updateDatabaseConfig = (config: DatabaseConfig) => {
    setSetupState(prev => ({
      ...prev,
      databaseConfig: { ...prev.databaseConfig, ...config },
    }));
  };

  const completeSetup = () => {
    console.log('[SetupContext] Marcando setup como completo');
    setSetupState(prev => ({
      ...prev,
      status: 'completed',
      completedAt: new Date().toISOString(),
      errorMessage: null,
    }));
  };

  const setSetupError = (errorMessage: string) => {
    console.error('[SetupContext] Erro:', errorMessage);
    setSetupState(prev => ({
      ...prev,
      status: 'error',
      errorMessage,
    }));
  };

  const resetSetup = () => {
    console.log('[SetupContext] RESET do setup');
    localStorage.removeItem(STORAGE_KEY);
    setSetupState(INITIAL_STATE);
  };

  // Getters
  const isSetupCompleted = setupState.status === 'completed';
  const isSetupInProgress = setupState.status === 'in-progress';

  console.log('[SetupContext] Render - isLoading:', isLoading, 'isSetupCompleted:', isSetupCompleted);

  return (
    <SetupContext.Provider value={{
      setupState,
      isSetupCompleted,
      isSetupInProgress,
      isLoading,
      startSetup,
      updateDatabaseConfig,
      completeSetup,
      setSetupError,
      resetSetup,
    }}>
      {children}
    </SetupContext.Provider>
  );
}

export function useSetup() {
  const context = useContext(SetupContext);
  if (!context) {
    throw new Error('useSetup must be used within SetupProvider');
  }
  return context;
}

export function useIsSetupCompleted(): boolean {
  const { isSetupCompleted } = useSetup();
  return isSetupCompleted;
}

export function useDatabaseType(): DatabaseType | null {
  const { setupState } = useSetup();
  return setupState.databaseType;
}
