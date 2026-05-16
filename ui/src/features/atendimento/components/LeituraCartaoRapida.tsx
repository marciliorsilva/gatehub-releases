import { useState, useRef, useEffect, useCallback } from 'react';
import { CreditCard, CheckCircle, AlertCircle, Loader2, X } from 'lucide-react';
import { comandaService } from '../services/comandaService';

interface LeituraCartaoRapidaProps {
  usuarioId: number;
  onSuccess: (resultado: { usoId: number; mensagem: string; numeroCartao: number }) => void;
  onError: (erro: string) => void;
  onCancel: () => void;
}

type EstadoLeitura = 'aguardando' | 'processando' | 'sucesso' | 'erro';

/**
 * Componente de leitura rapida de cartao fisico
 * Otimizado para velocidade operacional em PDV
 * 
 * Fluxo:
 * 1. Auto-foco no input invisivel
 * 2. Leitura de codigo de barras ou digitacao
 * 3. Processamento automatico ao completar
 * 4. Feedback visual discreto
 * 5. Fechamento automatico apos sucesso
 */
export function LeituraCartaoRapida({ 
  usuarioId, 
  onSuccess, 
  onError, 
  onCancel 
}: LeituraCartaoRapidaProps) {
  const [estado, setEstado] = useState<EstadoLeitura>('aguardando');
  const [buffer, setBuffer] = useState('');
  const [mensagem, setMensagem] = useState('');
  const [numeroProcessado, setNumeroProcessado] = useState<number | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);
  const timeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const processandoRef = useRef(false);

  // Auto-foco ao montar
  useEffect(() => {
    // Pequeno delay para garantir que o componente renderizou
    const focusTimer = setTimeout(() => {
      inputRef.current?.focus();
    }, 50);

    return () => {
      clearTimeout(focusTimer);
      if (timeoutRef.current) {
        clearTimeout(timeoutRef.current);
      }
    };
  }, []);

  // Manter foco no input (importante para leitores de codigo de barras)
  const manterFoco = useCallback(() => {
    if (estado === 'aguardando' && inputRef.current) {
      inputRef.current.focus();
    }
  }, [estado]);

  // Processar abertura de comanda
  const processarAbertura = useCallback(async (numero: number) => {
    if (processandoRef.current) return;
    processandoRef.current = true;

    setEstado('processando');
    setNumeroProcessado(numero);

    try {
      const resultado = await comandaService.abrirPorCartao(numero, usuarioId);
      
      setEstado('sucesso');
      setMensagem(resultado.mensagem || `Cartao #${String(numero).padStart(3, '0')} aberto`);

      // Callback de sucesso apos breve delay para feedback visual
      setTimeout(() => {
        onSuccess({ 
          usoId: resultado.usoId, 
          mensagem: resultado.mensagem,
          numeroCartao: numero
        });
      }, 800);

    } catch (error: any) {
      setEstado('erro');
      setMensagem(error.message || 'Erro ao abrir comanda');
      
      // Reset apos erro para permitir nova tentativa
      setTimeout(() => {
        setEstado('aguardando');
        setBuffer('');
        setMensagem('');
        processandoRef.current = false;
        inputRef.current?.focus();
      }, 2000);
    }
  }, [usuarioId, onSuccess]);

  // Handler de input - detecta codigo de barras ou digitacao
  const handleInput = useCallback((e: React.ChangeEvent<HTMLInputElement>) => {
    const value = e.target.value.replace(/\D/g, '');
    setBuffer(value);

    // Limpar timeout anterior
    if (timeoutRef.current) {
      clearTimeout(timeoutRef.current);
    }

    // Se temos 3 digitos, processar imediatamente
    if (value.length >= 3) {
      const numero = parseInt(value.slice(0, 3));
      if (!isNaN(numero) && numero >= 0 && numero <= 999) {
        processarAbertura(numero);
        return;
      }
    }

    // Auto-processar apos 500ms de inatividade (para leitores lentos)
    if (value.length > 0) {
      timeoutRef.current = setTimeout(() => {
        const numero = parseInt(value);
        if (!isNaN(numero) && numero >= 0 && numero <= 999) {
          processarAbertura(numero);
        }
      }, 500);
    }
  }, [processarAbertura]);

  // Handler de tecla - Enter para confirmar manualmente
  const handleKeyDown = useCallback((e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && buffer.length > 0) {
      const numero = parseInt(buffer);
      if (!isNaN(numero) && numero >= 0 && numero <= 999) {
        processarAbertura(numero);
      }
    } else if (e.key === 'Escape') {
      onCancel();
    }
  }, [buffer, processarAbertura, onCancel]);

  // Cor do estado
  const getEstadoStyles = () => {
    switch (estado) {
      case 'processando':
        return {
          bg: 'bg-primary-50 border-primary-300',
          icon: <Loader2 className="w-8 h-8 text-primary-500 animate-spin" />,
          text: 'text-primary-700'
        };
      case 'sucesso':
        return {
          bg: 'bg-green-50 border-green-300',
          icon: <CheckCircle className="w-8 h-8 text-green-500" />,
          text: 'text-green-700'
        };
      case 'erro':
        return {
          bg: 'bg-red-50 border-red-300',
          icon: <AlertCircle className="w-8 h-8 text-red-500" />,
          text: 'text-red-700'
        };
      default:
        return {
          bg: 'bg-white border-primary-200 hover:border-primary-400',
          icon: <CreditCard className="w-8 h-8 text-primary-400" />,
          text: 'text-gray-600'
        };
    }
  };

  const styles = getEstadoStyles();

  return (
    <div 
      className="relative animate-fade-in"
      onClick={manterFoco}
    >
      {/* Card de leitura - inline, sem modal */}
      <div 
        className={`
          relative p-6 rounded-2xl border-2 transition-all duration-200
          ${styles.bg}
          ${estado === 'aguardando' ? 'cursor-text' : ''}
        `}
      >
        {/* Botao fechar */}
        <button
          onClick={onCancel}
          className="absolute top-3 right-3 p-1.5 rounded-lg text-gray-400 hover:text-gray-600 hover:bg-gray-100 transition-colors"
          title="Cancelar (ESC)"
        >
          <X className="w-5 h-5" />
        </button>

        {/* Conteudo principal */}
        <div className="flex items-center gap-5">
          {/* Icone de estado */}
          <div className={`
            w-16 h-16 rounded-xl flex items-center justify-center flex-shrink-0
            ${estado === 'sucesso' ? 'bg-green-100' : 
              estado === 'erro' ? 'bg-red-100' : 
              estado === 'processando' ? 'bg-primary-100' : 'bg-primary-50'}
            transition-colors duration-200
          `}>
            {styles.icon}
          </div>

          {/* Info e input */}
          <div className="flex-1 min-w-0">
            {estado === 'aguardando' && (
              <>
                <h3 className="text-lg font-semibold text-gray-800 mb-1">
                  Leitura de Cartao
                </h3>
                <p className="text-sm text-gray-500 mb-3">
                  Passe o cartao ou digite o numero
                </p>
                
                {/* Display do numero sendo digitado */}
                <div className="flex items-center gap-2">
                  <span className="text-2xl font-mono font-bold text-primary-600">
                    #{buffer.padStart(3, '0').slice(-3)}
                  </span>
                  <span className="w-0.5 h-6 bg-primary-500 animate-pulse" />
                </div>
              </>
            )}

            {estado === 'processando' && (
              <>
                <h3 className="text-lg font-semibold text-gray-800 mb-1">
                  Abrindo comanda...
                </h3>
                <p className="text-sm text-primary-600">
                  Cartao #{String(numeroProcessado).padStart(3, '0')}
                </p>
              </>
            )}

            {estado === 'sucesso' && (
              <>
                <h3 className="text-lg font-semibold text-green-800 mb-1">
                  Comanda aberta!
                </h3>
                <p className="text-sm text-green-600">{mensagem}</p>
              </>
            )}

            {estado === 'erro' && (
              <>
                <h3 className="text-lg font-semibold text-red-800 mb-1">
                  Erro na abertura
                </h3>
                <p className="text-sm text-red-600">{mensagem}</p>
                <p className="text-xs text-gray-500 mt-1">Tentando novamente...</p>
              </>
            )}
          </div>

          {/* Numero grande do cartao (quando processando/sucesso) */}
          {(estado === 'processando' || estado === 'sucesso') && numeroProcessado !== null && (
            <div className={`
              w-20 h-20 rounded-xl flex items-center justify-center flex-shrink-0
              ${estado === 'sucesso' ? 'bg-green-100' : 'bg-primary-100'}
            `}>
              <span className={`
                text-2xl font-bold
                ${estado === 'sucesso' ? 'text-green-700' : 'text-primary-700'}
              `}>
                #{String(numeroProcessado).padStart(3, '0')}
              </span>
            </div>
          )}
        </div>

        {/* Input invisivel para capturar leitura */}
        <input
          ref={inputRef}
          type="text"
          inputMode="numeric"
          value={buffer}
          onChange={handleInput}
          onKeyDown={handleKeyDown}
          onBlur={manterFoco}
          className="absolute opacity-0 w-0 h-0 pointer-events-none"
          autoComplete="off"
          autoCorrect="off"
          autoCapitalize="off"
          spellCheck={false}
          disabled={estado === 'processando' || estado === 'sucesso'}
        />

        {/* Barra de progresso sutil */}
        {estado === 'processando' && (
          <div className="absolute bottom-0 left-0 right-0 h-1 bg-primary-100 rounded-b-2xl overflow-hidden">
            <div className="h-full bg-primary-500 animate-pulse" style={{ width: '100%' }} />
          </div>
        )}

        {/* Indicador de sucesso */}
        {estado === 'sucesso' && (
          <div className="absolute bottom-0 left-0 right-0 h-1 bg-green-500 rounded-b-2xl" />
        )}
      </div>

      {/* Dica de teclado */}
      {estado === 'aguardando' && (
        <p className="text-xs text-gray-400 text-center mt-2">
          <kbd className="px-1.5 py-0.5 bg-gray-100 rounded text-gray-500">Enter</kbd> para confirmar • 
          <kbd className="px-1.5 py-0.5 bg-gray-100 rounded text-gray-500 ml-1">ESC</kbd> para cancelar
        </p>
      )}
    </div>
  );
}
