import type { TurnstileStatus } from '../types';

interface Props {
  status: TurnstileStatus | null;
  loading?: boolean;
  onRefresh?: () => void;
}

interface IndicatorProps {
  label: string;
  active: boolean;
  activeColor?: string;
}

function Indicator({ label, active, activeColor = 'bg-green-500' }: IndicatorProps) {
  return (
    <div className="flex items-center gap-2 text-sm">
      <span className={`w-3 h-3 rounded-full flex-shrink-0 ${active ? activeColor : 'bg-gray-300'}`} />
      <span className={active ? 'text-gray-800 font-medium' : 'text-gray-400'}>{label}</span>
    </div>
  );
}

export function StatusPanel({ status, loading, onRefresh }: Props) {
  if (loading) {
    return (
      <div className="rounded-lg border border-gray-200 bg-white p-4">
        <div className="flex items-center gap-2 text-sm text-gray-500">
          <div className="w-4 h-4 border-2 border-blue-500 border-t-transparent rounded-full animate-spin" />
          Lendo status...
        </div>
      </div>
    );
  }

  if (!status) {
    return (
      <div className="rounded-lg border border-dashed border-gray-300 bg-gray-50 p-4 text-center text-sm text-gray-400">
        Nenhum status disponível — execute uma consulta.
      </div>
    );
  }

  if (!status.isValid) {
    return (
      <div className="rounded-lg border border-red-200 bg-red-50 p-4">
        <p className="text-sm font-medium text-red-700">Status inválido</p>
        <p className="mt-1 text-xs text-red-500">{status.errorMessage}</p>
      </div>
    );
  }

  return (
    <div className="rounded-lg border border-gray-200 bg-white p-4 space-y-4">
      {/* Header */}
      <div className="flex items-center justify-between">
        <p className="text-xs text-gray-400">
          Lido às {new Date(status.readAt).toLocaleTimeString('pt-BR')}
          {status.firmwareVersion && <span className="ml-2">FW {status.firmwareVersion}</span>}
        </p>
        {onRefresh && (
          <button
            onClick={onRefresh}
            className="text-xs text-blue-600 hover:text-blue-800 underline"
          >
            Atualizar
          </button>
        )}
      </div>

      {/* Grid de indicadores */}
      <div className="grid grid-cols-2 gap-x-6 gap-y-2">
        <div>
          <p className="text-xs font-semibold text-gray-500 uppercase tracking-wide mb-2">Relés</p>
          <Indicator label="Relé 1" active={status.relay1Active} activeColor="bg-blue-500" />
          <Indicator label="Relé 2" active={status.relay2Active} activeColor="bg-blue-500" />
        </div>

        <div>
          <p className="text-xs font-semibold text-gray-500 uppercase tracking-wide mb-2">LEDs</p>
          <Indicator label="LED 1" active={status.led1On} activeColor="bg-yellow-400" />
          <Indicator label="LED 2" active={status.led2On} activeColor="bg-yellow-400" />
          <Indicator label="LED 3" active={status.led3On} activeColor="bg-yellow-400" />
        </div>

        <div>
          <p className="text-xs font-semibold text-gray-500 uppercase tracking-wide mb-2">Entradas</p>
          <Indicator label="Botão 1" active={status.button1Pressed} activeColor="bg-orange-500" />
          <Indicator label="Botão 2" active={status.button2Pressed} activeColor="bg-orange-500" />
        </div>

        <div>
          <p className="text-xs font-semibold text-gray-500 uppercase tracking-wide mb-2">Sessões TCP</p>
          <Indicator label="TCP1" active={status.tcp1Connected} />
          <Indicator label="TCP2" active={status.tcp2Connected} />
        </div>
      </div>

      {/* Raw hex (colapsado, útil para debug) */}
      {status.rawHex && (
        <details className="mt-2">
          <summary className="text-xs text-gray-400 cursor-pointer hover:text-gray-600">
            Bytes brutos
          </summary>
          <code className="block mt-1 text-xs font-mono text-gray-600 bg-gray-50 rounded p-2 break-all">
            {status.rawHex}
          </code>
        </details>
      )}
    </div>
  );
}
