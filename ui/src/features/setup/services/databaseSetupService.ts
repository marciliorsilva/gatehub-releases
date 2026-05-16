/**
 * Servico de Configuracao de Banco de Dados
 * Integrado com backend via IPC para operacoes reais
 */

// ============================================
// SISTEMA DE CALLBACKS GLOBAL PARA IPC
// ============================================

/**
 * Sistema global de IPC compartilhado por todos os servicos
 */
declare global {
  interface Window {
    pendingRequests?: Map<string, (response: any) => void>;
    handleIPCResponse?: (responseJson: string) => void;
  }
}

const SENSITIVE_KEYS = ['senha', 'password', 'connectionString', 'token', 'serial', 'accessToken', 'GitHubAccessToken'];

function sanitizeForLog(value: any): any {
  if (value == null || typeof value !== 'object') return value;
  if (Array.isArray(value)) return value.map(sanitizeForLog);

  return Object.fromEntries(
    Object.entries(value).map(([key, entry]) => [
      key,
      SENSITIVE_KEYS.some(sensitive => sensitive.toLowerCase() === key.toLowerCase())
        ? '********'
        : sanitizeForLog(entry),
    ])
  );
}

// Inicializar sistema global se nao existir
if (typeof window !== 'undefined' && !window.pendingRequests) {
  window.pendingRequests = new Map<string, (response: any) => void>();
  console.log('[IPC] Sistema global de pendingRequests inicializado');
}

/**
 * Processa resposta IPC (usado tanto por handleIPCResponse quanto por message event)
 */
function processIPCResponse(response: any) {
  console.log('[IPC] Processando resposta:', response);
  console.log('[IPC] RequestId:', response.requestId);
  
  const callback = window.pendingRequests?.get(response.requestId);
  
  if (callback) {
    console.log('[IPC] Callback encontrado, executando...');
    callback(response);
    window.pendingRequests?.delete(response.requestId);
    console.log('[IPC] Callback executado e removido');
  } else {
    console.warn('[IPC] Nenhum callback registrado para requestId:', response.requestId);
    console.warn('[IPC] Callbacks pendentes:', Array.from(window.pendingRequests?.keys() || []));
  }
}

/**
 * Handler global que o backend pode chamar diretamente via ExecuteScriptAsync
 * Exposto como window.handleIPCResponse para ser acessivel do C#
 */
if (typeof window !== 'undefined' && !window.handleIPCResponse) {
  window.handleIPCResponse = function(responseJson: string) {
    console.log('[IPC] Backend chamou handleIPCResponse');
    console.log('[IPC] Raw response length:', responseJson.length);
    
    try {
      const response = JSON.parse(responseJson);
      processIPCResponse(response);
    } catch (e) {
      console.error('[IPC] Erro ao processar resposta:', e);
      console.error('[IPC] Response JSON que causou erro length:', responseJson.length);
    }
  };
  
  console.log('[IPC] window.handleIPCResponse registrado globalmente');
}

/**
 * Listener para mensagens enviadas via PostWebMessageAsJson (thread-safe)
 * O backend usa isso quando esta em uma thread diferente da UI
 */
if (typeof window !== 'undefined' && window.chrome?.webview) {
  window.chrome.webview.addEventListener('message', (event: any) => {
    console.log('[IPC] Mensagem recebida via PostWebMessageAsJson');
    console.log('[IPC] Event data:', event.data);
    
    try {
      // event.data ja eh um objeto JSON (nao string)
      const response = typeof event.data === 'string' ? JSON.parse(event.data) : event.data;
      processIPCResponse(response);
    } catch (e) {
      console.error('[IPC] Erro ao processar mensagem:', e);
    }
  });
  
  console.log('[IPC] Listener PostWebMessageAsJson registrado');
}


// ============================================
// TIPOS
// ============================================

// Tipos de retorno
export interface DatabaseCheckResult {
  status: 'success' | 'notFound' | 'error';
  message: string;
  details?: string;
}

export interface DatabaseSetupResult {
  success: boolean;
  message: string;
  details?: string;
  database?: {
    name: string;
    instance: string;
    sizeMB: number;
    userCount: number;
    comandaCount: number;
  };
}

// Configuração de rede
export interface NetworkDatabaseConfig {
  servidor: string;
  porta?: string;
  banco: string;
  usuario: string;
  senha: string;
}

// Interface do IPC
interface IPCResponse {
  success: boolean;
  data?: any;
  error?: string;
  requestId?: string;
}

// ============================================
// COMUNICAÇÃO IPC
// ============================================

/**
 * Invoca uma ação IPC no backend usando o sistema global
 */
