import { useMemo } from 'react';
import { AlertTriangle, Clock, DollarSign, AlertCircle, Info } from 'lucide-react';
import type { Comanda } from '../../features/atendimento/services/comandaService';

// Tipos de alerta
export type TipoAlerta = 'tempo' | 'valor' | 'critico' | 'info';
export type NivelAlerta = 'baixo' | 'medio' | 'alto' | 'critico';

export interface AlertaComanda {
  tipo: TipoAlerta;
  nivel: NivelAlerta;
  mensagem: string;
  icone: typeof AlertTriangle;
  cor: string;
  bgCor: string;
  borderCor: string;
}

// Configuracoes de limiares
export const LIMIARES_ALERTA = {
  tempo: {
    baixo: 30,    // 30 minutos
    medio: 60,    // 1 hora
    alto: 120,    // 2 horas
    critico: 240, // 4 horas
  },
  valor: {
    baixo: 50,
    medio: 100,
    alto: 200,
    critico: 500,
  }
};

/**
 * Calcula o tempo em minutos desde o bloqueio
 */
export function calcularTempoBloqueioMinutos(comanda: Comanda): number {
  const agora = new Date();
  const dataBloqueio = comanda.ultimaDataEvento 
    ? new Date(comanda.ultimaDataEvento)
    : new Date(comanda.criadoEm);
  
  return Math.floor((agora.getTime() - dataBloqueio.getTime()) / (1000 * 60));
}

/**
 * Determina o nivel de alerta baseado no tempo
 */
export function getNivelAlertaTempo(minutos: number): NivelAlerta | null {
  if (minutos >= LIMIARES_ALERTA.tempo.critico) return 'critico';
  if (minutos >= LIMIARES_ALERTA.tempo.alto) return 'alto';
  if (minutos >= LIMIARES_ALERTA.tempo.medio) return 'medio';
  if (minutos >= LIMIARES_ALERTA.tempo.baixo) return 'baixo';
  return null;
}

/**
 * Determina o nivel de alerta baseado no valor
 */
export function getNivelAlertaValor(valor: number): NivelAlerta | null {
  if (valor >= LIMIARES_ALERTA.valor.critico) return 'critico';
  if (valor >= LIMIARES_ALERTA.valor.alto) return 'alto';
  if (valor >= LIMIARES_ALERTA.valor.medio) return 'medio';
  if (valor >= LIMIARES_ALERTA.valor.baixo) return 'baixo';
  return null;
}

/**
 * Configuracao visual por nivel de alerta
 */
export function getConfigVisualNivel(nivel: NivelAlerta) {
  switch (nivel) {
    case 'critico':
      return {
        cor: 'text-red-700',
        bgCor: 'bg-red-50',
        borderCor: 'border-red-200',
        badgeCor: 'bg-red-500 text-white',
        pulsar: true,
      };
    case 'alto':
      return {
        cor: 'text-orange-700',
        bgCor: 'bg-orange-50',
        borderCor: 'border-orange-200',
        badgeCor: 'bg-orange-500 text-white',
        pulsar: false,
      };
    case 'medio':
      return {
        cor: 'text-amber-700',
        bgCor: 'bg-amber-50',
        borderCor: 'border-amber-200',
        badgeCor: 'bg-amber-500 text-white',
        pulsar: false,
      };
    case 'baixo':
      return {
        cor: 'text-yellow-700',
        bgCor: 'bg-yellow-50',
        borderCor: 'border-yellow-200',
        badgeCor: 'bg-yellow-500 text-white',
        pulsar: false,
      };
    default:
      return {
        cor: 'text-gray-600',
        bgCor: 'bg-gray-50',
        borderCor: 'border-gray-200',
        badgeCor: 'bg-gray-500 text-white',
        pulsar: false,
      };
  }
}

/**
 * Gera alertas para uma comanda
 */
