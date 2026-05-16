/**
 * Serviço de Autenticação
 * Gerencia login, logout e sessão de Usuário
 */
import { ipcService } from '../../../shared/services/ipc.service';

// ============================================
// TIPOS
// ============================================

export interface UserInfo {
  id: number;
  username: string;
  fullName?: string;
  email?: string;
  role: string;
  isAdminMaster: boolean;
  isAdmin: boolean;
  isOperadorSaida: boolean;
  isOperadorEntrada: boolean;
  isOperadorGeral: boolean;
  lastLogin?: string;
  passwordResetRequired?: boolean;
}

export interface LoginCredentials {
  username: string;
  password: string;
  connectionString?: string;
}

export interface LoginResult {
  success: boolean;
  message: string;
  user?: UserInfo;
}

// ============================================
// COMUNICAÇÃO IPC (USA SISTEMA GLOBAL)
// ============================================

// Reutilizar o sistema global de IPC do databaseSetupService
declare global {
  interface Window {
    pendingRequests?: Map<string, (response: any) => void>;
    handleIPCResponse?: (responseJson: string) => void;
  }
}

function sanitizeAuthLog(value: any): any {
  if (value == null || typeof value !== 'object') return value;
  if (Array.isArray(value)) return value.map(sanitizeAuthLog);

  return Object.fromEntries(
    Object.entries(value).map(([key, entry]) => [
      key,
      ['password', 'senha', 'connectionstring', 'token', 'serial'].includes(key.toLowerCase())
        ? '********'
        : sanitizeAuthLog(entry),
    ])
  );
}

/**
 * Invoca ação IPC no backend usando o sistema global
 */
async function invokeIPC(action: string, data?: any): Promise<any> {
  return new Promise((resolve) => {
    const requestId = `${action}-${Date.now()}`;
    
    console.log(`[Auth] Enviando ação: ${action}`);
    console.log(`[Auth] RequestId: ${requestId}`);
    
    // Usar o Map global de pendingRequests
    if (!window.pendingRequests) {
      window.pendingRequests = new Map();
    }
    
    // Registrar callback
    window.pendingRequests.set(requestId, (response: any) => {
      console.log(`[Auth] Resposta recebida para ${action}`);
      resolve(response);
    });
    
    console.log(`[Auth] Callback registrado para ${requestId}`);
    console.log(`[Auth] Total de callbacks pendentes: ${window.pendingRequests.size}`);
    
    // Enviar mensagem
    const message = { action, data, requestId };
    
    if (window.chrome && window.chrome.webview) {
      console.log('[Auth] WebView2 Disponível, enviando via postMessage');
      console.log('[Auth] Mensagem:', sanitizeAuthLog(message));
      window.chrome.webview.postMessage(message);
    } else {
      console.error('[Auth] WebView2 Não Disponível');
      window.pendingRequests.delete(requestId);
      resolve({
        success: false,
        error: 'WebView2 Não Disponível'
      });
      return;
    }
    
    // Timeout de 30 segundos
    setTimeout(() => {
      if (window.pendingRequests && window.pendingRequests.has(requestId)) {
        console.error(`[Auth] TIMEOUT após 30s para ação: ${action}`);
        console.error(`[Auth] RequestId: ${requestId}`);
        console.error(`[Auth] Callbacks ainda pendentes:`, Array.from(window.pendingRequests.keys()));
        window.pendingRequests.delete(requestId);
        resolve({
          success: false,
          error: 'Timeout ao aguardar resposta do backend'
        });
      }
    }, 30000);
  });
}

// ============================================
// FUNÇÕES DE AUTENTICAÇÃO
// ============================================

/**
 * Realiza login no sistema
 */