async function invokeIPC(action: string, data?: any): Promise<IPCResponse> {
  return new Promise((resolve) => {
    const requestId = `${action}-${Date.now()}`;
    
    console.log(`[IPC] 📤 Enviando ação: ${action}`);
    console.log(`[IPC]    RequestId: ${requestId}`);
    console.log(`[IPC]    Data:`, sanitizeForLog(data));
    
    // Garantir que o Map global existe
    if (!window.pendingRequests) {
      window.pendingRequests = new Map();
      console.log('[IPC] 🌐 Criando Map global de pendingRequests');
    }
    
    // Registrar callback ANTES de enviar mensagem (usando Map global)
    window.pendingRequests.set(requestId, (response) => {
      console.log(`[IPC] 📥 Resposta recebida para ${action}`);
      console.log(`[IPC]    Success: ${response.success}`);
      resolve(response);
    });
    
    console.log(`[IPC] ? Callback registrado para ${requestId}`);
    console.log(`[IPC] Total de callbacks pendentes: ${window.pendingRequests.size}`);
    
    // Enviar mensagem para o backend
    const message = { action, data, requestId };
    
    if (window.chrome && window.chrome.webview) {
      console.log('[IPC] ? WebView2 Disponível, enviando via postMessage');
      console.log('[IPC] Mensagem:', sanitizeForLog(message));
      window.chrome.webview.postMessage(message);
    } else {
      console.error('[IPC] ❌ WebView2 Não Disponível');
      window.pendingRequests.delete(requestId);
      resolve({
        success: false,
        error: 'WebView2 Não Disponível'
      });
      return;
    }
    
    // Timeout de 30 segundos
    setTimeout(() => {
      if (window.pendingRequests?.has(requestId)) {
        console.error(`[IPC] ⏱️ TIMEOUT após 30s para ação: ${action}`);
        console.error(`[IPC]    RequestId: ${requestId}`);
        console.error(`[IPC]    Callbacks ainda pendentes:`, Array.from(window.pendingRequests.keys()));
        window.pendingRequests.delete(requestId);
        resolve({
          success: false,
          error: 'Timeout ao aguardar resposta do backend (30s)'
        });
      }
    }, 30000);
  });
}

// ============================================
// VERIFICAÇÃO DE LOCALDB
// ============================================

/**
 * Verifica se LocalDB está instalado
 */
export async function checkLocalDb(): Promise<{
  installed: boolean;
  message: string;
  details?: {
    version: string;
    exePath: string;
    instances: string[];
  };
}> {
  try {
    console.log('[IPC] Verificando LocalDB...');
    const response = await invokeIPC('checkLocalDb');

    if (response.success && response.data) {
      console.log('[IPC] LocalDB check resultado:', response.data);
      return {
        installed: response.data.installed,
        message: response.data.message,
        details: response.data.details
      };
    } else {
      console.error('[IPC] Erro ao verificar LocalDB:', response.error);
      return {
        installed: false,
        message: response.error || 'Erro ao verificar LocalDB'
      };
    }
  } catch (error) {
    console.error('[IPC] Exceção ao verificar LocalDB:', error);
    return {
      installed: false,
      message: 'Erro de comunicação com o backend'
    };
  }
}

/**
 * Instala/inicializa LocalDB
 */
export async function installLocalDb(): Promise<{
  success: boolean;
  installed: boolean;
  message: string;
}> {
  try {
    console.log('[IPC] Instalando LocalDB...');
    const response = await invokeIPC('installLocalDb');

    if (response.success && response.data) {
      console.log('[IPC] LocalDB instalado:', response.data);
      return {
        success: true,
        installed: response.data.installed,
        message: response.data.message
      };
    } else {
      console.error('[IPC] Erro ao instalar LocalDB:', response.error);
      return {
        success: false,
        installed: false,
        message: response.error || 'Erro ao instalar LocalDB'
      };
    }
  } catch (error) {
    console.error('[IPC] Exceção ao instalar LocalDB:', error);
    return {
      success: false,
      installed: false,
      message: 'Erro de comunicação com o backend'
    };
  }
}

/**
 * Cria o banco de dados local completo
 */
export async function createLocalDatabase(): Promise<DatabaseSetupResult> {
  try {
    console.log('[IPC] Criando banco de dados local...');
    const response = await invokeIPC('createLocalDatabase');

    if (response.success && response.data) {
      console.log('[IPC] Banco criado:', response.data);
      return {
        success: true,
        message: response.data.message,
        database: response.data.database
      };
    } else {
      console.error('[IPC] Erro ao criar banco:', response.error);
      return {
        success: false,
        message: response.error || 'Erro ao criar banco de dados'
      };
    }
  } catch (error) {
    console.error('[IPC] Exceção ao criar banco:', error);
    return {
      success: false,
      message: 'Erro de comunicação com o backend'
    };
  }
}

