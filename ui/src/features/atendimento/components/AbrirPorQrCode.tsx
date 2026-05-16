import { useState, useRef, useEffect } from 'react';
import { QrCode, Camera, Keyboard, CheckCircle, AlertCircle, ArrowLeft, Loader2 } from 'lucide-react';
import { comandaService } from '../services/comandaService';

interface AbrirPorQrCodeProps {
  usuarioId: number;
  onSuccess: (resultado: { usoId: number; mensagem: string }) => void;
  onError: (erro: string) => void;
  onVoltar: () => void;
}

/**
 * Fluxo de abertura de comanda por QR Code
 * Permite digitar o código manualmente (scanner simula teclado)
 */
export function AbrirPorQrCode({ usuarioId, onSuccess, onError, onVoltar }: AbrirPorQrCodeProps) {
  const [codigoQr, setCodigoQr] = useState('');
  const [loading, setLoading] = useState(false);
  const [modoScanner, setModoScanner] = useState(true);
  const inputRef = useRef<HTMLInputElement>(null);

  // Focar no input ao montar (para capturar scanner)
  useEffect(() => {
    inputRef.current?.focus();
  }, []);

  // Manter foco no input (scanner mode)
  useEffect(() => {
    if (modoScanner) {
      const interval = setInterval(() => {
        if (document.activeElement !== inputRef.current) {
          inputRef.current?.focus();
        }
      }, 500);
      return () => clearInterval(interval);
    }
  }, [modoScanner]);

  // Abrir comanda por código QR
  const handleAbrir = async () => {
    if (!codigoQr.trim()) {
      onError('Digite ou escaneie o código do QR Code');
      return;
    }

    try {
      setLoading(true);
      const resultado = await comandaService.abrirPorQrCode(codigoQr.trim(), usuarioId);
      onSuccess({ usoId: resultado.usoId, mensagem: resultado.mensagem });
    } catch (error: any) {
      onError(error.message || 'Erro ao abrir comanda');
      // Limpar para nova tentativa
      setCodigoQr('');
      inputRef.current?.focus();
    } finally {
      setLoading(false);
    }
  };

  // Lidar com tecla Enter (scanner geralmente envia Enter após o código)
  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && codigoQr.trim()) {
      e.preventDefault();
      handleAbrir();
    }
  };

  return (
    <div className="fixed inset-0 bg-black/50 backdrop-blur-sm flex items-center justify-center z-50 p-4 animate-fade-in">
      <div className="bg-white rounded-2xl max-w-lg w-full shadow-2xl animate-scale-in overflow-hidden">
        {/* Header */}
        <div className="px-6 py-5 border-b border-gray-100 bg-gradient-to-r from-warning-50 to-white">
          <div className="flex items-center gap-4">
            <div className="w-12 h-12 rounded-xl bg-warning-100 flex items-center justify-center">
              <QrCode className="w-6 h-6 text-warning-600" />
            </div>
            <div>
              <h2 className="text-xl font-bold text-gray-800">Abrir por QR Code</h2>
              <p className="text-sm text-gray-500">Escaneie ou digite o código</p>
            </div>
          </div>
        </div>

        {/* Tabs de modo */}
        <div className="flex border-b border-gray-200">
          <button
            onClick={() => {
              setModoScanner(true);
              setTimeout(() => inputRef.current?.focus(), 100);
            }}
            className={`flex-1 py-3 px-4 text-sm font-medium transition-colors ${
              modoScanner
                ? 'text-warning-600 border-b-2 border-warning-500 bg-warning-50/50'
                : 'text-gray-500 hover:text-gray-700 hover:bg-gray-50'
            }`}
          >
            <Camera className="w-4 h-4 inline mr-2" />
            Scanner
          </button>
          <button
            onClick={() => {
              setModoScanner(false);
              setTimeout(() => inputRef.current?.focus(), 100);
            }}
            className={`flex-1 py-3 px-4 text-sm font-medium transition-colors ${
              !modoScanner
                ? 'text-warning-600 border-b-2 border-warning-500 bg-warning-50/50'
                : 'text-gray-500 hover:text-gray-700 hover:bg-gray-50'
            }`}
          >
            <Keyboard className="w-4 h-4 inline mr-2" />
            Digitar
          </button>
        </div>

        {/* Conteúdo */}
        <div className="p-6">
          {modoScanner ? (
            <div className="space-y-6">
              {/* Área visual do scanner */}
              <div className="relative">
                <div className="aspect-square max-w-xs mx-auto bg-gray-900 rounded-2xl overflow-hidden relative">
                  {/* Simulação de viewfinder */}
                  <div className="absolute inset-0 flex items-center justify-center">
                    <div className="w-48 h-48 border-2 border-warning-400 rounded-lg relative">
                      {/* Cantos animados */}
                      <div className="absolute -top-1 -left-1 w-6 h-6 border-t-4 border-l-4 border-warning-400 rounded-tl-lg" />
                      <div className="absolute -top-1 -right-1 w-6 h-6 border-t-4 border-r-4 border-warning-400 rounded-tr-lg" />
                      <div className="absolute -bottom-1 -left-1 w-6 h-6 border-b-4 border-l-4 border-warning-400 rounded-bl-lg" />
                      <div className="absolute -bottom-1 -right-1 w-6 h-6 border-b-4 border-r-4 border-warning-400 rounded-br-lg" />
                      
                      {/* Linha de scan animada */}
                      <div className="absolute inset-x-0 h-0.5 bg-warning-400 animate-scan-line" />
                    </div>
                  </div>
                  
                  {/* Ícone central */}
                  <div className="absolute inset-0 flex items-center justify-center">
                    <QrCode className="w-16 h-16 text-warning-400/30" />
                  </div>
                </div>

                {/* Status */}
                <div className="text-center mt-4">
                  {loading ? (
                    <div className="flex items-center justify-center gap-2 text-warning-600">
                      <Loader2 className="w-5 h-5 animate-spin" />
                      <span className="font-medium">Processando...</span>
                    </div>
                  ) : codigoQr ? (
                    <div className="flex items-center justify-center gap-2 text-success-600">
                      <CheckCircle className="w-5 h-5" />
                      <span className="font-medium">Código capturado!</span>
                    </div>
                  ) : (
                    <p className="text-gray-500">
                      Aponte o scanner para o QR Code
                    </p>
                  )}
                </div>
              </div>

              {/* Input oculto para capturar scanner */}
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

              {/* Código capturado */}
              {codigoQr && (
                <div className="bg-gray-50 rounded-xl p-4">
                  <p className="text-xs text-gray-500 mb-1">Código capturado:</p>
                  <p className="font-mono text-sm text-gray-800 break-all">{codigoQr}</p>
                </div>
              )}

              {/* Botão de confirmar */}
              <button
                onClick={handleAbrir}
                disabled={!codigoQr.trim() || loading}
                className="w-full py-4 bg-warning-500 text-white font-semibold rounded-xl
                         hover:bg-warning-600 disabled:opacity-50 disabled:cursor-not-allowed
                         transition-colors flex items-center justify-center gap-2"
              >
                {loading ? (
                  <>
                    <Loader2 className="w-5 h-5 animate-spin" />
                    Abrindo...
                  </>
                ) : (
                  <>
                    <CheckCircle className="w-5 h-5" />
                    Abrir Comanda
                  </>
                )}
              </button>
            </div>
          ) : (
            <div className="space-y-4">
              {/* Input manual */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">
                  Código do QR Code
                </label>
                <input
                  ref={inputRef}
                  type="text"
                  placeholder="Digite o código único..."
                  value={codigoQr}
                  onChange={(e) => setCodigoQr(e.target.value)}
                  onKeyDown={handleKeyDown}
                  className="w-full px-4 py-4 text-lg font-mono border border-gray-300 rounded-xl 
                           focus:outline-none focus:ring-2 focus:ring-warning-500 focus:border-transparent"
                  disabled={loading}
                />
                <p className="mt-2 text-xs text-gray-500">
                  Digite o código alfanumérico impresso ou exibido no QR Code
                </p>
              </div>

              {/* Botão de confirmar */}
              <button
                onClick={handleAbrir}
                disabled={!codigoQr.trim() || loading}
                className="w-full py-4 bg-warning-500 text-white font-semibold rounded-xl
                         hover:bg-warning-600 disabled:opacity-50 disabled:cursor-not-allowed
                         transition-colors flex items-center justify-center gap-2"
              >
                {loading ? (
                  <>
                    <Loader2 className="w-5 h-5 animate-spin" />
                    Abrindo...
                  </>
                ) : (
                  <>
                    <CheckCircle className="w-5 h-5" />
                    Abrir Comanda
                  </>
                )}
              </button>
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="px-6 py-4 border-t border-gray-100 bg-gray-50 flex justify-between items-center">
          <button
            onClick={onVoltar}
            disabled={loading}
            className="flex items-center gap-2 px-4 py-2 text-gray-600 hover:text-gray-800 
                     hover:bg-gray-100 rounded-lg transition-colors disabled:opacity-50"
          >
            <ArrowLeft className="w-4 h-4" />
            Voltar
          </button>
          
          {modoScanner && (
            <p className="text-xs text-gray-400">
              O scanner funciona como um teclado
            </p>
          )}
        </div>
      </div>
    </div>
  );
}
