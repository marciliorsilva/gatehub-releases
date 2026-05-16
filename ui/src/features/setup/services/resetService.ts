/**
 * Serviço para resetar configurações da aplicação
 */

import { ipcService } from '../../../shared/services/ipc.service';

interface ResetStatistics {
  configCount: number;
  appSettingsCount: number;
  usersCount: number;
  comandasCount: number;
}

interface ResetResponse {
  success: boolean;
  message?: string;
  statistics?: ResetStatistics;
  error?: string;
}

class ResetService {
  /**
   * Reseta todas as configurações no backend
   */
  async resetBackendConfigurations(): Promise<ResetResponse> {
    try {
      console.log('[ResetService] Resetando configurações do backend...');

      // Usar ipcService ao invés de window.electronAPI
      const response = await ipcService.send<{
        message: string;
        statistics: ResetStatistics;
      }>('reset-configurations', {});

      if (response.success && response.data) {
        console.log('[ResetService] OK - Configurações do backend resetadas');
        console.log('[ResetService] Estatísticas:', response.data.statistics);
        
        return {
          success: true,
          message: response.data.message,
          statistics: response.data.statistics,
        };
      } else {
        console.error('[ResetService] ERRO - Ao resetar backend:', response.error);
        return {
          success: false,
          error: response.error || 'Erro desconhecido ao resetar backend',
        };
      }
    } catch (error) {
      console.error('[ResetService] ERRO - Exceção ao resetar backend:', error);
      return {
        success: false,
        error: error instanceof Error ? error.message : 'Erro desconhecido',
      };
    }
  }

  /**
   * Limpa todo o localStorage
   */
  clearLocalStorage(): void {
    try {
      console.log('[ResetService] Limpando localStorage...');
      
      const keys = Object.keys(localStorage);
      console.log(`[ResetService] ${keys.length} itens no localStorage`);
      
      localStorage.clear();
      
      console.log('[ResetService] OK - localStorage limpo');
    } catch (error) {
      console.error('[ResetService] ERRO - Ao limpar localStorage:', error);
      throw error;
    }
  }

  /**
   * Limpa apenas o estado do setup
   */
  clearSetupState(): void {
    try {
      console.log('[ResetService] Limpando estado do setup...');
      
      localStorage.removeItem('mhacesso:setup-state');
      
      console.log('[ResetService] OK - Estado do setup limpo');
    } catch (error) {
      console.error('[ResetService] ERRO - Ao limpar setup:', error);
      throw error;
    }
  }

  /**
   * Limpa apenas o token de autenticação
   */
  clearAuthToken(): void {
    try {
      console.log('[ResetService] Limpando token de autenticação...');
      
      localStorage.removeItem('mhacesso:auth-token');
      localStorage.removeItem('mhacesso:current-user');
      
      console.log('[ResetService] OK - Token de autenticação limpo');
    } catch (error) {
      console.error('[ResetService] ERRO - Ao limpar auth:', error);
      throw error;
    }
  }

  /**
   * Reset completo: backend + frontend
   */
  async resetComplete(): Promise<ResetResponse> {
    try {
      console.log('[ResetService] Iniciando reset completo...');

      // 1. Resetar backend
      const backendResult = await this.resetBackendConfigurations();
      
      if (!backendResult.success) {
        console.error('[ResetService] ERRO - Falha no reset do backend');
        return backendResult;
      }

      // 2. Limpar localStorage
      this.clearLocalStorage();

      console.log('[ResetService] OK - Reset completo concluído');

      return {
        success: true,
        message: 'Aplicação resetada com sucesso',
        statistics: backendResult.statistics,
      };
    } catch (error) {
      console.error('[ResetService] ERRO - No reset completo:', error);
      return {
        success: false,
        error: error instanceof Error ? error.message : 'Erro desconhecido',
      };
    }
  }

  /**
   * Reset completo para nova configuração de banco de dados
   * Reseta appsettings.json no backend e limpa todo o localStorage
   */
  async resetForNewSetup(): Promise<ResetResponse> {
    try {
      console.log('[ResetService] ========================================');
      console.log('[ResetService] RESET PARA NOVA CONFIGURAÇÃO DE BANCO');
      console.log('[ResetService] ========================================');

      // 1. Chamar backend para resetar appsettings.json
      const response = await ipcService.send<{
        message: string;
        resetCompleted: boolean;
      }>('reset-for-new-setup', {});

      if (!response.success) {
        console.error('[ResetService] ERRO - Ao resetar backend:', response.error);
        return {
          success: false,
          error: response.error || 'Erro ao resetar backend',
        };
      }

      console.log('[ResetService] ✓ Backend resetado:', response.data?.message);

      // 2. Limpar TODO o localStorage
      this.clearLocalStorage();

      // 3. Limpar sessionStorage
      sessionStorage.clear();

      console.log('[ResetService] ✓ Storage local limpo');
      console.log('[ResetService] ========================================');
      console.log('[ResetService] RESET CONCLUÍDO - REDIRECIONANDO PARA SETUP');
      console.log('[ResetService] ========================================');

      return {
        success: true,
        message: 'Sistema resetado para nova configuração',
      };
    } catch (error) {
      console.error('[ResetService] ERRO - No reset para nova configuração:', error);
      return {
        success: false,
        error: error instanceof Error ? error.message : 'Erro desconhecido',
      };
    }
  }

  /**
   * Reset apenas da configuração de pasta XML
   */
  async resetXmlFolder(): Promise<ResetResponse> {
    try {
      console.log('[ResetService] Resetando configuração de pasta XML...');

      // Aqui você pode adicionar um handler específico no backend
      // Por enquanto, usa o reset completo de backend
      const result = await this.resetBackendConfigurations();

      if (result.success) {
        console.log('[ResetService] OK - Pasta XML resetada');
      }

      return result;
    } catch (error) {
      console.error('[ResetService] ERRO - Ao resetar pasta XML:', error);
      return {
        success: false,
        error: error instanceof Error ? error.message : 'Erro desconhecido',
      };
    }
  }

  /**
   * Recarrega a página após reset
   */
  reloadPage(): void {
    console.log('[ResetService] Recarregando página...');
    window.location.reload();
  }

  /**
   * Fecha a aplicação após reset
   */
  async closeApplication(): Promise<void> {
    try {
      console.log('[ResetService] Fechando aplicação...');
      
      // Chamar IPC para fechar aplicação
      await ipcService.send('close-application', {});
      
      // Se não fechar em 2 segundos, recarregar como fallback
      setTimeout(() => {
        console.log('[ResetService] Fallback: recarregando página...');
        window.location.reload();
      }, 2000);
    } catch (error) {
      console.error('[ResetService] Erro ao fechar aplicação:', error);
      // Fallback: recarregar página
      window.location.reload();
    }
  }

  /**
   * Redireciona para página de setup
   */
  redirectToSetup(): void {
    console.log('[ResetService] Redirecionando para setup...');
    window.location.href = '/setup';
  }

  /**
   * Redireciona para página de login
   */
  redirectToLogin(): void {
    console.log('[ResetService] Redirecionando para login...');
    window.location.href = '/login';
  }
}

export const resetService = new ResetService();
export type { ResetResponse, ResetStatistics };
