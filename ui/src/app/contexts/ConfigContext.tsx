import { createContext, useContext, useState, useEffect, ReactNode } from 'react';
import { databaseConfigService, type DatabaseConfig } from '../../features/setup/services/databaseConfigService';

interface SystemConfig {
  isConfigured: boolean;
  databaseType?: 'local' | 'network';
  connectionString?: string;
}

interface ConfigContextValue {
  config: SystemConfig;
  isSystemConfigured: boolean;
  saveConfig: (config: Partial<SystemConfig>) => void;
  resetConfig: () => void;
  testDatabaseConnection: (
    type: 'local' | 'network',
    connectionString?: string,
    params?: Omit<DatabaseConfig, 'type'>
  ) => Promise<{ success: boolean; message: string }>;
  setupDatabase: (
    type: 'local' | 'network',
    connectionString?: string,
    params?: Omit<DatabaseConfig, 'type'>
  ) => Promise<{ success: boolean; message: string }>;
}

const ConfigContext = createContext<ConfigContextValue | undefined>(undefined);

const STORAGE_KEY = 'system_config';

export function ConfigProvider({ children }: { children: ReactNode }) {
  const [config, setConfig] = useState<SystemConfig>({ isConfigured: false });

  // Carregar configuração do localStorage ao iniciar
  useEffect(() => {
    const stored = localStorage.getItem(STORAGE_KEY);
    if (stored) {
      try {
        setConfig(JSON.parse(stored));
      } catch (e) {
        console.error('[ConfigContext] Erro ao ler configuração:', e);
      }
    }
  }, []);

  const saveConfig = (newConfig: Partial<SystemConfig>) => {
    const updated = { ...config, ...newConfig, isConfigured: true };
    setConfig(updated);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(updated));
  };

  const resetConfig = () => {
    setConfig({ isConfigured: false });
    localStorage.removeItem(STORAGE_KEY);
  };

  /**
   * Testa conexão com o banco de dados via IPC real (backend C#).
   */
  const testDatabaseConnection = async (
    type: 'local' | 'network',
    connectionString?: string,
    params?: Omit<DatabaseConfig, 'type'>
  ): Promise<{ success: boolean; message: string }> => {
    try {
      const dbConfig: DatabaseConfig = { type, connectionString, ...params };
      console.log('[ConfigContext] Testando conexão via IPC:', dbConfig);
      const message = await databaseConfigService.testConnection(dbConfig);
      return { success: true, message };
    } catch (error) {
      const message = error instanceof Error ? error.message : 'Erro ao testar conexão';
      console.error('[ConfigContext] Erro ao testar conexão:', message);
      return { success: false, message };
    }
  };

  /**
   * Salva a configuração do banco de dados via IPC real (backend C#)
   * e atualiza o localStorage após confirmação do backend.
   */
  const setupDatabase = async (
    type: 'local' | 'network',
    connectionString?: string,
    params?: Omit<DatabaseConfig, 'type'>
  ): Promise<{ success: boolean; message: string }> => {
    try {
      const dbConfig: DatabaseConfig = { type, connectionString, ...params };
      console.log('[ConfigContext] Salvando configuração via IPC:', dbConfig);
      const message = await databaseConfigService.saveConfig(dbConfig);
      // Só atualiza localStorage após confirmação do backend
      saveConfig({ databaseType: type, connectionString });
      return { success: true, message };
    } catch (error) {
      const message = error instanceof Error ? error.message : 'Erro ao configurar banco de dados';
      console.error('[ConfigContext] Erro ao configurar banco:', message);
      return { success: false, message };
    }
  };

  const value: ConfigContextValue = {
    config,
    isSystemConfigured: config.isConfigured,
    saveConfig,
    resetConfig,
    testDatabaseConnection,
    setupDatabase,
  };

  return <ConfigContext.Provider value={value}>{children}</ConfigContext.Provider>;
}

export function useConfig() {
  const context = useContext(ConfigContext);
  if (context === undefined) {
    throw new Error('useConfig must be used within a ConfigProvider');
  }
  return context;
}
