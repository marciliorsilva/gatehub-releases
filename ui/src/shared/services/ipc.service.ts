import type { IPCMessage, IPCResponse } from '../types/webview';

const DEBUG_IPC = import.meta.env.DEV;

function debugLog(...args: unknown[]) {
  if (DEBUG_IPC) {
    console.log(...args);
  }
}

class IPCService {
  private requestCounter = 0;
  private pendingRequests = new Map<string, (response: IPCResponse) => void>();
  private _sessionId: string | null = null;

  setSessionId(id: string | null) { this._sessionId = id; }
  getSessionId(): string | null    { return this._sessionId; }

  constructor() {
    // Garantir que o sistema global de pendingRequests existe
    if (!window.pendingRequests) {
      window.pendingRequests = new Map();
    }

    // Handler global para receber respostas do backend
    if (!window.handleIPCResponse) {
      window.handleIPCResponse = (responseJson: string) => {
        debugLog('[IPC] handleIPCResponse CHAMADO!');
        debugLog('[IPC] responseJson:', responseJson);

        try {
          const response = JSON.parse(responseJson);
          debugLog('[IPC] JSON parseado:', response);

          if (response.requestId && window.pendingRequests?.has(response.requestId)) {
            debugLog('[IPC] Resolvendo callback para:', response.requestId);
            const resolve = window.pendingRequests.get(response.requestId);
            resolve?.(response);
            window.pendingRequests.delete(response.requestId);
          } else {
            debugLog('[IPC] RequestId não encontrado:', response.requestId);
          }
        } catch (error) {
          console.error('[IPC] Erro ao parsear JSON:', error);
        }
      };
      debugLog('[IPC] Handler global registrado!');
    }
  }

  /**
   * Verifica se está rodando no WebView2
   */
  isWebView2(): boolean {
    return typeof window.chrome?.webview !== 'undefined';
  }

  /**
   * Envia mensagem para o backend e aguarda resposta
   */
  async send<T = unknown>(action: string, data?: unknown, timeoutMs = 60000): Promise<IPCResponse<T>> {
    debugLog('[IPC] send() CHAMADO!');
    debugLog('[IPC] action:', action);
    debugLog('[IPC] data:', data);
    debugLog('[IPC] isWebView2():', this.isWebView2());

    if (!this.isWebView2()) {
      debugLog('[IPC] Usando MOCK (não está no WebView2)');
      return this.getMockResponse<T>(action, data);
    }

    const requestId = `req-${++this.requestCounter}`;
    const message: IPCMessage = { action, data, requestId, sessionId: this._sessionId ?? undefined };

    debugLog('[IPC] requestId:', requestId);
    debugLog('[IPC] Enviando para backend via postMessage...');

    return new Promise((resolve) => {
      if (!window.pendingRequests) {
        window.pendingRequests = new Map();
      }

      window.pendingRequests.set(requestId, (response: any) => {
        debugLog('[IPC] Callback executado! Response:', response);
        resolve(response);
      });

      try {
        window.chrome!.webview!.postMessage(message);
        debugLog('[IPC] postMessage enviado com sucesso!');
      } catch (error) {
        console.error('[IPC] Erro no postMessage:', error);
        window.pendingRequests.delete(requestId);
        resolve({
          success: false,
          error: error instanceof Error ? error.message : 'Erro ao enviar mensagem',
          requestId,
        });
        return;
      }

      // Timeout configurável por chamada. Instaladores silenciosos podem levar mais tempo.
      setTimeout(() => {
        if (window.pendingRequests?.has(requestId)) {
          console.error('[IPC] TIMEOUT! RequestId:', requestId);
          window.pendingRequests.delete(requestId);
          resolve({
            success: false,
            error: 'Timeout - Backend não respondeu',
            requestId,
          });
        }
      }, timeoutMs);
    });
  }

