import { ipcService } from '../../../shared/services/ipc.service';

export interface AppSetting {
  key: string;
  value: string;
}

/**
 * Serviço para gerenciar configurações da aplicação (AppSettings)
 */
export const appSettingsService = {
  /**
   * Obtém uma configuração
   */
  async getSetting(key: string): Promise<string> {
    try {
      console.log(`[appSettingsService] Obtendo setting: ${key}`);
      
      const response = await ipcService.send<{ key: string; value: string }>('get-app-setting', { key });
      
      if (response.data) {
        console.log(`[appSettingsService] Setting obtido: ${key} = ${response.data.value}`);
        return response.data.value;
      }
      
      throw new Error(response.error || 'Erro ao obter configuração');
    } catch (error) {
      console.error('[appSettingsService] Erro ao obter setting:', error);
      throw error;
    }
  },

  /**
   * Atualiza uma configuração
   */
  async updateSetting(key: string, value: string): Promise<void> {
    try {
      console.log(`[appSettingsService] Atualizando setting: ${key} = ${value}`);
      
      const response = await ipcService.send<{ key: string; value: string; message: string }>(
        'update-app-setting', 
        { key, value }
      );
      
      if (response.success) {
        console.log(`[appSettingsService] Setting atualizado: ${key}`);
        return;
      }

      throw new Error(response.error || 'Erro ao atualizar configuração');
    } catch (error) {
      console.error('[appSettingsService] Erro ao atualizar setting:', error);
      throw error;
    }
  },

  /**
   * Obtém o caminho da pasta XML
   */
  async getXmlFolderPath(): Promise<string> {
    return await this.getSetting('CAMINHO_PASTA_XML');
  },

  /**
   * Atualiza o caminho da pasta XML
   */
  async updateXmlFolderPath(path: string): Promise<void> {
    return await this.updateSetting('CAMINHO_PASTA_XML', path);
  },

  /**
   * Abre seletor de pasta
   */
  async selectFolder(currentPath?: string): Promise<string | null> {
    try {
      console.log('[appSettingsService] Abrindo seletor de pasta');
      
      const response = await ipcService.send<{ path: string }>(
        'select-folder', 
        { currentPath: currentPath || '' }
      );
      
      if (response.data) {
        console.log(`[appSettingsService] Pasta selecionada: ${response.data.path}`);
        return response.data.path;
      }
      
      // Seleção cancelada
      if (response.error && response.error.includes('cancelada')) {
        console.log('[appSettingsService] Seleção de pasta cancelada pelo usuário');
        return null;
      }
      
      throw new Error(response.error || 'Erro ao selecionar pasta');
    } catch (error) {
      console.error('[appSettingsService] Erro ao selecionar pasta:', error);
      throw error;
    }
  }
};