export async function login(credentials: LoginCredentials): Promise<LoginResult> {
  try {
    console.log('[Auth] Tentando login:', credentials.username);
    
    const response = await invokeIPC('login', {
      username: credentials.username,
      password: credentials.password,
      connectionString: credentials.connectionString
    });

    if (response.success && response.data) {
      console.log('[Auth] Login bem-sucedido');

      const user: UserInfo = {
        id: response.data.user.id,
        username: response.data.user.username,
        fullName: response.data.user.fullName,
        email: response.data.user.email,
        role: response.data.user.role,
        isAdminMaster: response.data.user.isAdminMaster,
        isAdmin: response.data.user.isAdmin,
        isOperadorSaida: response.data.user.isOperadorSaida,
        isOperadorEntrada: response.data.user.isOperadorEntrada,
        isOperadorGeral: response.data.user.isOperadorGeral,
        lastLogin: response.data.user.lastLogin,
        passwordResetRequired: response.data.user.passwordResetRequired ?? false
      };

      // Propagar sessionId para o ipcService (incluso em todas as chamadas subsequentes)
      if (response.data.sessionId) {
        ipcService.setSessionId(response.data.sessionId as string);
      }

      // Não salvar sessão quando senha precisa ser trocada:
      // o usuário ainda não completou o fluxo de autenticação.
      if (!user.passwordResetRequired) {
        saveSession(user);
        saveCredentials(credentials);
      }

      return {
        success: true,
        message: response.data.message,
        user
      };
    } else {
      console.error('[Auth] Falha no login:', response.error);
      return {
        success: false,
        message: response.error || 'Erro ao fazer login'
      };
    }
  } catch (error) {
    console.error('[Auth] Exceção no login:', error);
    return {
      success: false,
      message: error instanceof Error ? error.message : 'Erro desconhecido'
    };
  }
}

/**
 * Troca a senha do usuário (obrigatória após reset pelo admin).
 */
export async function changePassword(
  username: string,
  currentPassword: string,
  newPassword: string
): Promise<{ success: boolean; message: string }> {
  try {
    const response = await invokeIPC('changePassword', { username, currentPassword, newPassword });
    if (response.success && response.data) {
      return { success: true, message: response.data.message };
    }
    return { success: false, message: response.error || 'Erro ao alterar senha' };
  } catch (error) {
    return { success: false, message: error instanceof Error ? error.message : 'Erro desconhecido' };
  }
}

/**
 * Realiza logout do sistema
 */
export function logout(): void {
  console.log('[Auth] Realizando logout');
  ipcService.setSessionId(null);
  clearSession();
}

/**
 * Verifica se há um Usuário logado
 */
export function isAuthenticated(): boolean {
  const session = getSession();
  return session !== null;
}

/**
 * Obtém o Usuário da sessão atual
 */
export function getCurrentUser(): UserInfo | null {
  return getSession();
}

/**
 * Verifica se o Usuário é administrador master
 */
export function isAdminMaster(): boolean {
  const user = getSession();
  return user?.isAdminMaster ?? false;
}

/**
 * Verifica se o Usuário é administrador (master ou admin)
 */
export function isAdmin(): boolean {
  const user = getSession();
  return user?.isAdmin ?? false;
}

/**
 * Verifica se o Usuário é operador de saída
 */
export function isOperadorSaida(): boolean {
  const user = getSession();
  return user?.isOperadorSaida ?? false;
}

/**
 * Verifica se o Usuário é operador de entrada
 */
export function isOperadorEntrada(): boolean {
  const user = getSession();
  return user?.isOperadorEntrada ?? false;
}

/**
 * Verifica se o Usuário é operador geral
 */
export function isOperadorGeral(): boolean {
  const user = getSession();
  return user?.isOperadorGeral ?? false;
}

// ============================================
// GERENCIAMENTO DE SESSÃO
// ============================================

const SESSION_KEY = 'mhacesso:user-session';
const CREDENTIALS_KEY = 'mhacesso:temp-credentials';
let inMemoryCredentials: LoginCredentials | null = null;

/**
 * Salva a sessão do Usuário
 */
function saveSession(user: UserInfo): void {
  try {
    sessionStorage.setItem(SESSION_KEY, JSON.stringify(user));
    console.log('[Auth] Sessão salva');
  } catch (error) {
    console.error('[Auth] Erro ao salvar sessão:', error);
  }
}

/**
 * Salva as credentials temporariamente para operações de gerenciamento
 * ATENÇÃO: Uso apenas durante a sessão ativa, limpo no logout
 */
export function saveCredentials(credentials: LoginCredentials): void {
  try {
    inMemoryCredentials = {
      username: credentials.username,
      password: credentials.password
    };
    sessionStorage.removeItem(CREDENTIALS_KEY);
    console.log('[Auth] Credentials mantidas apenas em memoria');
  } catch (error) {
    console.error('[Auth] Erro ao salvar credentials:', error);
  }
}

