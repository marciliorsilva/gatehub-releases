import { ipcService } from './ipc.service';

interface AppStatus {
  appName: string;
  version: string;
  status: string;
  uptime: string;
  environment: string;
  features: string[];
}

/**
 * Serviço de versão — busca a versão do backend via IPC e a cacheia em memória.
 * A versão tem como fonte única de verdade o campo <InformationalVersion>
 * do arquivo comandasXml.csproj; o backend a expõe via action "getStatus".
 */
class VersionService {
  private _version: string | null = null;
  private _fetchPromise: Promise<string> | null = null;

  /**
   * Retorna a versão do app.
   * Na primeira chamada, faz a requisição IPC; nas seguintes, retorna o cache.
   */
  async getVersion(): Promise<string> {
    if (this._version !== null) return this._version;

    // Evita chamadas paralelas simultâneas — reutiliza a mesma Promise
    if (this._fetchPromise) return this._fetchPromise;

    this._fetchPromise = ipcService
      .send<AppStatus>('getStatus')
      .then((res) => {
        const version = res.data?.version ?? '0.0.0';
        this._version = version;
        return version;
      })
      .catch(() => {
        // Em caso de falha, retorna fallback sem travar a UI
        const fallback = '0.0.0';
        this._version = fallback;
        return fallback;
      })
      .finally(() => {
        this._fetchPromise = null;
      });

    return this._fetchPromise;
  }

  /** Invalida o cache (útil após atualização do sistema em runtime). */
  invalidate(): void {
    this._version = null;
    this._fetchPromise = null;
  }
}

export const versionService = new VersionService();
