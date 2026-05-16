import { useState, useRef, useEffect } from 'react';
import { QrCode, Search, CheckCircle, ArrowLeft, Loader2, Camera, Keyboard } from 'lucide-react';
import { comandaService } from '../services/comandaService';

interface FecharPorQrCodeProps {
  usuarioId: number;
  onSuccess: (resultado: { comandaId: number; mensagem: string; valorConsumo?: number }) => void;
  onError: (erro: string) => void;
  onVoltar: () => void;
}

/**
 * Fluxo de fechamento de comanda por QR Code
 */
export function FecharPorQrCode({ usuarioId, onSuccess, onError, onVoltar }: FecharPorQrCodeProps) {
  const [etapa, setEtapa] = useState<'busca' | 'valor'>('busca');
  const [codigoQr, setCodigoQr] = useState('');
  const [valorConsumo, setValorConsumo] = useState('');
  const [loading, setLoading] = useState(false);
  const [modoScanner, setModoScanner] = useState(true);
  const [dadosQrCode, setDadosQrCode] = useState<{ 
    comandaId: number; 
    valorAtual?: number 
  } | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    inputRef.current?.focus();
  }, [etapa, modoScanner]);

  // Manter foco no input (scanner mode)
  useEffect(() => {
    if (modoScanner && etapa === 'busca') {
      const interval = setInterval(() => {
        if (document.activeElement !== inputRef.current) {
          inputRef.current?.focus();
        }
      }, 500);
      return () => clearInterval(interval);
    }
  }, [modoScanner, etapa]);

  // Buscar comanda pelo QR Code
  const handleBuscar = async () => {
    if (!codigoQr.trim()) {
      onError('Digite ou escaneie o código do QR Code');
      return;
    }

    try {
      setLoading(true);
      const consulta = await comandaService.consultarPorQrCode(codigoQr.trim());
      
      if (!consulta || !consulta.comanda || !consulta.qrCode) {
        onError('QR Code não encontrado');
        return;
      }

      if (!consulta.qrCode.estaValido) {
        onError('QR Code inválido ou expirado');
        return;
      }

      if (consulta.comanda.statusAtual !== 'BLOQUEADA') {
        onError('Esta comanda não está em uso');
        return;
      }

      setDadosQrCode({
        comandaId: consulta.comanda.id,
        valorAtual: consulta.comanda.valorConsumo
      });
      setValorConsumo(consulta.comanda.valorConsumo?.toFixed(2) || '0.00');
      setEtapa('valor');
    } catch (error: any) {
      onError(error.message || 'Erro ao buscar QR Code');
      setCodigoQr('');
    } finally {
      setLoading(false);
    }
  };

  // Fechar comanda
  const handleFechar = async () => {
    if (!dadosQrCode) return;

    try {
      setLoading(true);
      const valor = parseFloat(valorConsumo) || 0;
      
      const resultado = await comandaService.fecharComanda({
        usuarioId,
        tipoOrigem: 'qrcode',
        codigoUnico: codigoQr.trim(),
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
      if (etapa === 'busca' && codigoQr.trim()) {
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
              <QrCode className="w-6 h-6 text-success-600" />
            </div>
            <div>
              <h2 className="text-xl font-bold text-gray-800">Fechar por QR Code</h2>
              <p className="text-sm text-gray-500">
                {etapa === 'busca' ? 'Escaneie ou digite o código' : 'Confirme o valor do consumo'}
              </p>
            </div>
          </div>
        </div>

        {/* Conteúdo */}
        <div className="p-6">
          {etapa === 'busca' ? (
            <div className="space-y-4">
              {/* Tabs de modo */}
              <div className="flex border border-gray-200 rounded-lg overflow-hidden">
                <button
                  onClick={() => {
                    setModoScanner(true);
                    setTimeout(() => inputRef.current?.focus(), 100);
                  }}
                  className={`flex-1 py-2 px-4 text-sm font-medium transition-colors flex items-center justify-center gap-2 ${
                    modoScanner
                      ? 'bg-success-500 text-white'
                      : 'bg-white text-gray-600 hover:bg-gray-50'
                  }`}
                >
                  <Camera className="w-4 h-4" />
                  Scanner
                </button>
                <button
                  onClick={() => {
                    setModoScanner(false);
                    setTimeout(() => inputRef.current?.focus(), 100);
                  }}
                  className={`flex-1 py-2 px-4 text-sm font-medium transition-colors flex items-center justify-center gap-2 ${
                    !modoScanner
                      ? 'bg-success-500 text-white'
                      : 'bg-white text-gray-600 hover:bg-gray-50'
                  }`}
                >
                  <Keyboard className="w-4 h-4" />
                  Digitar
                </button>
              </div>

              {modoScanner ? (
                <>
                  {/* Área visual do scanner */}
                  <div className="aspect-video bg-gray-900 rounded-xl overflow-hidden relative flex items-center justify-center">
                    <div className="w-32 h-32 border-2 border-success-400 rounded-lg relative">
                      <div className="absolute -top-1 -left-1 w-4 h-4 border-t-2 border-l-2 border-success-400" />
                      <div className="absolute -top-1 -right-1 w-4 h-4 border-t-2 border-r-2 border-success-400" />
                      <div className="absolute -bottom-1 -left-1 w-4 h-4 border-b-2 border-l-2 border-success-400" />
                      <div className="absolute -bottom-1 -right-1 w-4 h-4 border-b-2 border-r-2 border-success-400" />
                    </div>
                    <QrCode className="absolute w-12 h-12 text-success-400/20" />
                  </div>

                  {/* Input oculto para scanner */}
                  <input
                    ref={inputRef}
                    type="text"
                    value={codigoQr}
                    onChange={(e) => setCodigoQr(e.target.value)}
                    onKeyDown={handleKeyDown}
                    className="sr-only"
                    autoComplete="off"
                    disabled={loading}
                  />

                  {codigoQr && (
                    <div className="bg-gray-50 rounded-xl p-3">
                      <p className="text-xs text-gray-500 mb-1">Código capturado:</p>
                      <p className="font-mono text-sm text-gray-800 break-all">{codigoQr}</p>
                    </div>
                  )}
                </>
              ) : (
                <div>
                  <label className="block text-sm font-medium text-gray-700 mb-2">
                    Código do QR Code
                  </label>
                  <input
                    ref={inputRef}
                    type="text"
                    placeholder="Digite o código..."
                    value={codigoQr}
                    onChange={(e) => setCodigoQr(e.target.value)}
                    onKeyDown={handleKeyDown}
                    className="w-full px-4 py-4 text-lg font-mono border border-gray-300 rounded-xl 
                             focus:outline-none focus:ring-2 focus:ring-success-500 focus:border-transparent"
                    disabled={loading}
                  />
                </div>
              )}

              <button
                onClick={handleBuscar}
                disabled={!codigoQr.trim() || loading}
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
                    Buscar Comanda
                  </>
                )}
              </button>
            </div>
          ) : (
            <div className="space-y-4">
              {/* Info do QR Code */}
              <div className="bg-gray-50 rounded-xl p-4 flex items-center gap-4">
                <div className="w-12 h-12 bg-success-100 rounded-lg flex items-center justify-center">
                  <QrCode className="w-6 h-6 text-success-600" />
                </div>
                <div>
                  <p className="font-medium text-gray-800">QR Code Validado</p>
                  <p className="text-sm text-gray-500">Comanda #{dadosQrCode?.comandaId}</p>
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
                    Fechar Comanda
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
