/**
 * Serviço de Logging para o Frontend
 * Envia logs para o backend C# via WebView2
 */

type LogLevel = 'debug' | 'info' | 'warning' | 'error';

interface LogData {
  level: LogLevel;
  message: string;
  source?: string;
  stackTrace?: string;
  timestamp?: string;
}

class FrontendLoggerService {
  private isWebView2Available: boolean = false;

  constructor() {
    // Verificar se está rodando no WebView2
    this.isWebView2Available = !!(window as any).chrome?.webview;
  }

  /**
   * Envia log para o backend
   */
  private sendLog(data: LogData): void {
    // Sempre logar no console
    const consoleMethod = data.level === 'error' ? console.error 
      : data.level === 'warning' ? console.warn 
      : data.level === 'debug' ? console.debug 
      : console.log;
    
    const prefix = data.source ? `[${data.source}]` : '[Frontend]';
    consoleMethod(`${prefix} ${data.message}`);

    // Se estiver no WebView2, enviar para o backend
    if (this.isWebView2Available) {
      try {
        const message = {
          action: 'frontend-log',
          requestId: `log-${Date.now()}`,
          data: {
            ...data,
            timestamp: new Date().toISOString()
          }
        };
        
        (window as any).chrome.webview.postMessage(message);
      } catch (error) {
        // Falha silenciosa para não causar loop de erros
        console.warn('[Logger] Falha ao enviar log para backend:', error);
      }
    }
  }

  /**
   * Log de debug
   */
  debug(message: string, source?: string): void {
    this.sendLog({ level: 'debug', message, source });
  }

  /**
   * Log de informação
   */
  info(message: string, source?: string): void {
    this.sendLog({ level: 'info', message, source });
  }

  /**
   * Log de aviso
   */
  warning(message: string, source?: string): void {
    this.sendLog({ level: 'warning', message, source });
  }

  /**
   * Log de erro
   */
  error(message: string, source?: string, error?: Error): void {
    this.sendLog({ 
      level: 'error', 
      message, 
      source,
      stackTrace: error?.stack 
    });
  }

  /**
   * Log de erro com exceção
   */
  exception(error: Error, message?: string, source?: string): void {
    this.sendLog({
      level: 'error',
      message: message || error.message,
      source,
      stackTrace: error.stack
    });
  }

  /**
   * Log de operação IPC
   */
  logIpc(action: string, direction: 'send' | 'receive', data?: unknown): void {
    const safeData = this.maskSensitiveData(data);
    this.sendLog({
      level: 'info',
      message: `[IPC:${direction.toUpperCase()}] ${action} - ${JSON.stringify(safeData)}`,
      source: 'IPC'
    });
  }

  /**
   * Log de navegação
   */
  logNavigation(from: string, to: string): void {
    this.sendLog({
      level: 'info',
      message: `Navegação: ${from} → ${to}`,
      source: 'Router'
    });
  }

  /**
   * Log de autenticação
   */
  logAuth(event: string, success: boolean, username?: string): void {
    const maskedUsername = username ? this.maskUsername(username) : 'unknown';
    this.sendLog({
      level: success ? 'info' : 'warning',
      message: `${event} - Usuário: ${maskedUsername} - ${success ? 'Sucesso' : 'Falha'}`,
      source: 'Auth'
    });
  }

  /**
   * Mascara dados sensíveis
   */
  private maskSensitiveData(data: unknown): unknown {
    if (!data || typeof data !== 'object') return data;

    const sensitiveFields = ['password', 'senha', 'token', 'secret', 'apikey'];
    const result = { ...data } as Record<string, unknown>;

    for (const key of Object.keys(result)) {
      if (sensitiveFields.some(f => key.toLowerCase().includes(f))) {
        result[key] = '********';
      } else if (typeof result[key] === 'object') {
        result[key] = this.maskSensitiveData(result[key]);
      }
    }

    return result;
  }

  /**
   * Mascara username
   */
  private maskUsername(username: string): string {
    if (username.length <= 2) return username;
    return username[0] + '*'.repeat(username.length - 2) + username[username.length - 1];
  }
}

// Instância singleton
export const logger = new FrontendLoggerService();

// Configurar captura global de erros
if (typeof window !== 'undefined') {
  // Erros não capturados
  window.onerror = (message, source, lineno, colno, error) => {
    logger.exception(
      error || new Error(String(message)),
      `Unhandled Error: ${message}`,
      `${source}:${lineno}:${colno}`
    );
    return false; // Permitir que o erro continue propagando
  };

  // Promessas rejeitadas não tratadas
  window.onunhandledrejection = (event) => {
    logger.error(
      `Unhandled Promise Rejection: ${event.reason}`,
      'Promise',
      event.reason instanceof Error ? event.reason : undefined
    );
  };
}

export default logger;
