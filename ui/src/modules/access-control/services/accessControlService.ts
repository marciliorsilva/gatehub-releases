import { ipcService } from '../../../shared/services/ipc.service';
import type {
  TurnstileConfig,
  TurnstileStatus,
  ConnectionTestResult,
  CommandResult,
  DiagnosticsReport,
  TurnstileCommandPayload,
} from '../types';

// =============================================================================
// Service de controle de acesso — wrapper IPC para o módulo AccessControl
// =============================================================================

export const accessControlService = {
  // ---------------------------------------------------------------------------
  // Configurações
  // ---------------------------------------------------------------------------

  /** Lista todas as configurações de controladoras salvas */
  async getConfigs(): Promise<TurnstileConfig[]> {
    const response = await ipcService.send<{ configs: TurnstileConfig[] }>('ac-get-configs');
    if (!response.success) throw new Error(response.error ?? 'Erro ao carregar configurações');
    return response.data?.configs ?? [];
  },

  /** Retorna uma configuração pelo ID */
  async getConfigById(id: number): Promise<TurnstileConfig> {
    const response = await ipcService.send<{ config: TurnstileConfig }>('ac-get-configs', { id });
    if (!response.success) throw new Error(response.error ?? 'Configuração não encontrada');
    return response.data!.config;
  },

  /** Salva ou atualiza uma configuração (id=0 cria nova) */
  async saveConfig(config: Omit<TurnstileConfig, 'createdAt' | 'updatedAt'>): Promise<TurnstileConfig> {
    const response = await ipcService.send<{ config: TurnstileConfig }>('ac-save-config', config);
    if (!response.success) throw new Error(response.error ?? 'Erro ao salvar configuração');
    return response.data!.config;
  },

  // ---------------------------------------------------------------------------
  // Conexão
  // ---------------------------------------------------------------------------

  /** Testa conexão UDP com a controladora */
  async testConnection(config: Pick<TurnstileConfig,
    'ipAddress' | 'udpPort' | 'tcp1Port' | 'tcp2Port' | 'deviceAddress' | 'udpTimeoutMs' | 'tcpTimeoutMs'
  >): Promise<ConnectionTestResult> {
    const response = await ipcService.send<ConnectionTestResult>('ac-test-connection', config);
    if (!response.success) throw new Error(response.error ?? 'Erro no teste de conexão');
    return response.data!;
  },

  // ---------------------------------------------------------------------------
  // Status
  // ---------------------------------------------------------------------------

  /** Lê o status atual da controladora via UDP */
  async getStatus(config: Pick<TurnstileConfig,
    'ipAddress' | 'udpPort' | 'tcp1Port' | 'tcp2Port' | 'deviceAddress' | 'udpTimeoutMs'
  >): Promise<TurnstileStatus> {
    const response = await ipcService.send<TurnstileStatus>('ac-get-status', config);
    if (!response.success) throw new Error(response.error ?? 'Erro ao ler status');
    return response.data!;
  },

  // ---------------------------------------------------------------------------
  // Comandos
  // ---------------------------------------------------------------------------

  /** Envia um comando à controladora (relé, LED ou display) */
  async sendCommand(
    config: Pick<TurnstileConfig,
      'ipAddress' | 'udpPort' | 'tcp1Port' | 'tcp2Port' | 'deviceAddress' | 'tcpTimeoutMs'
    >,
    command: TurnstileCommandPayload
  ): Promise<CommandResult> {
    const response = await ipcService.send<CommandResult>('ac-send-command', {
      ...config,
      ...command,
    });
    if (!response.success) throw new Error(response.error ?? 'Erro ao enviar comando');
    return response.data!;
  },

  /** Atalho: liga relé */
  async turnOnRelay(config: TurnstileConfig, relay: 1 | 2) {
    return accessControlService.sendCommand(config, { commandType: 'relay', target: relay, action: 'on' });
  },

  /** Atalho: desliga relé */
  async turnOffRelay(config: TurnstileConfig, relay: 1 | 2) {
    return accessControlService.sendCommand(config, { commandType: 'relay', target: relay, action: 'off' });
  },

  /** Atalho: relé temporizado */
  async timedRelay(config: TurnstileConfig, relay: 1 | 2, durationTicks: number) {
    return accessControlService.sendCommand(config, {
      commandType: 'relay', target: relay, action: 'timed', durationTicks,
    });
  },

  /** Atalho: liga LED */
  async turnOnLed(config: TurnstileConfig, led: 2 | 3) {
    return accessControlService.sendCommand(config, { commandType: 'led', target: led, action: 'on' });
  },

  /** Atalho: desliga LED */
  async turnOffLed(config: TurnstileConfig, led: 2 | 3) {
    return accessControlService.sendCommand(config, { commandType: 'led', target: led, action: 'off' });
  },

  /** Atalho: envia texto ao display */
  async sendDisplay(config: TurnstileConfig, text: string) {
    return accessControlService.sendCommand(config, { commandType: 'display', text });
  },

  // ---------------------------------------------------------------------------
  // Diagnóstico
  // ---------------------------------------------------------------------------

  /** Executa diagnóstico completo da controladora */
  async runDiagnostics(config: Pick<TurnstileConfig,
    'ipAddress' | 'udpPort' | 'tcp1Port' | 'tcp2Port' | 'deviceAddress' | 'udpTimeoutMs' | 'tcpTimeoutMs'
  >): Promise<DiagnosticsReport> {
    const response = await ipcService.send<DiagnosticsReport>('ac-run-diagnostics', config);
    if (!response.success) throw new Error(response.error ?? 'Erro no diagnóstico');
    return response.data!;
  },
};
