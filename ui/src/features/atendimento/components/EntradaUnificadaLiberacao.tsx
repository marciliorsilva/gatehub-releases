import { useState, useRef, useEffect, useCallback } from 'react';
import { Search, CreditCard, UtensilsCrossed, QrCode, Loader2, CheckCircle, AlertCircle, X } from 'lucide-react';
import { comandaService } from '../services/comandaService';
import { logger } from '../../../shared/services/loggerService';

// Tipos de origem detectados
type TipoDetectado = 'cartao' | 'mesa' | 'qrcode' | 'indefinido';

interface ResultadoConsulta {
  encontrado: boolean;
  tipo: TipoDetectado;
  comandaId?: number;
  numeroComanda?: number;
  valorConsumo?: number;
  mensagem: string;
  identificador: string;
}

interface EntradaUnificadaLiberacaoProps {
  usuarioId: number;
  onComandaEncontrada: (resultado: ResultadoConsulta) => void;
  onLiberacaoCompleta: (mensagem: string) => void;
  onError: (erro: string) => void;
  onClose: () => void;
}

type EstadoConsulta = 'aguardando' | 'detectando' | 'consultando' | 'encontrado' | 'liberando' | 'sucesso' | 'erro';

/**
 * Componente de entrada unificada para liberacao de comandas
 * Detecta automaticamente o tipo de identificacao:
 * - Numeros 1-999: Cartao fisico
 * - Prefixo M ou MESA + numero: Mesa
 * - Codigo alfanumerico 8+ chars: QR Code
 */