  /**
   * Retorna resposta mock para desenvolvimento sem WebView2
   */
  private getMockResponse<T>(action: string, data?: unknown): IPCResponse<T> {
    // Mock para consulta de cartão - tratamento especial
    if (action === 'consultarComandaCartao') {
      const mockCartao = this.getMockConsultaCartao(data);
      if (mockCartao === null) {
        // Simular erro quando cartão não encontrado
        return {
          success: false,
          error: 'Cartão não encontrado',
          requestId: `mock-${Date.now()}`,
        };
      }
      return {
        success: true,
        data: mockCartao as T,
        requestId: `mock-${Date.now()}`,
      };
    }

    const mockResponses: Record<string, unknown> = {
      ping: {
        message: 'pong',
        serverTime: new Date().toISOString(),
        receivedTimestamp: data,
      },
      getStatus: {
        appName: 'MH ACESSO - Sistema de Comandas',
        version: '2.6.1',
        status: 'running',
        uptime: new Date().toISOString(),
        environment: 'development',
        features: ['webview2', 'ipc-communication', 'win32-native'],
      },
      getApplicationStartupStatus: {
        licenseValid: true,
        licenseRequired: false,
        licenseStatus: 'valid',
        databaseConfigured: true,
        setupCompleted: true,
        databaseReachable: true,
        databaseState: 'Healthy',
        nextScreen: 'login',
      },
      checkLocalDb: {
        installed: true,
        message: 'Mock: LocalDB instalado.',
        details: {
          version: 'Mock',
          exePath: 'SqlLocalDB.exe',
          instances: ['MSSQLLocalDB'],
        },
      },
      installLocalDb: {
        installed: true,
        message: 'Mock: LocalDB instalado.',
      },
      checkStartupDependencies: {
        databaseMode: 'REDE',
        localDbRequired: false,
        localDbInstalled: false,
        success: true,
        canContinue: true,
        message: 'Mock: modo rede detectado, ignorando LocalDB.',
      },
      ensureStartupDependencies: {
        databaseMode: 'REDE',
        localDbRequired: false,
        localDbInstalled: false,
        success: true,
        canContinue: true,
        message: 'Mock: modo rede detectado, ignorando LocalDB.',
      },
      checkAppUpdate: {
        isInstalled: false,
        updateAvailable: false,
        checkFailed: false,
        currentVersion: '3.5.1',
        sourceUrl: 'https://github.com/marciliorsilva/mh-acesso-releases',
        isMandatory: false,
        message: 'Mock: aplicação não instalada via Velopack.',
      },
      downloadAppUpdate: {
        downloaded: true,
        message: 'Mock: atualização baixada.',
      },
      applyAppUpdate: {
        started: true,
        message: 'Mock: aplicação da atualização iniciada.',
      },
    };

    const mockData = mockResponses[action] as T | undefined;

    return {
      success: true,
      data: mockData,
      requestId: `mock-${Date.now()}`,
    };
  }

  /**
   * Mock para consulta de cartão - simula diferentes cenários
   */
  private getMockConsultaCartao(data?: unknown): unknown {
    const params = data as { numeroCartao?: number } | undefined;
    const numeroCartao = params?.numeroCartao || 0;

    debugLog(`[IPC Mock] getMockConsultaCartao - numeroCartao: ${numeroCartao}`);

    // Mock: Apenas cartões de 1 a 100 são considerados "cadastrados"
    // Isso permite testar facilmente o cenário de "cartão não encontrado"
    if (numeroCartao <= 0 || numeroCartao > 100) {
      debugLog(`[IPC Mock] Cartão ${numeroCartao} NÃO encontrado (fora do range 1-100)`);
      return null;
    }

    // Simular cartão liberado para números pares
    const jaLiberada = numeroCartao % 2 === 0;

    debugLog(`[IPC Mock] Cartão ${numeroCartao} encontrado - jaLiberada: ${jaLiberada}`);

    return {
      cartao: {
        id: numeroCartao,
        numeroCartao: numeroCartao,
        codigoBarras: `7891234${String(numeroCartao).padStart(6, '0')}`,
        descricao: `Cartão Mock #${numeroCartao}`,
        disponivel: jaLiberada,
        comandaId: numeroCartao,
      },
      comanda: {
        id: numeroCartao,
        numero: numeroCartao,
        statusAtual: jaLiberada ? 'LIBERADA' : 'BLOQUEADA',
        valorConsumo: jaLiberada ? 0 : Math.random() * 100,
        criadoEm: new Date().toISOString(),
        atualizadoEm: new Date().toISOString(),
      },
      jaLiberada,
      mensagem: jaLiberada 
        ? `O cartão #${String(numeroCartao).padStart(3, '0')} já está liberado`
        : `Cartão #${String(numeroCartao).padStart(3, '0')} encontrado - Em uso`,
    };
  }

  /**
   * Ping para testar conectividade
   */
  async ping(): Promise<IPCResponse> {
    return this.send('ping', new Date().toISOString());
  }

  /**
   * Obter status da aplicação
   */
  async getStatus(): Promise<IPCResponse> {
    return this.send('getStatus');
  }
}

// Singleton
export const ipcService = new IPCService();