export function gerarAlertasComanda(comanda: Comanda): AlertaComanda[] {
  const alertas: AlertaComanda[] = [];

  // Alerta de tempo (apenas para comandas bloqueadas)
  if (comanda.statusAtual === 'BLOQUEADA') {
    const minutos = calcularTempoBloqueioMinutos(comanda);
    const nivelTempo = getNivelAlertaTempo(minutos);
    
    if (nivelTempo) {
      const config = getConfigVisualNivel(nivelTempo);
      const horas = Math.floor(minutos / 60);
      const mins = minutos % 60;
      
      alertas.push({
        tipo: 'tempo',
        nivel: nivelTempo,
        mensagem: horas > 0 ? `${horas}h ${mins}min bloqueada` : `${mins}min bloqueada`,
        icone: Clock,
        cor: config.cor,
        bgCor: config.bgCor,
        borderCor: config.borderCor,
      });
    }
  }

  // Alerta de valor alto
  if (comanda.valorConsumo && comanda.valorConsumo > 0) {
    const nivelValor = getNivelAlertaValor(comanda.valorConsumo);
    
    if (nivelValor) {
      const config = getConfigVisualNivel(nivelValor);
      
      alertas.push({
        tipo: 'valor',
        nivel: nivelValor,
        mensagem: `R$ ${comanda.valorConsumo.toFixed(2)} pendente`,
        icone: DollarSign,
        cor: config.cor,
        bgCor: config.bgCor,
        borderCor: config.borderCor,
      });
    }
  }

  return alertas;
}

/**
 * Obtem o alerta mais critico de uma lista
 */
export function getAlertaMaisCritico(alertas: AlertaComanda[]): AlertaComanda | null {
  if (alertas.length === 0) return null;
  
  const ordemNivel: Record<NivelAlerta, number> = {
    critico: 4,
    alto: 3,
    medio: 2,
    baixo: 1,
  };

  return alertas.reduce((mais, atual) => 
    ordemNivel[atual.nivel] > ordemNivel[mais.nivel] ? atual : mais
  );
}

/**
 * Hook para calcular alertas de uma lista de comandas
 */
export function useAlertasComandas(comandas: Comanda[]) {
  return useMemo(() => {
    const alertasPorComanda = new Map<number, AlertaComanda[]>();
    let totalCriticos = 0;
    let totalAltos = 0;
    let totalMedios = 0;
    let valorTotalPendente = 0;

    comandas.forEach(comanda => {
      const alertas = gerarAlertasComanda(comanda);
      alertasPorComanda.set(comanda.id, alertas);

      alertas.forEach(alerta => {
        if (alerta.nivel === 'critico') totalCriticos++;
        else if (alerta.nivel === 'alto') totalAltos++;
        else if (alerta.nivel === 'medio') totalMedios++;
      });

      if (comanda.statusAtual === 'BLOQUEADA' && comanda.valorConsumo) {
        valorTotalPendente += comanda.valorConsumo;
      }
    });

    return {
      alertasPorComanda,
      totalCriticos,
      totalAltos,
      totalMedios,
      valorTotalPendente,
      temAlertasCriticos: totalCriticos > 0,
      temAlertasAltos: totalAltos > 0,
    };
  }, [comandas]);
}

// ============================================
// COMPONENTES VISUAIS
// ============================================

interface BadgeAlertaProps {
  nivel: NivelAlerta;
  quantidade?: number;
  compacto?: boolean;
}

/**
 * Badge de alerta compacto
 */
export function BadgeAlerta({ nivel, quantidade = 1, compacto = false }: BadgeAlertaProps) {
  const config = getConfigVisualNivel(nivel);
  
  return (
    <span 
      className={`
        inline-flex items-center justify-center font-bold rounded-full
        ${config.badgeCor}
        ${compacto ? 'w-5 h-5 text-xs' : 'px-2 py-0.5 text-xs min-w-[20px]'}
        ${config.pulsar ? 'animate-pulse' : ''}
      `}
    >
      {quantidade}
    </span>
  );
}

interface IndicadorAlertaTempoProps {
  comanda: Comanda;
  mostrarTexto?: boolean;
}

/**
 * Indicador visual de alerta de tempo
 */
export function IndicadorAlertaTempo({ comanda, mostrarTexto = true }: IndicadorAlertaTempoProps) {
  if (comanda.statusAtual !== 'BLOQUEADA') return null;

  const minutos = calcularTempoBloqueioMinutos(comanda);
  const nivel = getNivelAlertaTempo(minutos);
  
  if (!nivel) return null;

  const config = getConfigVisualNivel(nivel);
  const horas = Math.floor(minutos / 60);
  const mins = minutos % 60;
  const texto = horas > 0 ? `${horas}h ${mins}m` : `${mins}m`;

  return (
    <div 
      className={`
        inline-flex items-center gap-1 px-2 py-1 rounded-lg text-xs font-medium
        ${config.bgCor} ${config.cor} ${config.borderCor} border
        ${config.pulsar ? 'animate-pulse' : ''}
      `}
      title={`Bloqueada ha ${texto}`}
    >
      <Clock className="w-3 h-3" />
      {mostrarTexto && <span>{texto}</span>}
    </div>
  );
}