/**
 * Verifica banco de dados local (fluxo completo: check → install → create)
 */
export async function checkLocalDatabase(): Promise<DatabaseCheckResult> {
  try {
    // 1. Verificar se LocalDB está instalado
    const checkResult = await checkLocalDb();

    if (checkResult.installed) {
      // LocalDB instalado - verificar se banco existe
      // (criar banco é responsabilidade de createLocalDatabase)
      return {
        status: 'success',
        message: 'LocalDB instalado',
        details: checkResult.message
      };
    } else {
      // LocalDB Não instalado
      return {
        status: 'notFound',
        message: 'LocalDB Não instalado',
        details: checkResult.message
      };
    }
  } catch (error) {
    console.error('[Setup] Erro ao verificar LocalDB:', error);
    return {
      status: 'error',
      message: 'Erro ao verificar banco de dados',
      details: error instanceof Error ? error.message : 'Erro desconhecido'
    };
  }
}

/**
 * Testa Conexão com banco em rede
 */
export async function testNetworkConnection(
  config: NetworkDatabaseConfig
): Promise<DatabaseSetupResult> {
  try {
    console.log('[IPC] Testando Conexão de rede...');
    console.log('[IPC]   Servidor:', config.servidor);
    console.log('[IPC]   Banco:', config.banco);
    console.log('[IPC]   Usuário:', config.usuario);

    const response = await invokeIPC('testNetworkConnection', config);

    if (response.success && response.data) {
      console.log('[IPC] ? Conexão testada com sucesso:', response.data);
      return {
        success: true,
        message: response.data.message,
        details: response.data.details
      };
    } else {
      // Capturar detalhes do erro (pode vir em response.data.details ou response.error)
      const errorDetails = response.data?.details || response.error || 'Erro desconhecido';
      const errorMessage = response.error || 'Erro ao testar conexão';

      console.error('[IPC] ? Erro ao testar Conexão:');
      console.error('[IPC]   Mensagem:', errorMessage);
      console.error('[IPC]   Detalhes:', errorDetails);
      console.error('[IPC]   Response completo:', response);

      return {
        success: false,
        message: errorMessage,
        details: errorDetails
      };
    }
  } catch (error) {
    console.error('[IPC] ? Exceção ao testar Conexão:', error);
    return {
      success: false,
      message: 'Erro de comunicação com o backend',
      details: error instanceof Error ? error.message : 'Erro desconhecido'
    };
  }
}

/**
 * Cria banco de dados em rede
 */
export async function createNetworkDatabase(
  config: NetworkDatabaseConfig
): Promise<DatabaseSetupResult> {
  try {
    console.log('[IPC] Criando banco em rede...');
    const response = await invokeIPC('createNetworkDatabase', config);

    if (response.success && response.data) {
      console.log('[IPC] Banco em rede criado:', response.data);
      return {
        success: true,
        message: response.data.message
      };
    } else {
      console.error('[IPC] Erro ao criar banco em rede:', response.error);
      return {
        success: false,
        message: response.error || 'Erro ao criar banco em rede'
      };
    }
  } catch (error) {
    console.error('[IPC] Exceção ao criar banco em rede:', error);
    return {
      success: false,
      message: 'Erro de comunicação com o backend'
    };
  }
}

/**
 * Verifica banco de dados em rede
 */
export async function checkNetworkDatabase(
  config: NetworkDatabaseConfig
): Promise<DatabaseCheckResult> {
  // Validar configurações
  if (!config.servidor || !config.banco || !config.usuario || !config.senha) {
    return {
      status: 'error',
      message: 'Configuração inválida',
      details: 'Todos os campos são Obrigatórios.'
    };
  }

  try {
    // Testar Conexão
    const result = await testNetworkConnection(config);

    if (result.success) {
      return {
        status: 'success',
        message: result.message,
        details: result.details
      };
    } else {
      return {
        status: 'error',
        message: result.message,
        details: result.details
      };
    }
  } catch (error) {
    return {
      status: 'error',
      message: 'Erro ao verificar banco em rede',
      details: error instanceof Error ? error.message : 'Erro desconhecido'
    };
  }
}

/**
 * Gera uma connection string SQL Server
 */
export function generateConnectionString(config: NetworkDatabaseConfig): string {
  return `Server=${config.servidor};Database=${config.banco};User Id=${config.usuario};Password=${config.senha};TrustServerCertificate=True;`;
}

/**
 * Valida formato de connection string SQL Server
 */