export function EntradaUnificadaLiberacao({
  usuarioId,
  onComandaEncontrada,
  onLiberacaoCompleta,
  onError,
  onClose
}: EntradaUnificadaLiberacaoProps) {
  const [estado, setEstado] = useState<EstadoConsulta>('aguardando');
  const [input, setInput] = useState('');
  const [tipoDetectado, setTipoDetectado] = useState<TipoDetectado>('indefinido');
  const [resultado, setResultado] = useState<ResultadoConsulta | null>(null);
  const [mensagemErro, setMensagemErro] = useState('');
  const [valorConsumo, setValorConsumo] = useState('');
  
  const inputRef = useRef<HTMLInputElement>(null);
  const timeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  // Auto-foco ao montar
  useEffect(() => {
    const timer = setTimeout(() => {
      inputRef.current?.focus();
    }, 50);
    return () => {
      clearTimeout(timer);
      if (timeoutRef.current) clearTimeout(timeoutRef.current);
    };
  }, []);

  // Detectar tipo de entrada em tempo real
  const detectarTipo = useCallback((valor: string): TipoDetectado => {
    const valorLimpo = valor.trim().toUpperCase();
    
    if (!valorLimpo) return 'indefinido';

    // Padrao Mesa: "M5", "MESA 5", "MESA5", "M 5"
    if (/^M\s*\d+$/i.test(valorLimpo) || /^MESA\s*\d+$/i.test(valorLimpo)) {
      return 'mesa';
    }

    // Padrao QR Code: alfanumerico com 8+ caracteres
    if (/^[A-Z0-9]{8,}$/i.test(valorLimpo)) {
      return 'qrcode';
    }

    // Padrao Cartao: numeros puros (1-999) ou codigo de barras (13 digitos)
    if (/^\d{1,3}$/.test(valorLimpo) || /^\d{13}$/.test(valorLimpo)) {
      return 'cartao';
    }

    // Numeros maiores podem ser codigo de barras de cartao
    if (/^\d{4,}$/.test(valorLimpo)) {
      return 'cartao';
    }

    return 'indefinido';
  }, []);

  // Extrair numero da entrada
  const extrairNumero = useCallback((valor: string, tipo: TipoDetectado): number | string => {
    const valorLimpo = valor.trim();

    switch (tipo) {
      case 'mesa':
        const matchMesa = valorLimpo.match(/\d+/);
        return matchMesa ? parseInt(matchMesa[0]) : 0;
      
      case 'cartao':
        const numCartao = parseInt(valorLimpo);
        if (valorLimpo.length === 13) {
          return parseInt(valorLimpo.slice(-3));
        }
        return numCartao;
      
      case 'qrcode':
        return valorLimpo.toUpperCase();
      
      default:
        return valorLimpo;
    }
  }, []);

  // Consultar comanda
  const consultarComanda = useCallback(async (valor: string, tipo: TipoDetectado) => {
    setEstado('consultando');
    
    try {
      const identificador = extrairNumero(valor, tipo);
      let response = null;

      switch (tipo) {
        case 'cartao':
          response = await comandaService.consultarPorCartao(identificador as number);
          break;
        case 'mesa':
          response = await comandaService.consultarPorMesa(identificador as number);
          break;
        case 'qrcode':
          response = await comandaService.consultarPorQrCode(identificador as string);
          break;
      }

      // Extrair dados da comanda da resposta
      const comanda = response?.comanda;
      
      if (response && comanda) {
        const res: ResultadoConsulta = {
          encontrado: true,
          tipo,
          comandaId: comanda.id,
          numeroComanda: comanda.numero,
          valorConsumo: comanda.valorConsumo,
          mensagem: `Comanda #${String(comanda.numero).padStart(3, '0')} encontrada`,
          identificador: String(identificador)
        };
        setResultado(res);
        setValorConsumo(comanda.valorConsumo?.toFixed(2) || '');
        setEstado('encontrado');
        onComandaEncontrada(res);
      } else {
        setMensagemErro(`Nenhuma comanda ativa encontrada`);
        setEstado('erro');
      }

    } catch (error: any) {
      logger.error('Erro ao consultar comanda', 'EntradaUnificadaLiberacao', error instanceof Error ? error : undefined);
      setMensagemErro(error.message || 'Erro ao consultar comanda');
      setEstado('erro');
    }
  }, [extrairNumero, onComandaEncontrada]);

  // Handler de input
  const handleInputChange = useCallback((e: React.ChangeEvent<HTMLInputElement>) => {
    const valor = e.target.value;
    setInput(valor);
    
    const tipo = detectarTipo(valor);
    setTipoDetectado(tipo);
    setEstado('detectando');

    if (timeoutRef.current) {
      clearTimeout(timeoutRef.current);
    }

    if (tipo !== 'indefinido' && valor.length >= 1) {
      timeoutRef.current = setTimeout(() => {
        consultarComanda(valor, tipo);
      }, 600);
    }
  }, [detectarTipo, consultarComanda]);

  // Handler de Enter
  const handleKeyDown = useCallback((e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && input.trim()) {
      if (timeoutRef.current) {
        clearTimeout(timeoutRef.current);
      }
      
      const tipo = detectarTipo(input);
      if (tipo !== 'indefinido') {
        consultarComanda(input, tipo);
      } else {
        setMensagemErro('Formato nao reconhecido. Use numero do cartao, "M5" para mesa, ou codigo QR.');
        setEstado('erro');
      }
    } else if (e.key === 'Escape') {
      onClose();
    }
  }, [input, detectarTipo, consultarComanda, onClose]);

  // Liberar comanda encontrada
  const handleLiberar = useCallback(async () => {
    if (!resultado || resultado.tipo === 'indefinido') return;

    setEstado('liberando');

    try {
      const valorFinal = valorConsumo ? parseFloat(valorConsumo) : resultado.valorConsumo || 0;

      // Garantir que o tipo seja valido para o fechamento
      const tipoOrigem = resultado.tipo as 'cartao' | 'mesa' | 'qrcode';

      await comandaService.fecharComanda({
        usuarioId,
        valorConsumo: valorFinal,
        tipoOrigem,
        numeroCartao: resultado.tipo === 'cartao' ? parseInt(resultado.identificador) : undefined,
        numeroMesa: resultado.tipo === 'mesa' ? parseInt(resultado.identificador) : undefined,
        codigoUnico: resultado.tipo === 'qrcode' ? resultado.identificador : undefined,
      });

      setEstado('sucesso');
      
      setTimeout(() => {
        onLiberacaoCompleta(`Comanda #${String(resultado.numeroComanda).padStart(3, '0')} liberada com sucesso!`);
      }, 600);

    } catch (error: any) {
      logger.error('Erro ao liberar comanda', 'EntradaUnificadaLiberacao', error instanceof Error ? error : undefined);
      setMensagemErro(error.message || 'Erro ao liberar comanda');
      setEstado('erro');
      onError(error.message);
    }
  }, [resultado, valorConsumo, usuarioId, onLiberacaoCompleta, onError]);

  // Reset para nova consulta
  const handleNovaConsulta = useCallback(() => {
    setInput('');
    setTipoDetectado('indefinido');
    setResultado(null);
    setMensagemErro('');
    setValorConsumo('');
    setEstado('aguardando');
    inputRef.current?.focus();
  }, []);

  // Icone do tipo detectado
  const getIconeTipo = (tipo: TipoDetectado) => {
    switch (tipo) {
      case 'cartao': return <CreditCard className="w-5 h-5" />;
      case 'mesa': return <UtensilsCrossed className="w-5 h-5" />;
      case 'qrcode': return <QrCode className="w-5 h-5" />;
      default: return <Search className="w-5 h-5" />;
    }
  };

  // Cor do tipo detectado
  const getCorTipo = (tipo: TipoDetectado) => {
    switch (tipo) {
      case 'cartao': return 'text-blue-500 bg-blue-50';
      case 'mesa': return 'text-amber-500 bg-amber-50';
      case 'qrcode': return 'text-violet-500 bg-violet-50';
      default: return 'text-gray-400 bg-gray-50';
    }
  };

  // Label do tipo
  const getLabelTipo = (tipo: TipoDetectado) => {
    switch (tipo) {
      case 'cartao': return 'Cartao Fisico';
      case 'mesa': return 'Mesa';
      case 'qrcode': return 'QR Code';
      default: return 'Aguardando...';
    }
  };

  return (
    <div className="animate-fade-in">
      <div className={`
        relative p-6 rounded-2xl border-2 transition-all duration-200 bg-white
        ${estado === 'erro' ? 'border-red-300' : 
          estado === 'sucesso' ? 'border-green-300' :
          estado === 'encontrado' ? 'border-primary-300' :
          'border-gray-200'}
      `}>
        {/* Botao fechar */}
        <button
          onClick={onClose}
          className="absolute top-3 right-3 p-1.5 rounded-lg text-gray-400 hover:text-gray-600 hover:bg-gray-100 transition-colors"
          title="Fechar (ESC)"
        >
          <X className="w-5 h-5" />
        </button>

        {/* Header */}
        <div className="flex items-center gap-3 mb-4">
          <div className="w-10 h-10 bg-success-100 rounded-xl flex items-center justify-center">
            <Search className="w-5 h-5 text-success-600" />
          </div>
          <div>
            <h3 className="text-lg font-semibold text-gray-800">Liberar Comanda</h3>
            <p className="text-xs text-gray-500">Cartao, Mesa ou QR Code</p>
          </div>
        </div>

        {/* Estados: Aguardando, Detectando, Consultando */}
        {(estado === 'aguardando' || estado === 'detectando' || estado === 'consultando') && (
          <>
            {/* Campo de entrada unificado */}
            <div className="relative mb-4">
              <div className={`
                absolute left-3 top-1/2 -translate-y-1/2 p-2 rounded-lg transition-colors
                ${getCorTipo(tipoDetectado)}
              `}>
                {getIconeTipo(tipoDetectado)}
              </div>
              <input
                ref={inputRef}
                type="text"
                value={input}
                onChange={handleInputChange}
                onKeyDown={handleKeyDown}
                placeholder="Digite cartao, mesa (M5) ou QR Code..."
                className={`
                  w-full pl-16 pr-4 py-4 text-lg font-medium border-2 rounded-xl
                  transition-all duration-200
                  ${estado === 'consultando' 
                    ? 'border-primary-300 bg-primary-50' 
                    : 'border-gray-200 focus:border-primary-400'}
                  focus:outline-none focus:ring-2 focus:ring-primary-200
                `}
                disabled={estado === 'consultando'}
                autoComplete="off"
              />
              {estado === 'consultando' && (
                <div className="absolute right-3 top-1/2 -translate-y-1/2">
                  <Loader2 className="w-5 h-5 text-primary-500 animate-spin" />
                </div>
              )}
            </div>

            {/* Indicador de tipo detectado */}
            {tipoDetectado !== 'indefinido' && estado !== 'consultando' && (
              <div className={`flex items-center gap-2 px-3 py-2 rounded-lg mb-4 ${getCorTipo(tipoDetectado)}`}>
                {getIconeTipo(tipoDetectado)}
                <span className="text-sm font-medium">
                  Detectado: {getLabelTipo(tipoDetectado)}
                </span>
              </div>
            )}

            {/* Dica de uso */}
            <div className="text-xs text-gray-400 text-center">
              <span className="inline-flex items-center gap-1">
                <kbd className="px-1.5 py-0.5 bg-gray-100 rounded">Enter</kbd> para buscar
              </span>
              <span className="mx-2">|</span>
              <span className="inline-flex items-center gap-1">
                <kbd className="px-1.5 py-0.5 bg-gray-100 rounded">ESC</kbd> para fechar
              </span>
            </div>
          </>
        )}

        {/* Estado: Comanda Encontrada */}
        {estado === 'encontrado' && resultado && (
          <div className="space-y-4">
            {/* Info da comanda */}
            <div className="p-4 bg-primary-50 rounded-xl border border-primary-200">
              <div className="flex items-center justify-between mb-3">
                <div className="flex items-center gap-3">
                  <div className={`p-2 rounded-lg ${getCorTipo(resultado.tipo)}`}>
                    {getIconeTipo(resultado.tipo)}
                  </div>
                  <div>
                    <p className="text-sm text-gray-500">{getLabelTipo(resultado.tipo)}</p>
                    <p className="text-2xl font-bold text-gray-800">
                      #{String(resultado.numeroComanda).padStart(3, '0')}
                    </p>
                  </div>
                </div>
                <CheckCircle className="w-8 h-8 text-green-500" />
              </div>

              {/* Campo de valor */}
              <div className="flex items-center gap-3">
                <label className="text-sm text-gray-600">Valor:</label>
                <div className="relative flex-1">
                  <span className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-500 font-bold">R$</span>
                  <input
                    type="text"
                    value={valorConsumo}
                    onChange={(e) => {
                      const v = e.target.value.replace(/[^\d.]/g, '');
                      setValorConsumo(v);
                    }}
                    className="w-full pl-10 pr-4 py-2 border border-gray-300 rounded-lg font-mono text-lg font-bold focus:outline-none focus:ring-2 focus:ring-primary-200"
                    placeholder="0.00"
                  />
                </div>
              </div>
            </div>

            {/* Botoes de acao */}
            <div className="flex gap-3">
              <button
                onClick={handleNovaConsulta}
                className="flex-1 py-3 px-4 border border-gray-300 text-gray-700 font-medium rounded-xl hover:bg-gray-50 transition-colors"
              >
                Nova Busca
              </button>
              <button
                onClick={handleLiberar}
                className="flex-1 py-3 px-4 bg-success-500 text-white font-semibold rounded-xl hover:bg-success-600 transition-colors flex items-center justify-center gap-2"
              >
                <CheckCircle className="w-5 h-5" />
                Liberar
              </button>
            </div>
          </div>
        )}

        {/* Estado: Liberando */}
        {estado === 'liberando' && (
          <div className="flex flex-col items-center py-8">
            <Loader2 className="w-12 h-12 text-success-500 animate-spin mb-4" />
            <p className="text-lg font-medium text-gray-700">Liberando comanda...</p>
          </div>
        )}

        {/* Estado: Sucesso */}
        {estado === 'sucesso' && resultado && (
          <div className="flex flex-col items-center py-8">
            <div className="w-16 h-16 bg-green-100 rounded-full flex items-center justify-center mb-4">
              <CheckCircle className="w-10 h-10 text-green-500" />
            </div>
            <p className="text-lg font-semibold text-green-700">Comanda Liberada!</p>
            <p className="text-sm text-gray-500">#{String(resultado.numeroComanda).padStart(3, '0')}</p>
          </div>
        )}

        {/* Estado: Erro */}
        {estado === 'erro' && (
          <div className="space-y-4">
            <div className="flex flex-col items-center py-6">
              <div className="w-14 h-14 bg-red-100 rounded-full flex items-center justify-center mb-3">
                <AlertCircle className="w-8 h-8 text-red-500" />
              </div>
              <p className="text-lg font-medium text-red-700">Erro</p>
              <p className="text-sm text-red-600 text-center">{mensagemErro}</p>
            </div>
            <button
              onClick={handleNovaConsulta}
              className="w-full py-3 px-4 bg-gray-100 text-gray-700 font-medium rounded-xl hover:bg-gray-200 transition-colors"
            >
              Tentar Novamente
            </button>
          </div>
        )}
      </div>
    </div>
  );
}
