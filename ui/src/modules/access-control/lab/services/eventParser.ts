import type { TraceEvent, ComandaEvent } from '../types';

// =============================================================================
// eventParser — interpreta TraceEvent[] em ComandaEvent[] de negócio
//
// PIPELINE:
//   TraceEvent (RECV / TCP1 ou TCP2)
//     → decodificar payloadHex apenas com bytes imprimíveis (≥0x20 e <0x7F)
//     → trim
//     → validar: string numérica, 1–10 dígitos
//     → ComandaEvent { comanda, message, ... }
//
// Por que usar payloadHex e não payloadText?
//   O backend substitui bytes não-imprimíveis por '.' no payloadText, tornando
//   ambígua a separação entre '.' real (0x2E) e controle (ex: '\r' = 0x0D).
//   Decodificar direto do HEX e filtrar os bytes garante extração precisa.
//
// Exemplo:
//   payloadHex = "30 33 31 0D"   → bytes [0x30,0x33,0x31,0x0D]
//   filtrar ≥0x20 e <0x7F        → [0x30,0x33,0x31]
//   ascii                         → "031"
//   /^\d{1,10}$/.test("031")     → true  →  ComandaEvent
// =============================================================================

const COMANDA_MIN_LEN = 1;
const COMANDA_MAX_LEN = 10;
const COMANDA_RE      = /^\d+$/;

// ── Decodificação do HEX ──────────────────────────────────────────────────────

/**
 * Decodifica apenas bytes ASCII imprimíveis do campo payloadHex.
 * "30 33 31 0D" → "031"
 */
function hexToPrintableAscii(hex: string): string {
  if (!hex) return '';
  return hex
    .split(' ')
    .filter(Boolean)
    .map(h => parseInt(h, 16))
    .filter(b => b >= 0x20 && b < 0x7F)   // apenas ASCII imprimível
    .map(b => String.fromCharCode(b))
    .join('');
}

// ── Validação ─────────────────────────────────────────────────────────────────

/**
 * Retorna true se o evento é elegível para ser interpretado como leitura de comanda:
 *   - Direção: Receive
 *   - Protocolo: TCP1 ou TCP2
 *   - Operação: "Tcp1Poll" ou "Tcp2Poll" (capturas da sessão de servidor)
 *     ou qualquer operação Tcp1Recv / Tcp2Recv (captura do Lab Mode padrão)
 *   - Payload não-vazio
 */
function isEligible(event: TraceEvent): boolean {
  if (event.direction !== 'Receive') return false;
  if (event.protocol !== 'TCP1' && event.protocol !== 'TCP2') return false;
  if (!event.payloadHex || event.payloadSize === 0) return false;
  return true;
}

/**
 * Valida se a string extraída do payload representa um número de comanda válido.
 */
function isValidComanda(value: string): boolean {
  if (!value) return false;
  if (value.length < COMANDA_MIN_LEN || value.length > COMANDA_MAX_LEN) return false;
  return COMANDA_RE.test(value);
}

// ── Parser principal ──────────────────────────────────────────────────────────

/**
 * Tenta converter um TraceEvent em um ComandaEvent.
 * Retorna null se o evento não representa uma leitura válida de comanda.
 */
export function parseComandaEvent(event: TraceEvent): ComandaEvent | null {
  if (!isEligible(event)) return null;

  const raw = hexToPrintableAscii(event.payloadHex).trim();
  if (!isValidComanda(raw)) return null;

  return {
    id:           `cmd-${event.id}`,
    traceEventId: event.id,
    timestamp:    event.timestamp,
    comanda:      raw,
    message:      `Comanda ${raw} liberada com sucesso`,
    protocol:     event.protocol,
    endpoint:     event.endpoint,
    accessStatus: event.accessStatus ?? null,
  };
}

/**
 * Processa um array de TraceEvent e retorna apenas os que representam
 * leituras de comanda, sem duplicatas (filtra pelo Set de IDs já vistos).
 *
 * @param events       Lista de TraceEvent vindos do polling
 * @param seenIds      Set de traceEventId já processados (mutado in-place)
 * @returns            Novos ComandaEvent encontrados (pode ser vazio)
 */
export function extractNewComandaEvents(
  events: TraceEvent[],
  seenIds: Set<number>
): ComandaEvent[] {
  const result: ComandaEvent[] = [];

  for (const event of events) {
    if (seenIds.has(event.id)) continue;
    seenIds.add(event.id);

    const parsed = parseComandaEvent(event);
    if (parsed) result.push(parsed);
  }

  return result;
}
