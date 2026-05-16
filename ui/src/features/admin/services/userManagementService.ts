import { ipcService } from '../../../shared/services/ipc.service';
import { getCredentials } from '../../auth/services/authService';

export interface User {
  id: number;
  username: string;
  fullName?: string;
  email?: string;
  role: string;
  isActive: boolean;
  createdAt: string;
  lastLogin?: string;
}

export interface CreateUserData {
  username: string;
  password: string;
  fullName: string;
  email?: string;
  role: string;
}

export interface UpdateUserData {
  userId: number;
  fullName?: string;
  email?: string;
  role?: string;
}

export interface ListUsersResponse {
  message: string;
  users: User[];
}

export interface CreateUserResponse {
  message: string;
  user: User;
}

export interface UpdateUserResponse {
  message: string;
  user: User;
}

export interface ToggleUserStatusResponse {
  message: string;
  user: User;
}

/**
 * Serviço para gerenciamento de Usuários via IPC
 */
export class UserManagementService {
  /**
   * Lista todos os Usuários (exceto ADMIN_MASTER)
   */
  async listUsers(): Promise<User[]> {
    try {
      const credentials = getCredentials();
      if (!credentials) {
        throw new Error('Credenciais Não disponíveis. Faça login novamente.');
      }

      const response = await ipcService.send<ListUsersResponse>('listUsers', {
        currentUsername: credentials.username,
        currentPassword: credentials.password,
      });

      if (!response.success || !response.data) {
        throw new Error(response.error || 'Erro ao listar Usuários');
      }

      return response.data.users;
    } catch (error) {
      console.error('[UserManagementService] Erro ao listar Usuários:', error);
      throw error;
    }
  }

  /**
   * Cria um novo Usuário
   */
  async createUser(userData: CreateUserData): Promise<User> {
    try {
      const credentials = getCredentials();
      if (!credentials) {
        throw new Error('Credenciais Não disponíveis. Faça login novamente.');
      }

      // Força o valor do role a ser um dos válidos
      const validRoles = ['OPERADOR_SAIDA', 'OPERADOR_ENTRADA', 'OPERADOR_GERAL', 'ADMIN', 'ADMIN_MASTER'];
      let safeRole = userData.role;
      if (!validRoles.includes(safeRole)) {
        // Tenta corrigir role vinda de label ou valor estranho
        if (safeRole && typeof safeRole === 'string') {
          safeRole = safeRole.trim().toUpperCase();
        }
        if (!validRoles.includes(safeRole)) {
          throw new Error('Perfil de usuário inválido.');
        }
      }
      const response = await ipcService.send<CreateUserResponse>('createUser', {
        currentUsername: credentials.username,
        currentPassword: credentials.password,
        ...userData,
        role: safeRole,
      });

      if (!response.success || !response.data) {
        throw new Error(response.error || 'Erro ao criar Usuário');
      }

      return response.data.user;
    } catch (error) {
      console.error('[UserManagementService] Erro ao criar Usuário:', error);
      throw error;
    }
  }

  /**
   * Atualiza um Usuário existente
   */
  async updateUser(updateData: UpdateUserData): Promise<User> {
    try {
      const credentials = getCredentials();
      if (!credentials) {
        throw new Error('Credenciais Não disponíveis. Faça login novamente.');
      }

      const response = await ipcService.send<UpdateUserResponse>('updateUser', {
        currentUsername: credentials.username,
        currentPassword: credentials.password,
        ...updateData,
      });

      if (!response.success || !response.data) {
        throw new Error(response.error || 'Erro ao atualizar Usuário');
      }

      return response.data.user;
    } catch (error) {
      console.error('[UserManagementService] Erro ao atualizar Usuário:', error);
      throw error;
    }
  }

  /**
   * Reseta a senha de um usuário, gerando uma senha temporária.
   * Retorna a senha temporária em claro para o admin repassar ao usuário.
   */
  async resetUserPassword(userId: number): Promise<string> {
    try {
      const credentials = getCredentials();
      if (!credentials) {
        throw new Error('Credenciais não disponíveis. Faça login novamente.');
      }

      const response = await ipcService.send<{ tempPassword: string }>('resetUserPassword', {
        currentUsername: credentials.username,
        currentPassword: credentials.password,
        userId,
      });

      if (!response.success || !response.data) {
        throw new Error(response.error || 'Erro ao resetar senha');
      }

      return response.data.tempPassword;
    } catch (error) {
      console.error('[UserManagementService] Erro ao resetar senha:', error);
      throw error;
    }
  }

  /**
   * Bloqueia ou desbloqueia um Usuário
   */
  async toggleUserStatus(userId: number, isActive: boolean): Promise<User> {
    try {
      const credentials = getCredentials();
      if (!credentials) {
        throw new Error('Credenciais Não disponíveis. Faça login novamente.');
      }

      const response = await ipcService.send<ToggleUserStatusResponse>('toggleUserStatus', {
        currentUsername: credentials.username,
        currentPassword: credentials.password,
        userId,
        isActive,
      });

      if (!response.success || !response.data) {
        throw new Error(response.error || 'Erro ao alterar status do Usuário');
      }

      return response.data.user;
    } catch (error) {
      console.error('[UserManagementService] Erro ao alterar status:', error);
      throw error;
    }
  }
}

// Singleton
export const userManagementService = new UserManagementService();
