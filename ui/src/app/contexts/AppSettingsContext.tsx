import React, { createContext, useContext, useState, useCallback } from 'react';
import { appSettingsService } from '../../features/setup/services/appSettingsService';

interface AppSettings {
  caminhoXml: string | null;
  loading: boolean;
  error: string | null;
}

interface AppSettingsContextType {
  settings: AppSettings;
  loadSettings: () => Promise<void>;
  refreshSettings: () => Promise<void>;
  updateXmlPath: (path: string) => Promise<void>;
  clearSettings: () => void;
  hasXmlPath: boolean;
}

const AppSettingsContext = createContext<AppSettingsContextType | undefined>(undefined);

export function AppSettingsProvider({ children }: { children: React.ReactNode }) {
  const [settings, setSettings] = useState<AppSettings>({
    caminhoXml: null,
    loading: false,
    error: null,
  });

  /**
   * Carrega as configurações do backend
   */
  const loadSettings = useCallback(async () => {
    try {
      setSettings(prev => ({ ...prev, loading: true, error: null }));
      console.log('[AppSettingsContext] Carregando configurações...');

      const caminhoXml = await appSettingsService.getXmlFolderPath();
      
      console.log(`[AppSettingsContext] Caminho XML carregado: "${caminhoXml}"`);

      setSettings({
        caminhoXml: caminhoXml || null,
        loading: false,
        error: null,
      });
    } catch (error: any) {
      console.error('[AppSettingsContext] Erro ao carregar configurações:', error);
      setSettings({
        caminhoXml: null,
        loading: false,
        error: error.message || 'Erro ao carregar configurações',
      });
    }
  }, []);

  /**
   * Atualiza o caminho da pasta XML
   */
  const updateXmlPath = useCallback(async (path: string) => {
    try {
      setSettings(prev => ({ ...prev, loading: true, error: null }));
      console.log(`[AppSettingsContext] Atualizando caminho XML: "${path}"`);

      await appSettingsService.updateXmlFolderPath(path);

      setSettings({
        caminhoXml: path,
        loading: false,
        error: null,
      });

      console.log('[AppSettingsContext] Caminho XML atualizado no cache');
    } catch (error: any) {
      console.error('[AppSettingsContext] Erro ao atualizar caminho:', error);
      setSettings(prev => ({
        ...prev,
        loading: false,
        error: error.message || 'Erro ao atualizar configuração',
      }));
      throw error;
    }
  }, []);

  /**
   * Limpa as configurações do cache (usado no logout)
   */
  const clearSettings = useCallback(() => {
    console.log('[AppSettingsContext] Limpando configurações do cache');
    setSettings({
      caminhoXml: null,
      loading: false,
      error: null,
    });
  }, []);

  /**
   * Recarrega as configurações do banco (força atualização do cache)
   * Útil para sincronizar quando houver mudanças externas
   */
  const refreshSettings = useCallback(async () => {
    console.log('[AppSettingsContext] Forçando atualização do cache do banco');
    await loadSettings();
  }, [loadSettings]);

  /**
   * Verifica se o caminho XML está configurado
   */
  const hasXmlPath = settings.caminhoXml !== null && settings.caminhoXml !== '';

  return (
    <AppSettingsContext.Provider
      value={{
        settings,
        loadSettings,
        refreshSettings,
        updateXmlPath,
        clearSettings,
        hasXmlPath,
      }}
    >
      {children}
    </AppSettingsContext.Provider>
  );
}

/**
 * Hook para acessar o contexto de configurações
 */
export function useAppSettings() {
  const context = useContext(AppSettingsContext);
  if (context === undefined) {
    throw new Error('useAppSettings deve ser usado dentro de AppSettingsProvider');
  }
  return context;
}