interface IndicadorAlertaValorProps {
  valor: number;
  mostrarTexto?: boolean;
}

/**
 * Indicador visual de alerta de valor
 */
export function IndicadorAlertaValor({ valor, mostrarTexto = true }: IndicadorAlertaValorProps) {
  if (!valor || valor <= 0) return null;

  const nivel = getNivelAlertaValor(valor);
  
  if (!nivel) return null;

  const config = getConfigVisualNivel(nivel);

  return (
    <div 
      className={`
        inline-flex items-center gap-1 px-2 py-1 rounded-lg text-xs font-medium
        ${config.bgCor} ${config.cor} ${config.borderCor} border
        ${config.pulsar ? 'animate-pulse' : ''}
      `}
      title={`Valor alto: R$ ${valor.toFixed(2)}`}
    >
      <DollarSign className="w-3 h-3" />
      {mostrarTexto && <span>R$ {valor.toFixed(0)}</span>}
    </div>
  );
}

interface PainelResumoAlertasProps {
  totalCriticos: number;
  totalAltos: number;
  valorPendente: number;
  compacto?: boolean;
}

/**
 * Painel de resumo de alertas (para header)
 */
export function PainelResumoAlertas({ 
  totalCriticos, 
  totalAltos, 
  valorPendente,
  compacto = false 
}: PainelResumoAlertasProps) {
  const temAlertas = totalCriticos > 0 || totalAltos > 0;
  
  if (!temAlertas && valorPendente < LIMIARES_ALERTA.valor.medio) return null;

  return (
    <div className={`
      flex items-center gap-3 
      ${compacto ? 'px-2 py-1' : 'px-4 py-2'}
      bg-white rounded-xl border border-gray-200 shadow-sm
    `}>
      {/* Alertas criticos */}
      {totalCriticos > 0 && (
        <div className="flex items-center gap-1.5" title={`${totalCriticos} comandas em estado critico`}>
          <AlertTriangle className="w-4 h-4 text-red-500" />
          <BadgeAlerta nivel="critico" quantidade={totalCriticos} compacto />
        </div>
      )}

      {/* Alertas altos */}
      {totalAltos > 0 && (
        <div className="flex items-center gap-1.5" title={`${totalAltos} comandas precisam de atencao`}>
          <AlertCircle className="w-4 h-4 text-orange-500" />
          <BadgeAlerta nivel="alto" quantidade={totalAltos} compacto />
        </div>
      )}

      {/* Separador */}
      {temAlertas && valorPendente >= LIMIARES_ALERTA.valor.medio && (
        <div className="w-px h-5 bg-gray-200" />
      )}

      {/* Valor pendente */}
      {valorPendente >= LIMIARES_ALERTA.valor.medio && (
        <div 
          className="flex items-center gap-1.5 text-sm"
          title={`Valor total pendente: R$ ${valorPendente.toFixed(2)}`}
        >
          <DollarSign className={`w-4 h-4 ${
            valorPendente >= LIMIARES_ALERTA.valor.critico ? 'text-red-500' :
            valorPendente >= LIMIARES_ALERTA.valor.alto ? 'text-orange-500' :
            'text-amber-500'
          }`} />
          <span className={`font-bold ${
            valorPendente >= LIMIARES_ALERTA.valor.critico ? 'text-red-600' :
            valorPendente >= LIMIARES_ALERTA.valor.alto ? 'text-orange-600' :
            'text-amber-600'
          }`}>
            R$ {valorPendente.toFixed(0)}
          </span>
        </div>
      )}
    </div>
  );
}

interface AlertaInlineProps {
  tipo: TipoAlerta;
  nivel: NivelAlerta;
  mensagem: string;
}

/**
 * Alerta inline discreto (para dentro de cards)
 */
export function AlertaInline({ tipo, nivel, mensagem }: AlertaInlineProps) {
  const config = getConfigVisualNivel(nivel);
  
  const Icone = tipo === 'tempo' ? Clock : 
                tipo === 'valor' ? DollarSign : 
                tipo === 'critico' ? AlertTriangle : Info;

  return (
    <div 
      className={`
        flex items-center gap-2 px-2 py-1 rounded text-xs font-medium
        ${config.bgCor} ${config.cor}
        ${config.pulsar ? 'animate-pulse' : ''}
      `}
    >
      <Icone className="w-3 h-3 flex-shrink-0" />
      <span className="truncate">{mensagem}</span>
    </div>
  );
}
