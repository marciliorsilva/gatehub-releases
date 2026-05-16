import { useState, useRef, useEffect } from 'react';
import { Grid3X3, Search, CheckCircle, ArrowLeft, Loader2, MapPin, Users } from 'lucide-react';
import { comandaService } from '../services/comandaService';

interface FecharPorMesaProps {
  usuarioId: number;
  onSuccess: (resultado: { comandaId: number; mensagem: string; valorConsumo?: number }) => void;
  onError: (erro: string) => void;
  onVoltar: () => void;
}

/**
 * Fluxo de fechamento de comanda por Mesa
 */
export function FecharPorMesa({ usuarioId, onSuccess, onError, onVoltar }: FecharPorMesaProps) {
  const [etapa, setEtapa] = useState<'busca' | 'valor'>('busca');
  const [numeroMesa, setNumeroMesa] = useState('');
  const [valorConsumo, setValorConsumo] = useState('');
  const [loading, setLoading] = useState(false);
  const [dadosMesa, setDadosMesa] = useState<{ 
    comandaId: number; 
    identificador: string;
    valorAtual?: number 
  } | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    inputRef.current?.focus();
  }, [etapa]);

  // Buscar comanda pela mesa
  const handleBuscar = async () => {
    const numero = parseInt(numeroMesa);
    
    if (isNaN(numero) || numero < 0 || numero > 999) {
      onError('Número da mesa inválido (0-999)');
      return;
    }

    try {
      setLoading(true);
      const consulta = await comandaService.consultarPorMesa(numero);
      
      if (!consulta || !consulta.comanda || !consulta.mesa) {
        onError('Mesa não encontrada ou sem comanda associada');
        return;
      }

      if (consulta.comanda.statusAtual !== 'BLOQUEADA') {
        onError('Esta mesa não está ocupada');
        return;
      }

      setDadosMesa({
        comandaId: consulta.comanda.id,
        identificador: consulta.mesa.identificador,
        valorAtual: consulta.comanda.valorConsumo
      });
      setValorConsumo(consulta.comanda.valorConsumo?.toFixed(2) || '0.00');
      setEtapa('valor');
    } catch (error: any) {
      onError(error.message || 'Erro ao buscar mesa');
    } finally {
      setLoading(false);
    }
  };

  // Fechar comanda
  const handleFechar = async () => {
    if (!dadosMesa) return;

    try {
      setLoading(true);
      const valor = parseFloat(valorConsumo) || 0;
      
      const resultado = await comandaService.fecharComanda({
        usuarioId,
        tipoOrigem: 'mesa',
        numeroMesa: parseInt(numeroMesa),
        valorConsumo: valor
      });

      onSuccess({
        comandaId: resultado.comandaId,
        mensagem: resultado.mensagem,
        valorConsumo: valor
      });
    } catch (error: any) {
      onError(error.message || 'Erro ao fechar comanda');
    } finally {
      setLoading(false);
    }
  };

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter') {
      if (etapa === 'busca' && numeroMesa) {
        handleBuscar();
      } else if (etapa === 'valor') {
        handleFechar();
      }
    }
  };

  return (
    <div className="fixed inset-0 bg-black/50 backdrop-blur-sm flex items-center justify-center z-50 p-4 animate-fade-in">
      <div className="bg-white rounded-2xl max-w-lg w-full shadow-2xl animate-scale-in overflow-hidden">
        {/* Header */}
        <div className="px-6 py-5 border-b border-gray-100 bg-gradient-to-r from-success-50 to-white">
          <div className="flex items-center gap-4">
            <div className="w-12 h-12 rounded-xl bg-success-100 flex items-center justify-center">
              <Grid3X3 className="w-6 h-6 text-success-600" />
            </div>
            <div>
              <h2 className="text-xl font-bold text-gray-800">Fechar por Mesa</h2>
              <p className="text-sm text-gray-500">
                {etapa === 'busca' ? 'Digite o número da mesa' : 'Confirme o valor do consumo'}
              </p>
            </div>
          </div>
        </div>

        {/* Conteúdo */}
        <div className="p-6">
          {etapa === 'busca' ? (
            <div className="space-y-4">
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">
                  Número da Mesa
                </label>
                <div className="relative">
                  <Grid3X3 className="absolute left-4 top-1/2 -translate-y-1/2 w-6 h-6 text-gray-300" />
                  <input
                    ref={inputRef}
                    type="text"
                    inputMode="numeric"
                    placeholder="Digite o número"
                    value={numeroMesa}
                    onChange={(e) => setNumeroMesa(e.target.value.replace(/\D/g, '').slice(0, 3))}
                    onKeyDown={handleKeyDown}
                    className="w-full pl-14 pr-4 py-4 text-2xl font-bold text-center border border-gray-300 rounded-xl 
                             focus:outline-none focus:ring-2 focus:ring-success-500 focus:border-transparent"
                    disabled={loading}
                  />
                </div>
              </div>

              <button
                onClick={handleBuscar}
                disabled={!numeroMesa || loading}
                className="w-full py-4 bg-success-500 text-white font-semibold rounded-xl
                         hover:bg-success-600 disabled:opacity-50 disabled:cursor-not-allowed
                         transition-colors flex items-center justify-center gap-2"
              >
                {loading ? (
                  <>
                    <Loader2 className="w-5 h-5 animate-spin" />
                    Buscando...
                  </>
                ) : (
                  <>
                    <Search className="w-5 h-5" />
                    Buscar Mesa
                  </>
                )}
              </button>
            </div>
          ) : (
            <div className="space-y-4">
              {/* Info da mesa */}
              <div className="bg-gray-50 rounded-xl p-4 flex items-center gap-4">
                <div className="w-12 h-12 bg-success-100 rounded-lg flex items-center justify-center">
                  <Grid3X3 className="w-6 h-6 text-success-600" />
                </div>
                <div>
                  <p className="font-medium text-gray-800">{dadosMesa?.identificador}</p>
                  <p className="text-sm text-gray-500">Comanda #{dadosMesa?.comandaId}</p>
                </div>
              </div>

              {/* Input de valor */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">
                  Valor do Consumo
                </label>
                <div className="relative">
                  <span className="absolute left-4 top-1/2 -translate-y-1/2 text-xl font-bold text-gray-400">
                    R$
                  </span>
                  <input
                    ref={inputRef}
                    type="text"
                    inputMode="decimal"
                    placeholder="0.00"
                    value={valorConsumo}
                    onChange={(e) => {
                      const value = e.target.value.replace(/[^\d.,]/g, '').replace(',', '.');
                      if (/^\d*\.?\d{0,2}$/.test(value)) {
                        setValorConsumo(value);
                      }
                    }}
                    onKeyDown={handleKeyDown}
                    className="w-full pl-14 pr-4 py-4 text-2xl font-bold text-right border border-gray-300 rounded-xl 
                             focus:outline-none focus:ring-2 focus:ring-success-500 focus:border-transparent"
                    disabled={loading}
                  />
                </div>
              </div>

              <button
                onClick={handleFechar}
                disabled={loading}
                className="w-full py-4 bg-success-500 text-white font-semibold rounded-xl
                         hover:bg-success-600 disabled:opacity-50 disabled:cursor-not-allowed
                         transition-colors flex items-center justify-center gap-2"
              >
                {loading ? (
                  <>
                    <Loader2 className="w-5 h-5 animate-spin" />
                    Fechando...
                  </>
                ) : (
                  <>
                    <CheckCircle className="w-5 h-5" />
                    Fechar Mesa
                  </>
                )}
              </button>
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="px-6 py-4 border-t border-gray-100 bg-gray-50">
          <button
            onClick={etapa === 'valor' ? () => setEtapa('busca') : onVoltar}
            disabled={loading}
            className="flex items-center gap-2 px-4 py-2 text-gray-600 hover:text-gray-800 
                     hover:bg-gray-100 rounded-lg transition-colors disabled:opacity-50"
          >
            <ArrowLeft className="w-4 h-4" />
            Voltar
          </button>
        </div>
      </div>
    </div>
  );
}