/**
 * Obtém as credentials temporárias
 */
export function getCredentials(): LoginCredentials | null {
  try {
    if (inMemoryCredentials) {
      return inMemoryCredentials;
    }

    // Compatibilidade: remove credenciais antigas persistidas antes desta versao.
    const stored = sessionStorage.getItem(CREDENTIALS_KEY);
    if (stored) {
      sessionStorage.removeItem(CREDENTIALS_KEY);
    }

    return null;
  } catch (error) {
    console.error('[Auth] Erro ao obter credentials:', error);
    sessionStorage.removeItem(CREDENTIALS_KEY);
    return null;
  }
}

/**
 * Obtém a sessão do Usuário
 */
function getSession(): UserInfo | null {
  try {
    const stored = sessionStorage.getItem(SESSION_KEY);
    if (stored) {
      return JSON.parse(stored) as UserInfo;
    }
    return null;
  } catch (error) {
    console.error('[Auth] Erro ao obter sessão:', error);
    return null;
  }
}

/**
 * Limpa a sessão do Usuário
 */
function clearSession(): void {
  try {
    inMemoryCredentials = null;
    sessionStorage.removeItem(SESSION_KEY);
    sessionStorage.removeItem(CREDENTIALS_KEY);
    console.log('[Auth] Sessão limpa');
  } catch (error) {
    console.error('[Auth] Erro ao limpar sessão:', error);
  }
}

// ============================================
// VALIDAÇÕES
// ============================================

/**
 * Valida formato do username
 */
export function validateUsername(username: string): { valid: boolean; message?: string } {
  if (!username || username.trim().length === 0) {
    return { valid: false, message: 'Nome de Usuário é Obrigatório' };
  }

  if (username.length < 3) {
    return { valid: false, message: 'Nome de Usuário deve ter no Mínimo 3 caracteres' };
  }

  if (username.length > 50) {
    return { valid: false, message: 'Nome de Usuário deve ter no Máximo 50 caracteres' };
  }

  const validPattern = /^[a-zA-Z0-9_]+$/;
  if (!validPattern.test(username)) {
    return { valid: false, message: 'Nome de Usuário deve conter apenas letras, Números e underscore' };
  }

  return { valid: true };
}

/**
 * Valida formato da senha
 */
export function validatePassword(password: string): { valid: boolean; message?: string } {
  if (!password || password.length === 0) {
    return { valid: false, message: 'Senha é obrigatória' };
  }

  if (password.length < 3) {
    return { valid: false, message: 'Senha deve ter no Mínimo 3 caracteres' };
  }

  return { valid: true };
}

// ============================================
// HELPERS PARA ROLES
// ============================================

/**
 * Retorna o nome amigável do perfil de usuário
 */
export function getRoleDisplayName(role: string): string {
  const roleNames: Record<string, string> = {
    'ADMIN_MASTER': 'Administrador Master',
    'ADMIN': 'Administrador',
    'OPERADOR_SAIDA': 'Operador de Saída',
    'OPERADOR_ENTRADA': 'Operador de Entrada',
    'OPERADOR_GERAL': 'Operador Geral',
    // Compatibilidade com roles antigas (migração)
    'LIBERADOR': 'Liberador (migrar)',
    'BLOQUEADOR': 'Bloqueador (migrar)'
  };
  return roleNames[role] || role;
}

/**
 * Retorna a cor da badge para cada perfil
 */
export function getRoleColor(role: string): string {
  const roleColors: Record<string, string> = {
    'ADMIN_MASTER': 'error',      // Vermelho para Master
    'ADMIN': 'primary',            // Amarelo para Admin
    'OPERADOR_SAIDA': 'success',   // Verde para Operador de Saída
    'OPERADOR_ENTRADA': 'warning', // Laranja para Operador de Entrada
    'OPERADOR_GERAL': 'info',      // Azul para Operador Geral
    // Compatibilidade com roles antigas
    'LIBERADOR': 'success',
    'BLOQUEADOR': 'warning'
  };
  return roleColors[role] || 'gray';
}
