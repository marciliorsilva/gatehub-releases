import { useState, useEffect, useRef, useCallback } from 'react';
import { QrCode, X, Loader2, CheckCircle, AlertCircle, Printer, Copy, ExternalLink, RefreshCw } from 'lucide-react';
import { comandaService } from '../services/comandaService';
import { logger } from '../../../shared/services/loggerService';

interface GeracaoQrCodeRapidaProps {
  usuarioId: number;
  onSuccess: (resultado: { usoId: number; mensagem: string; codigoUnico: string; urlAcesso: string }) => void;
  onError: (erro: string) => void;
  onClose: () => void;
}

type EstadoGeracao = 'gerando' | 'pronto' | 'copiado' | 'imprimindo' | 'erro';

interface QrCodeGerado {
  codigoUnico: string;
  urlAcesso: string;
  usoId: number;
}

/**
 * Componente para geracao automatica de QR Code
 * Gera imediatamente ao abrir, exibe em destaque com acoes rapidas
 * Otimizado para velocidade operacional em PDV
 */
export function GeracaoQrCodeRapida({
  usuarioId,
  onSuccess,
  onError,
  onClose
}: GeracaoQrCodeRapidaProps) {
  const [estado, setEstado] = useState<EstadoGeracao>('gerando');
  const [qrCode, setQrCode] = useState<QrCodeGerado | null>(null);
  const [mensagemErro, setMensagemErro] = useState('');
  const [copiado, setCopiado] = useState(false);
  const qrContainerRef = useRef<HTMLDivElement>(null);

  // Gerar QR Code automaticamente ao montar
  useEffect(() => {
    gerarQrCode();
  }, []);

  // Fechar com ESC
  useEffect(() => {
    const handleEsc = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        onClose();
      }
    };
    document.addEventListener('keydown', handleEsc);
    return () => document.removeEventListener('keydown', handleEsc);
  }, [onClose]);

  const gerarQrCode = async () => {
    try {
      setEstado('gerando');
      setMensagemErro('');

      // Gerar codigo unico para o QR Code
      const codigoUnico = gerarCodigoUnico();
      
      // Abrir comanda com o QR Code
      const resultado = await comandaService.abrirPorQrCode(codigoUnico, usuarioId);

      const urlAcesso = resultado.qrCode?.urlAcesso || `https://mhacesso.com.br/c/${codigoUnico}`;

      setQrCode({
        codigoUnico,
        urlAcesso,
        usoId: resultado.usoId
      });
      setEstado('pronto');

    } catch (error: any) {
      logger.error('Erro ao gerar QR Code', 'GeracaoQrCodeRapida', error instanceof Error ? error : undefined);
      setMensagemErro(error.message || 'Erro ao gerar QR Code');
      setEstado('erro');
    }
  };

  // Gerar codigo unico alfanumerico
  const gerarCodigoUnico = (): string => {
    const timestamp = Date.now().toString(36);
    const random = Math.random().toString(36).substring(2, 8);
    return `${timestamp}${random}`.toUpperCase();
  };

  // Copiar link para clipboard
  const handleCopiarLink = useCallback(async () => {
    if (!qrCode) return;

    try {
      await navigator.clipboard.writeText(qrCode.urlAcesso);
      setCopiado(true);
      setEstado('copiado');

      // Feedback e fechamento automatico
      setTimeout(() => {
        onSuccess({
          usoId: qrCode.usoId,
          mensagem: 'QR Code copiado!',
          codigoUnico: qrCode.codigoUnico,
          urlAcesso: qrCode.urlAcesso
        });
      }, 800);

    } catch (error) {
      logger.error('Erro ao copiar URL do QR Code', 'GeracaoQrCodeRapida', error instanceof Error ? error : undefined);
      // Fallback para navegadores antigos
      const textArea = document.createElement('textarea');
      textArea.value = qrCode.urlAcesso;
      document.body.appendChild(textArea);
      textArea.select();
      document.execCommand('copy');
      document.body.removeChild(textArea);
      
      setCopiado(true);
      setEstado('copiado');
      setTimeout(() => {
        onSuccess({
          usoId: qrCode.usoId,
          mensagem: 'QR Code copiado!',
          codigoUnico: qrCode.codigoUnico,
          urlAcesso: qrCode.urlAcesso
        });
      }, 800);
    }
  }, [qrCode, onSuccess]);

  // Imprimir QR Code
  const handleImprimir = useCallback(() => {
    if (!qrCode) return;

    setEstado('imprimindo');

    // Criar janela de impressao
    const printWindow = window.open('', '_blank', 'width=400,height=500');
    if (!printWindow) {
      setEstado('pronto');
      return;
    }

    // HTML para impressao
    printWindow.document.write(`
      <!DOCTYPE html>
      <html>
      <head>
        <title>QR Code - ${qrCode.codigoUnico}</title>
        <style>
          body {
            font-family: Arial, sans-serif;
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            min-height: 100vh;
            margin: 0;
            padding: 20px;
            box-sizing: border-box;
          }
          .qr-container {
            text-align: center;
            border: 2px solid #333;
            padding: 20px;
            border-radius: 8px;
          }
          .qr-code {
            width: 200px;
            height: 200px;
            margin: 20px auto;
          }
          .codigo {
            font-size: 24px;
            font-weight: bold;
            margin: 10px 0;
            letter-spacing: 2px;
          }
          .url {
            font-size: 12px;
            color: #666;
            word-break: break-all;
          }
          .logo {
            font-size: 18px;
            font-weight: bold;
            color: #9333ea;
            margin-bottom: 10px;
          }
          @media print {
            body { padding: 0; }
          }
        </style>
      </head>
      <body>
        <div class="qr-container">
          <div class="logo">MH Acesso</div>
          <img class="qr-code" src="https://api.qrserver.com/v1/create-qr-code/?size=200x200&data=${encodeURIComponent(qrCode.urlAcesso)}" alt="QR Code" />
          <div class="codigo">${qrCode.codigoUnico}</div>
          <div class="url">${qrCode.urlAcesso}</div>
        </div>
        <script>
          window.onload = function() {
            window.print();
            window.onafterprint = function() { window.close(); };
          };
        </script>
      </body>
      </html>
    `);
    printWindow.document.close();

    // Callback de sucesso
    setTimeout(() => {
      onSuccess({
        usoId: qrCode.usoId,
        mensagem: 'QR Code enviado para impressao!',
        codigoUnico: qrCode.codigoUnico,
        urlAcesso: qrCode.urlAcesso
      });
    }, 1000);

  }, [qrCode, onSuccess]);

  // Concluir sem acao extra
  const handleConcluir = useCallback(() => {
    if (!qrCode) return;
    
    onSuccess({
      usoId: qrCode.usoId,
      mensagem: 'QR Code gerado com sucesso!',
      codigoUnico: qrCode.codigoUnico,
      urlAcesso: qrCode.urlAcesso
    });
  }, [qrCode, onSuccess]);

  return (
    <div className="relative animate-fade-in">
      {/* Card de geracao de QR */}
      <div className={`
        relative p-6 rounded-2xl border-2 transition-all duration-200 bg-white
        ${estado === 'erro' ? 'border-red-300' : 
          estado === 'copiado' ? 'border-green-300' : 
          'border-violet-200'}
      `}>
        {/* Botao fechar */}
        <button
          onClick={onClose}
          className="absolute top-3 right-3 p-1.5 rounded-lg text-gray-400 hover:text-gray-600 hover:bg-gray-100 transition-colors"
          title="Fechar (ESC)"
        >
          <X className="w-5 h-5" />
        </button>

        {/* Estado: Gerando */}
        {estado === 'gerando' && (
          <div className="flex flex-col items-center py-8">
            <div className="w-20 h-20 bg-violet-100 rounded-2xl flex items-center justify-center mb-4">
              <Loader2 className="w-10 h-10 text-violet-500 animate-spin" />
            </div>
            <h3 className="text-lg font-semibold text-gray-800 mb-1">Gerando QR Code...</h3>
            <p className="text-sm text-gray-500">Aguarde um momento</p>
          </div>
        )}

        {/* Estado: Erro */}
        {estado === 'erro' && (
          <div className="flex flex-col items-center py-6">
            <div className="w-16 h-16 bg-red-100 rounded-2xl flex items-center justify-center mb-4">
              <AlertCircle className="w-8 h-8 text-red-500" />
            </div>
            <h3 className="text-lg font-semibold text-red-800 mb-1">Erro ao gerar</h3>
            <p className="text-sm text-red-600 text-center mb-4">{mensagemErro}</p>
            <button
              onClick={gerarQrCode}
              className="flex items-center gap-2 px-4 py-2 bg-gray-100 text-gray-700 rounded-lg hover:bg-gray-200 transition-colors"
            >
              <RefreshCw className="w-4 h-4" />
              Tentar novamente
            </button>
          </div>
        )}

        {/* Estado: Pronto / Copiado / Imprimindo */}
        {(estado === 'pronto' || estado === 'copiado' || estado === 'imprimindo') && qrCode && (
          <div className="flex flex-col items-center">
            {/* Header */}
            <div className="flex items-center gap-3 mb-4">
              <div className={`w-10 h-10 rounded-xl flex items-center justify-center ${
                estado === 'copiado' ? 'bg-green-100' : 'bg-violet-100'
              }`}>
                {estado === 'copiado' ? (
                  <CheckCircle className="w-5 h-5 text-green-600" />
                ) : (
                  <QrCode className="w-5 h-5 text-violet-600" />
                )}
              </div>
              <div>
                <h3 className="text-lg font-semibold text-gray-800">
                  {estado === 'copiado' ? 'Link copiado!' : 'QR Code Gerado'}
                </h3>
                <p className="text-xs text-gray-500">Comanda aberta com sucesso</p>
              </div>
            </div>

            {/* QR Code Display */}
            <div 
              ref={qrContainerRef}
              className={`
                relative p-4 bg-white border-2 rounded-xl mb-4 transition-all
                ${estado === 'copiado' ? 'border-green-300 shadow-green-100' : 'border-gray-200'}
                shadow-lg
              `}
            >
              {/* QR Code Image usando API externa */}
              <img
                src={`https://api.qrserver.com/v1/create-qr-code/?size=180x180&data=${encodeURIComponent(qrCode.urlAcesso)}`}
                alt="QR Code"
                className="w-44 h-44"
              />
              
              {/* Codigo embaixo do QR */}
              <div className="text-center mt-3">
                <span className="text-lg font-mono font-bold text-violet-700 tracking-wider">
                  {qrCode.codigoUnico}
                </span>
              </div>

              {/* Overlay de sucesso */}
              {estado === 'copiado' && (
                <div className="absolute inset-0 bg-green-500/10 rounded-xl flex items-center justify-center">
                  <CheckCircle className="w-12 h-12 text-green-500" />
                </div>
              )}
            </div>

            {/* URL */}
            <div className="w-full px-3 py-2 bg-gray-50 rounded-lg mb-4">
              <p className="text-xs text-gray-400 mb-1">Link de acesso:</p>
              <p className="text-sm text-gray-600 font-mono break-all">{qrCode.urlAcesso}</p>
            </div>

            {/* Acoes rapidas */}
            <div className="flex gap-3 w-full">
              {/* Copiar Link */}
              <button
                onClick={handleCopiarLink}
                disabled={estado === 'copiado' || estado === 'imprimindo'}
                className={`
                  flex-1 flex items-center justify-center gap-2 px-4 py-3 rounded-xl font-medium
                  transition-all duration-200
                  ${estado === 'copiado' 
                    ? 'bg-green-500 text-white' 
                    : 'bg-violet-100 text-violet-700 hover:bg-violet-200 active:scale-95'}
                  disabled:opacity-50 disabled:cursor-not-allowed
                `}
              >
                {estado === 'copiado' ? (
                  <>
                    <CheckCircle className="w-5 h-5" />
                    Copiado!
                  </>
                ) : (
                  <>
                    <Copy className="w-5 h-5" />
                    Copiar Link
                  </>
                )}
              </button>

              {/* Imprimir */}
              <button
                onClick={handleImprimir}
                disabled={estado === 'copiado' || estado === 'imprimindo'}
                className={`
                  flex-1 flex items-center justify-center gap-2 px-4 py-3 rounded-xl font-medium
                  transition-all duration-200
                  bg-gray-100 text-gray-700 hover:bg-gray-200 active:scale-95
                  disabled:opacity-50 disabled:cursor-not-allowed
                `}
              >
                {estado === 'imprimindo' ? (
                  <>
                    <Loader2 className="w-5 h-5 animate-spin" />
                    Imprimindo...
                  </>
                ) : (
                  <>
                    <Printer className="w-5 h-5" />
                    Imprimir
                  </>
                )}
              </button>
            </div>

            {/* Botao concluir */}
            <button
              onClick={handleConcluir}
              className="mt-3 text-sm text-gray-500 hover:text-gray-700 underline"
            >
              Concluir sem acao
            </button>
          </div>
        )}
      </div>

      {/* Dica de teclado */}
      {estado === 'pronto' && (
        <p className="text-xs text-gray-400 text-center mt-2">
          <kbd className="px-1.5 py-0.5 bg-gray-100 rounded text-gray-500">ESC</kbd> para fechar
        </p>
      )}
    </div>
  );
}
