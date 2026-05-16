import { useState, useCallback } from 'react';
import { logger } from '../../../shared/services/loggerService';
import { 
  CreditCard, UtensilsCrossed, QrCode, Clock, DollarSign, 
  CheckCircle, Loader2, AlertCircle, User, Hash
} from 'lucide-react';
import { comandaService, type Comanda, type OrigemComanda } from '../services/comandaService';

interface DetalheComandaLiberacaoProps {
  comanda: Comanda;
  usuarioId: number;
  onLiberacaoCompleta: (mensagem: string) => void;
  onError: (erro: string) => void;
  onClose?: () => void;
}

type EstadoLiberacao = 'visualizando' | 'liberando' | 'sucesso' | 'erro';

/**
 * Componente de detalhe da comanda para liberacao
 * Exibe todas as informacoes relevantes e permite liberar com um clique
 * Focado em prevencao de erro humano - informacoes claras e diretas
 */
export function DetalheComandaLiberacao({
  comanda,
  usuarioId,
  onLiberacaoCompleta,
  onError,
  onClose
}: DetalheComandaLiberacaoProps) {
  const [estado, setEstado] = useState<EstadoLiberacao>('visualizando');
  const [valorConsumo, setValorConsumo] = useState<string>(
    comanda.valorConsumo?.toFixed(2) || ''
  );
  const [mensagemErro, setMensagemErro] = useState('');

  // Calcular tempo desde o bloqueio
  const calcularTempoDecorrido = useCallback(() => {
    const agora = new Date();
    const dataBloqueio = comanda.ultimaDataEvento 
      ? new Date(comanda.ultimaDataEvento)
      : new Date(comanda.criadoEm);
    
    const diffMs = agora.getTime() - dataBloqueio.getTime();
    const diffMin = Math.floor(diffMs / (1000 * 60));
    const diffHoras = Math.floor(diffMin / 60);
    const minRestantes = diffMin % 60;

    if (diffHoras > 0) {
      return { texto: `${diffHoras}h ${minRestantes}min`, minutos: diffMin };
    }
    return { texto: `${diffMin} minutos`, minutos: diffMin };
  }, [comanda]);

  const tempoDecorrido = calcularTempoDecorrido();

  // Determinar cor baseada no tempo (alerta visual)
  const getTempoAlertaClass = () => {
    if (tempoDecorrido.minutos > 120) return 'text-red-600 bg-red-50'; // +2h = critico
    if (tempoDecorrido.minutos > 60) return 'text-amber-600 bg-amber-50'; // +1h = atencao
    return 'text-gray-600 bg-gray-50'; // Normal
  };

  // Obter info da origem
  const getOrigemInfo = (origem?: OrigemComanda | null) => {
    if (!origem || !origem.tipo) {
      return { icon: Hash, label: 'Sem origem', cor: 'text-gray-400 bg-gray-50', valor: '-' };
    }

    switch (origem.tipo) {
      case 'cartao':
        return {
          icon: CreditCard,
          label: 'Cartao Fisico',
          cor: 'text-blue-600 bg-blue-50',
          valor: origem.numeroCartao ? `#${String(origem.numeroCartao).padStart(3, '0')}` : '-'
        };
      case 'mesa':
        return {
          icon: UtensilsCrossed,
          label: 'Mesa',
          cor: 'text-amber-600 bg-amber-50',
          valor: origem.numeroMesa ? `Mesa ${origem.numeroMesa}` : '-'
        };
      case 'qrcode':
        return {
          icon: QrCode,
          label: 'QR Code',
          cor: 'text-violet-600 bg-violet-50',
          valor: origem.codigoQr ? origem.codigoQr.slice(0, 8) : '-'
        };
      default:
        return { icon: Hash, label: 'Desconhecido', cor: 'text-gray-400 bg-gray-50', valor: '-' };
    }
  };

  const origemInfo = getOrigemInfo(comanda.origem);
  const OrigemIcon = origemInfo.icon;

  // Liberar comanda
  const handleLiberar = useCallback(async () => {
    setEstado('liberando');
    setMensagemErro('');

    try {
      const valorFinal = valorConsumo ? parseFloat(valorConsumo) : comanda.valorConsumo || 0;

      // Liberar a comanda (atualizar status para LIBERADA)
      await comandaService.updateComanda(comanda.id, {
        statusAtual: 'LIBERADA',
        valorConsumo: valorFinal,
        usuarioId
      });

      // Gerar XML de saída — aguarda conclusão real
      const xmlResult = await comandaService.saveComandaXml(comanda.numero, 'L', {
        rollbackNumeroCartao: comanda.numero,
        rollbackUsuarioId: usuarioId,
        rollbackOperacao: 'liberacao',
      });

      if (!xmlResult.success) {
        const msg = xmlResult.rolledBack
          ? `Falha ao gerar XML — liberação cancelada e revertida. Verifique a pasta de rede.`
          : `Falha ao gerar XML. Comanda liberada no banco mas XML não gravado. Contate o administrador.`;
        setMensagemErro(msg);
        setEstado('erro');
        onError(msg);
        return;
      }

      setEstado('sucesso');

      setTimeout(() => {
        onLiberacaoCompleta(`Comanda #${String(comanda.numero).padStart(3, '0')} liberada com sucesso!`);
      }, 800);

    } catch (error: any) {
      logger.error('Erro ao liberar comanda', 'DetalheComandaLiberacao', error instanceof Error ? error : undefined);
      setMensagemErro(error.message || 'Erro ao liberar comanda');
      setEstado('erro');
      onError(error.message);
    }
  }, [comanda, valorConsumo, usuarioId, onLiberacaoCompleta, onError]);

  return (
    <div className="animate-fade-in">
      <div className={`
        bg-white rounded-2xl border-2 overflow-hidden transition-all duration-200
        ${estado === 'erro' ? 'border-red-300' : 
          estado === 'sucesso' ? 'border-green-300' :
          'border-gray-200'}
      `}>
        {/* Header com numero da comanda */}
        <div className="px-6 py-4 bg-gradient-to-r from-gray-50 to-white border-b border-gray-100">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-4">
              <div className="w-14 h-14 bg-warning-100 rounded-xl flex items-center justify-center">
                <span className="text-2xl font-bold text-warning-700">
                  {String(comanda.numero).padStart(3, '0')}
                </span>
              </div>
              <div>
                <h3 className="text-lg font-bold text-gray-800">Comanda #{String(comanda.numero).padStart(3, '0')}</h3>
                <div className="flex items-center gap-2 mt-1">
                  <span className="px-2 py-0.5 bg-warning-100 text-warning-700 text-xs font-semibold rounded-full">
                    BLOQUEADA
                  </span>
                  {comanda.origem?.tipo && (
                    <span className={`px-2 py-0.5 text-xs font-medium rounded-full ${origemInfo.cor}`}>
                      {origemInfo.label}
                    </span>
                  )}
                </div>
              </div>
            </div>

            {/* Tempo decorrido - Alerta visual */}
            <div className={`px-4 py-2 rounded-xl ${getTempoAlertaClass()}`}>
              <div className="flex items-center gap-2">
                <Clock className="w-5 h-5" />
                <div className="text-right">
                  <p className="text-xs opacity-70">Bloqueada ha</p>
                  <p className="text-lg font-bold">{tempoDecorrido.texto}</p>
                </div>
              </div>
            </div>
          </div>
        </div>

        {/* Corpo - Informacoes detalhadas */}
        {estado === 'visualizando' && (
          <div className="p-6">
            {/* Grid de informacoes */}
            <div className="grid grid-cols-2 gap-4 mb-6">
              {/* Origem */}
              <div className="p-4 bg-gray-50 rounded-xl">
                <div className="flex items-center gap-3 mb-2">
                  <div className={`p-2 rounded-lg ${origemInfo.cor}`}>
                    <OrigemIcon className="w-5 h-5" />
                  </div>
                  <span className="text-sm font-medium text-gray-500">Origem</span>
                </div>
                <p className="text-lg font-bold text-gray-800">{origemInfo.valor}</p>
                <p className="text-xs text-gray-400">{origemInfo.label}</p>
              </div>

              {/* Atendente que bloqueou */}
              <div className="p-4 bg-gray-50 rounded-xl">
                <div className="flex items-center gap-3 mb-2">
                  <div className="p-2 rounded-lg bg-primary-50 text-primary-600">
                    <User className="w-5 h-5" />
                  </div>
                  <span className="text-sm font-medium text-gray-500">Bloqueada por</span>
                </div>
                <p className="text-lg font-bold text-gray-800 truncate">
                  {comanda.ultimoUsuario || comanda.modificadoPor || 'Sistema'}
                </p>
                <p className="text-xs text-gray-400">
                  {comanda.ultimaDataEvento 
                    ? new Date(comanda.ultimaDataEvento).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })
                    : '-'}
                </p>
              </div>
            </div>

            {/* Valor do consumo - Campo editavel */}
            <div className="p-4 bg-success-50 rounded-xl border border-success-200 mb-6">
              <div className="flex items-center justify-between mb-3">
                <div className="flex items-center gap-2">
                  <DollarSign className="w-5 h-5 text-success-600" />
                  <span className="text-sm font-medium text-success-700">Valor do Consumo</span>
                </div>
              </div>
              <div className="flex items-center gap-3">
                <span className="text-2xl font-bold text-success-700">R$</span>
                <input
                  type="text"
                  value={valorConsumo}
                  onChange={(e) => {
                    const v = e.target.value.replace(/[^\d.]/g, '');
                    if (v === '' || /^\d*\.?\d{0,2}$/.test(v)) {
                      setValorConsumo(v);
                    }
                  }}
                  className="flex-1 text-3xl font-bold text-success-700 bg-transparent border-b-2 border-success-300 focus:border-success-500 focus:outline-none py-1 font-mono"
                  placeholder="0.00"
                />
              </div>
              {!valorConsumo && (
                <p className="text-xs text-success-600 mt-2">
                  Informe o valor total do consumo
                </p>
              )}
            </div>

            {/* Botao de liberacao - Grande e destacado */}
            <button
              onClick={handleLiberar}
              className="w-full py-4 bg-success-500 hover:bg-success-600 text-white font-bold text-lg 
                       rounded-xl transition-all duration-200 shadow-lg hover:shadow-xl
                       hover:-translate-y-0.5 active:translate-y-0 active:shadow-md
                       flex items-center justify-center gap-3"
            >
              <CheckCircle className="w-6 h-6" />
              Liberar Comanda
            </button>

            {/* Aviso de conferencia */}
            <p className="text-xs text-gray-400 text-center mt-3">
              Confira os dados antes de liberar. Esta acao nao pode ser desfeita.
            </p>
          </div>
        )}

        {/* Estado: Liberando */}
        {estado === 'liberando' && (
          <div className="p-8 flex flex-col items-center">
            <Loader2 className="w-16 h-16 text-success-500 animate-spin mb-4" />
            <p className="text-lg font-medium text-gray-700">Liberando comanda...</p>
            <p className="text-sm text-gray-500">Aguarde um momento</p>
          </div>
        )}

        {/* Estado: Sucesso */}
        {estado === 'sucesso' && (
          <div className="p-8 flex flex-col items-center bg-green-50">
            <div className="w-20 h-20 bg-green-100 rounded-full flex items-center justify-center mb-4">
              <CheckCircle className="w-12 h-12 text-green-500" />
            </div>
            <p className="text-xl font-bold text-green-700">Comanda Liberada!</p>
            <p className="text-sm text-green-600">
              #{String(comanda.numero).padStart(3, '0')} • R$ {valorConsumo || '0.00'}
            </p>
          </div>
        )}

        {/* Estado: Erro */}
        {estado === 'erro' && (
          <div className="p-6">
            <div className="flex flex-col items-center py-4 mb-4">
              <div className="w-16 h-16 bg-red-100 rounded-full flex items-center justify-center mb-3">
                <AlertCircle className="w-10 h-10 text-red-500" />
              </div>
              <p className="text-lg font-medium text-red-700">Erro ao liberar</p>
              <p className="text-sm text-red-600 text-center">{mensagemErro}</p>
            </div>
            <button
              onClick={() => setEstado('visualizando')}
              className="w-full py-3 bg-gray-100 text-gray-700 font-medium rounded-xl hover:bg-gray-200 transition-colors"
            >
              Tentar Novamente
            </button>
          </div>
        )}
      </div>
    </div>
  );
}
