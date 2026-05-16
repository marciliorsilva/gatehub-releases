import { DollarSign, Clock, User, Hash, CheckCircle, XCircle, Edit2, RotateCcw } from 'lucide-react';
import { Comanda } from '../../features/atendimento/services/comandaService';
import { useState, useMemo } from 'react';
import { Barcode } from './Barcode';
import { BadgeOrigemComanda } from './BadgeOrigemComanda';
import { 
  gerarAlertasComanda, 
  getAlertaMaisCritico, 
  IndicadorAlertaTempo,
  getConfigVisualNivel
} from './SistemaAlertas';

interface ComandaCardProps {
  comanda: Comanda;
  onAction?: (comanda: Comanda, valorConsumo?: number) => void;
  actionLabel?: string;
  actionVariant?: 'success' | 'error';
  showAction?: boolean;
  animationDelay?: number;
}

/**
 * Componente reutilizável de Card de Comanda
 * Design inspirado em comanda física com efeito de rotação 3D (flip)
 */
export function ComandaCard({
  comanda,
  onAction,
  actionLabel,
  actionVariant = 'success',
  showAction = true,
  animationDelay = 0,
}: ComandaCardProps) {
  const isLiberada = comanda.statusAtual === 'LIBERADA';
  const [isFlipped, setIsFlipped] = useState(false);
  const [isEditingValor, setIsEditingValor] = useState(false);
  const [valorConsumo, setValorConsumo] = useState<string>(
    comanda.valorConsumo?.toFixed(2) || ''
  );

  // Calcular alertas para esta comanda
  const alertas = useMemo(() => gerarAlertasComanda(comanda), [comanda]);
  const alertaPrincipal = useMemo(() => getAlertaMaisCritico(alertas), [alertas]);
  const configAlerta = alertaPrincipal ? getConfigVisualNivel(alertaPrincipal.nivel) : null;

  // Calcular tempo desde a criacao ou ultima alteracao
  const getTempoDecorrido = () => {
    const agora = new Date();
    const dataReferencia = comanda.ultimaDataEvento 
      ? new Date(comanda.ultimaDataEvento)
      : new Date(comanda.criadoEm);
    const diff = agora.getTime() - dataReferencia.getTime();
    const horas = Math.floor(diff / (1000 * 60 * 60));
    const minutos = Math.floor((diff % (1000 * 60 * 60)) / (1000 * 60));

    if (horas > 0) {
      return `há ${horas}h ${minutos}min`;
    }
    return `há ${minutos} min`;
  };

  const handleCardClick = (e: React.MouseEvent) => {
    // Não rotacionar se clicar em botão ou input
    if ((e.target as HTMLElement).closest('button, input')) {
      return;
    }
    setIsFlipped(!isFlipped);
  };

  const handleAction = () => {
    if (!onAction) return;
    
    // Converter valor editado se houver
    const valorFinal = valorConsumo ? parseFloat(valorConsumo) : comanda.valorConsumo;
    onAction(comanda, valorFinal || undefined);
    
    // Rotacionar de volta após ação
    setIsFlipped(false);
  };

  const handleValorChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const value = e.target.value;
    // Permitir apenas números e ponto decimal
    if (value === '' || /^\d*\.?\d{0,2}$/.test(value)) {
      setValorConsumo(value);
    }
  };

  return (
    <div
      className="relative h-[480px] w-full animate-fade-in"
      style={{ 
        animationDelay: `${animationDelay}ms`,
        perspective: '1000px'
      }}
    >
      {/* Container com efeito 3D */}
      <div
        onClick={handleCardClick}
        className={`relative w-full h-full transition-transform duration-700 cursor-pointer ${
          isFlipped ? '[transform:rotateY(180deg)]' : ''
        }`}
        style={{
          transformStyle: 'preserve-3d',
        }}
      >
        {/* FRENTE DO CARD */}
        <div
          className={`absolute inset-0 bg-white rounded-2xl border-2 shadow-lg hover:shadow-xl transition-shadow duration-300 overflow-hidden ${
            alertaPrincipal && alertaPrincipal.nivel === 'critico'
              ? 'border-red-300 hover:border-red-400'
              : alertaPrincipal && alertaPrincipal.nivel === 'alto'
              ? 'border-orange-300 hover:border-orange-400'
              : isLiberada
              ? 'border-success-200 hover:border-success-300'
              : 'border-warning-200 hover:border-warning-300'
          } ${configAlerta?.pulsar ? 'animate-pulse' : ''}`}
          style={{
            backfaceVisibility: 'hidden',
          }}
        >
          {/* Indicador de alerta no canto */}
          {alertaPrincipal && (alertaPrincipal.nivel === 'critico' || alertaPrincipal.nivel === 'alto') && (
            <div className="absolute top-2 right-2 z-10">
              <IndicadorAlertaTempo comanda={comanda} mostrarTexto={false} />
            </div>
          )}

          {/* Header do Card */}
          <div
            className={`px-6 py-4 border-b-2 border-dashed rounded-t-2xl ${
              alertaPrincipal && alertaPrincipal.nivel === 'critico'
                ? 'bg-gradient-to-r from-red-50 to-red-100 border-red-200'
                : alertaPrincipal && alertaPrincipal.nivel === 'alto'
                ? 'bg-gradient-to-r from-orange-50 to-orange-100 border-orange-200'
                : isLiberada
                ? 'bg-gradient-to-r from-success-50 to-success-100 border-success-200'
                : 'bg-gradient-to-r from-warning-50 to-warning-100 border-warning-200'
            }`}
          >
            <div className="flex items-center justify-between mb-2">
              <div className="flex items-center gap-2">
                <div
                  className={`w-8 h-8 rounded-lg flex items-center justify-center ${
                    alertaPrincipal && alertaPrincipal.nivel === 'critico'
                      ? 'bg-red-200'
                      : alertaPrincipal && alertaPrincipal.nivel === 'alto'
                      ? 'bg-orange-200'
                      : isLiberada ? 'bg-success-200' : 'bg-warning-200'
                  }`}
                >
                  <Hash className={`w-5 h-5 ${isLiberada ? 'text-success-700' : 'text-warning-700'}`} />
                </div>
                <span className="text-2xl font-bold text-gray-800 font-mono tracking-tight">
                  {String(comanda.numero).padStart(3, '0')}
                </span>
                
                {/* Badge de Origem - Sutil ao lado do numero */}
                {comanda.origem && comanda.origem.tipo && (
                  <BadgeOrigemComanda origem={comanda.origem} size="sm" />
                )}
              </div>

              <div
                className={`px-3 py-1.5 rounded-full text-xs font-bold uppercase tracking-wider shadow-sm ${
                  isLiberada
                    ? 'bg-success-500 text-white'
                    : 'bg-warning-500 text-white'
                }`}
              >
                {comanda.statusAtual}
              </div>
            </div>

            <div
              className={`flex items-center gap-2 px-3 py-2 rounded-lg ${
                isLiberada ? 'bg-success-100' : 'bg-warning-100'
              }`}
            >
              <DollarSign className={`w-5 h-5 ${isLiberada ? 'text-success-600' : 'text-warning-600'}`} />
              <span className="text-sm font-medium text-gray-700">Consumo:</span>
              <span className="text-xl font-bold text-gray-800 font-mono">
                {comanda.valorConsumo != null
                  ? `R$ ${comanda.valorConsumo.toFixed(2)}` 
                  : 'Não informado'}
              </span>
            </div>
          </div>

          {/* Corpo do Card */}
          <div className="px-6 py-5 space-y-4">
            <div className="flex items-start gap-3 p-3 bg-gray-50 rounded-lg border border-gray-100">
              <div className="w-10 h-10 bg-primary-50 rounded-lg flex items-center justify-center flex-shrink-0">
                <Clock className="w-5 h-5 text-primary-600" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="text-xs text-gray-500 font-medium uppercase tracking-wide mb-1">
                  {isLiberada ? 'Liberada' : 'Bloqueada'}
                </p>
                <p className="text-sm font-semibold text-gray-800">
                  {comanda.ultimaDataEvento 
                    ? new Date(comanda.ultimaDataEvento).toLocaleTimeString('pt-BR', {
                        hour: '2-digit',
                        minute: '2-digit',
                      })
                    : new Date(comanda.criadoEm).toLocaleTimeString('pt-BR', {
                        hour: '2-digit',
                        minute: '2-digit',
                      })
                  }
                </p>
                <p className="text-xs text-gray-500 mt-0.5">
                  {getTempoDecorrido()}
                </p>
              </div>
            </div>

            <div className="flex items-start gap-3 p-3 bg-gray-50 rounded-lg border border-gray-100">
              <div className="w-10 h-10 bg-primary-50 rounded-lg flex items-center justify-center flex-shrink-0">
                <User className="w-5 h-5 text-primary-600" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="text-xs text-gray-500 font-medium uppercase tracking-wide mb-1">
                  {comanda.ultimaAcao === 'BLOQUEADA' ? 'Bloqueada por' : comanda.ultimaAcao === 'LIBERADA' ? 'Liberada por' : 'Atendente'}
                </p>
                <p className="text-sm font-semibold text-gray-800 truncate">
                  {comanda.ultimoUsuario || comanda.modificadoPor || 'Sistema'}
                </p>
              </div>
            </div>
          </div>

          {/* Rodapé com Código de Barras */}
          <div className="absolute bottom-0 left-0 right-0">
            {/* Linha tracejada de separação */}
            <div className="border-t-2 border-dashed border-gray-200 mb-2"></div>
            
            {/* Código de barras - Maior e ocupando mais espaço */}
            <div className="px-4 pb-4">
              <Barcode 
                value={comanda.numero} 
                height={70}
                className="w-full"
              />
            </div>
            
            {/* Dica de clicar */}
            <div className="pb-3 text-center">
              <p className="text-xs text-gray-400 flex items-center justify-center gap-2">
                <RotateCcw className="w-3 h-3" />
                Clique para ver mais opções
              </p>
            </div>
          </div>

          {/* Decoração inferior */}
          <div className="absolute bottom-0 left-0 right-0 h-4 bg-gradient-to-b from-gray-100 to-transparent opacity-30 pointer-events-none"></div>
        </div>

        {/* VERSO DO CARD */}
        <div
          className={`absolute inset-0 bg-white rounded-2xl border-2 shadow-xl overflow-hidden ${
            isLiberada
              ? 'border-success-300'
              : 'border-warning-300'
          }`}
          style={{
            backfaceVisibility: 'hidden',
            transform: 'rotateY(180deg)',
          }}
        >
          {/* Header do Verso */}
          <div
            className={`px-6 py-4 border-b-2 border-dashed rounded-t-2xl ${
              isLiberada
                ? 'bg-gradient-to-r from-success-100 to-success-200 border-success-300'
                : 'bg-gradient-to-r from-warning-100 to-warning-200 border-warning-300'
            }`}
          >
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-2">
                <div
                  className={`w-8 h-8 rounded-lg flex items-center justify-center ${
                    isLiberada ? 'bg-success-300' : 'bg-warning-300'
                  }`}
                >
                  <Hash className={`w-5 h-5 ${isLiberada ? 'text-success-800' : 'text-warning-800'}`} />
                </div>
                <span className="text-2xl font-bold text-gray-800 font-mono tracking-tight">
                  {String(comanda.numero).padStart(3, '0')}
                </span>
                {/* Badge de Origem no verso tambem */}
                {comanda.origem && comanda.origem.tipo && (
                  <BadgeOrigemComanda origem={comanda.origem} size="sm" />
                )}
              </div>
              <button
                onClick={(e) => {
                  e.stopPropagation();
                  setIsFlipped(false);
                }}
                className="p-2 text-gray-500 hover:text-gray-700 hover:bg-gray-100 rounded-lg transition-colors"
                title="Voltar"
              >
                <RotateCcw className="w-5 h-5" />
              </button>
            </div>
          </div>

          {/* Conteudo do Verso - Area de Edicao */}
          <div className="p-6 space-y-4 pb-32">
            {/* Campo de Valor */}
            <div>
              <label className="block text-xs font-medium text-gray-600 uppercase tracking-wide mb-2">
                Valor do Consumo
              </label>
              <div className="flex items-center gap-2">
                <div className="relative flex-1">
                  <span className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-500 font-bold">
                    R$
                  </span>
                  <input
                    type="text"
                    value={valorConsumo}
                    onChange={handleValorChange}
                    onFocus={() => setIsEditingValor(true)}
                    onBlur={() => setIsEditingValor(false)}
                    placeholder="0.00"
                    className={`w-full pl-10 pr-4 py-3 border-2 rounded-lg text-lg font-bold font-mono transition-all duration-200 ${
                      isEditingValor
                        ? 'border-primary-500 bg-white ring-2 ring-primary-200'
                        : 'border-gray-300 bg-gray-50'
                    } focus:outline-none focus:border-primary-500 focus:bg-white focus:ring-2 focus:ring-primary-200`}
                    onClick={(e) => e.stopPropagation()}
                  />
                </div>
                <button
                  onClick={(e) => {
                    e.stopPropagation();
                    const input = e.currentTarget.previousElementSibling?.querySelector('input') as HTMLInputElement;
                    input?.focus();
                  }}
                  className="p-3 bg-gray-100 hover:bg-gray-200 rounded-lg transition-colors duration-200"
                  title="Editar valor"
                >
                  <Edit2 className="w-5 h-5 text-gray-600" />
                </button>
              </div>
              <p className="text-xs text-gray-500 mt-2">
                {valorConsumo ? (
                  <>Valor informado: <span className="font-semibold">R$ {parseFloat(valorConsumo || '0').toFixed(2)}</span></>
                ) : (
                  'Nenhum valor informado'
                )}
              </p>
            </div>

            {/* Informações Resumidas */}
            <div className="space-y-2 p-4 bg-gray-50 rounded-lg border border-gray-200">
              <div className="flex items-center justify-between text-sm">
                <span className="text-gray-600">Status:</span>
                <span className={`font-semibold ${isLiberada ? 'text-success-700' : 'text-warning-700'}`}>
                  {comanda.statusAtual}
                </span>
              </div>
              <div className="flex items-center justify-between text-sm">
                <span className="text-gray-600">Horário:</span>
                <span className="font-semibold text-gray-800">
                  {comanda.ultimaDataEvento
                    ? new Date(comanda.ultimaDataEvento).toLocaleTimeString('pt-BR', {
                        hour: '2-digit',
                        minute: '2-digit',
                      })
                    : new Date(comanda.criadoEm).toLocaleTimeString('pt-BR', {
                        hour: '2-digit',
                        minute: '2-digit',
                      })
                  }
                </span>
              </div>
              {comanda.ultimoUsuario && (
                <div className="flex items-center justify-between text-sm">
                  <span className="text-gray-600">
                    {comanda.ultimaAcao === 'BLOQUEADA' ? 'Bloqueada por:' : 'Liberada por:'}
                  </span>
                  <span className="font-semibold text-gray-800 truncate ml-2">
                    {comanda.ultimoUsuario}
                  </span>
                </div>
              )}
              {!comanda.ultimoUsuario && (
                <div className="flex items-center justify-between text-sm">
                  <span className="text-gray-600">Atendente:</span>
                  <span className="font-semibold text-gray-800 truncate ml-2">
                    {comanda.modificadoPor || 'Sistema'}
                  </span>
                </div>
              )}
            </div>
          </div>

          {/* Footer fixo com botões */}
          {showAction && onAction && actionLabel && (
            <div className="absolute bottom-0 left-0 right-0 p-6 bg-white border-t-2 border-dashed border-gray-200 rounded-b-2xl space-y-3">
              <button
                onClick={(e) => {
                  e.stopPropagation();
                  handleAction();
                }}
                className={`w-full flex items-center justify-center gap-2 px-6 py-4 rounded-xl font-semibold text-white shadow-md hover:shadow-lg transition-all duration-200 hover:scale-105 active:scale-95 ${
                  actionVariant === 'success'
                    ? 'bg-gradient-to-r from-success-500 to-success-600 hover:from-success-600 hover:to-success-700'
                    : 'bg-gradient-to-r from-error-500 to-error-600 hover:from-error-600 hover:to-error-700'
                }`}
              >
                {actionVariant === 'success' ? (
                  <CheckCircle className="w-5 h-5" />
                ) : (
                  <XCircle className="w-5 h-5" />
                )}
                <span>{actionLabel}</span>
              </button>

              <button
                onClick={(e) => {
                  e.stopPropagation();
                  setIsFlipped(false);
                }}
                className="w-full px-4 py-2 text-sm text-gray-600 hover:text-gray-800 hover:bg-gray-100 rounded-lg transition-all duration-200"
              >
                Cancelar
              </button>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
