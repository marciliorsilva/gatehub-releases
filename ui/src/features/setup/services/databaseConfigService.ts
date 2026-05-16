import { ipcService } from '../../../shared/services/ipc.service';

export interface DatabaseConfig {
  type: 'local' | 'network';
  connectionString?: string;
  server?: string;
  port?: string; // Porta opcional (padrão: 1433)
  database?: string;
  username?: string;
  password?: string;
  integratedSecurity?: boolean;
}

/**
 * Serviço para gerenciar configuração do banco de dados via IPC
 */
export const databaseConfigService = {
  /**
   * Busca a configuração atual do banco de dados
   */
  async getConfig(): Promise<DatabaseConfig> {
    try {
      console.log('[databaseConfigService] Buscando configuração...');
      
      const response = await ipcService.send<{ config: DatabaseConfig }>('get-database-config', {});
      
      if (response.data?.config) {
        console.log('[databaseConfigService] ? Configuração recebida:', response.data.config);
        
        // Normalizar dados
        const configRaw: any = response.data.config;
        const config: DatabaseConfig = {
          type: (configRaw.type || configRaw.Type || 'local') as 'local' | 'network',
          connectionString: configRaw.connectionString || configRaw.ConnectionString,
          server: configRaw.server || configRaw.Server || '',
          port: configRaw.port || configRaw.Port || '',
          database: configRaw.database || configRaw.Database || 'MHControladorasDB',
          username: configRaw.username || configRaw.Username || '',
          password: '', // Não retorna senha por segurança
          integratedSecurity: configRaw.integratedSecurity || configRaw.IntegratedSecurity || false
        };
        
        return config;
      }
      
      throw new Error(response.error || 'Resposta inválida do servidor');
    } catch (error) {
      console.error('[databaseConfigService] Erro ao buscar configuração:', error);
      throw error;
    }
  },

  /**
   * Salva a configuração do banco de dados
   */
  async saveConfig(config: DatabaseConfig): Promise<string> {
    try {
      console.log('[databaseConfigService] Salvando configuração...', config);
      
      const response = await ipcService.send<{ message: string }>('save-database-config', config);
      
      if (response.data?.message) {
        console.log('[databaseConfigService] ? Configuração salva');
        return response.data.message;
      }
      
      throw new Error(response.error || 'Erro ao salvar configuração');
    } catch (error) {
      console.error('[databaseConfigService] Erro ao salvar:', error);
      throw error;
    }
  },

  /**
   * Testa a conexão com o banco de dados
   */
  async testConnection(config: DatabaseConfig): Promise<string> {
    try {
      console.log('[databaseConfigService] Testando conexão...', config);
      
      const response = await ipcService.send<{ success: boolean; message: string }>('test-database-connection', config);
      
      if (response.data?.success) {
        console.log('[databaseConfigService] ? Conexão testada com sucesso');
        return response.data.message;
      }
      
      throw new Error(response.error || 'Erro ao testar conexão');
    } catch (error) {
      console.error('[databaseConfigService] Erro ao testar:', error);
      throw error;
    }
  }
};