export function validateConnectionString(connectionString: string): boolean {
  const requiredParts = ['Server=', 'Database=', 'User'];
  return requiredParts.every(part => connectionString.includes(part));
}

/**
 * Verifica se o setup foi concluído consultando o backend (appsettings.json)
 */
export async function checkSetupCompleted(): Promise<{
  setupCompleted: boolean;
  databaseType?: string;
  hasConnectionString?: boolean;
  error?: string;
}> {
  try {
    console.log('[IPC] Verificando se setup foi concluído no backend...');
    const response = await invokeIPC('check-setup-completed');

    if (response.success && response.data) {
      console.log('[IPC] Setup status:', response.data);
      return {
        setupCompleted: response.data.setupCompleted === true,
        databaseType: response.data.databaseType,
        hasConnectionString: response.data.hasConnectionString
      };
    } else {
      console.error('[IPC] Erro ao verificar setup:', response.error);
      return {
        setupCompleted: false,
        error: response.error || 'Erro ao verificar status do setup'
      };
    }
  } catch (error) {
    console.error('[IPC] Exceção ao verificar setup:', error);
    return {
      setupCompleted: false,
      error: 'Erro de comunicação com o backend'
    };
  }
}

// ============================================
// SAÚDE DO BANCO DE DADOS
// ============================================

export type DatabaseHealthState =
  | 'Healthy'
  | 'Degraded'
  | 'MissingConfiguration'
  | 'Unavailable'
  | 'Timeout'
  | 'InvalidCredentials'
  | 'DatabaseNotFound'
  | 'SchemaInvalid'
  | 'UnknownError';

export interface DatabaseHealthCheckResult {
  isHealthy: boolean;
  state: DatabaseHealthState;
  message: string;
  technicalDetail?: string;
  missingTables?: string[];
  comandaUsoActiveUniqueIndexExists?: boolean;
  duplicateActiveComandaUsos?: Array<{ comandaId: number; total: number }>;
}

/**
 * Verifica a saúde do banco de dados (4 camadas: config → conectividade → existência → esquema)
 */
export async function checkDatabaseHealth(): Promise<DatabaseHealthCheckResult> {
  try {
    console.log('[IPC] Verificando saúde do banco de dados...');
    const response = await invokeIPC('check-database-health');

    if (response.success && response.data) {
      console.log('[IPC] Saúde do banco:', response.data);
      return {
        isHealthy: response.data.isHealthy === true,
        state: (response.data.state as DatabaseHealthState) ?? 'UnknownError',
        message: response.data.message ?? '',
        technicalDetail: response.data.technicalDetail ?? undefined,
        missingTables: response.data.missingTables ?? undefined,
        comandaUsoActiveUniqueIndexExists: response.data.comandaUsoActiveUniqueIndexExists ?? undefined,
        duplicateActiveComandaUsos: response.data.duplicateActiveComandaUsos ?? undefined,
      };
    } else {
      console.error('[IPC] Erro ao verificar saúde do banco:', response.error);
      return {
        isHealthy: false,
        state: 'UnknownError',
        message: response.error ?? 'Erro ao verificar banco de dados',
      };
    }
  } catch (error) {
    console.error('[IPC] Exceção ao verificar saúde do banco:', error);
    return {
      isHealthy: false,
      state: 'UnknownError',
      message: 'Erro de comunicação com o backend',
      technicalDetail: error instanceof Error ? error.message : String(error),
    };
  }
}

/**
 * Obtém a configuração atual do banco de dados do backend
 */
export async function getDatabaseConfig(): Promise<{
  success: boolean;
  isConfigured: boolean;
  config?: {
    type: string;
    connectionString: string;
    server?: string;
    database?: string;
    user?: string;
  };
  error?: string;
}> {
  try {
    console.log('[IPC] Obtendo configuração do banco de dados...');
    const response = await invokeIPC('get-database-config');

    if (response.success && response.data) {
      const config = response.data.config;
      const isConfigured = !!(config?.connectionString && config.connectionString.trim() !== '');

      console.log('[IPC] Configuração obtida:', { isConfigured, type: config?.type });

      return {
        success: true,
        isConfigured,
        config: {
          type: config?.type || 'local',
          connectionString: config?.connectionString || '',
          server: config?.server,
          database: config?.database,
          user: config?.user
        }
      };
    } else {
      console.error('[IPC] Erro ao obter configuração:', response.error);
      return {
        success: false,
        isConfigured: false,
        error: response.error || 'Erro ao obter configuração do banco'
      };
    }
  } catch (error) {
    console.error('[IPC] Exceção ao obter configuração:', error);
    return {
      success: false,
      isConfigured: false,
      error: 'Erro de comunicação com o backend'
    };
  }
}


