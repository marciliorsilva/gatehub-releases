import { useState } from 'react';
import { OrigemSelector, type TipoOrigem } from './OrigemSelector';
import { FecharPorCartao } from './FecharPorCartao';
import { FecharPorMesa } from './FecharPorMesa';
import { FecharPorQrCode } from './FecharPorQrCode';
import { ResultadoFechamentoModal } from './ResultadoFechamentoModal';

type Etapa = 'selecao' | 'cartao' | 'mesa' | 'qrcode' | 'resultado';

interface ResultadoFechamento {
  sucesso: boolean;
  mensagem: string;
  comandaId?: number;
  valorConsumo?: number;
}

interface FluxoFechamentoComandaProps {
  usuarioId: number;
  onComplete: () => void;
  onCancel: () => void;
}

/**
 * Componente principal do fluxo de fechamento de comanda
 * Gerencia a navegação entre as etapas
 */
export function FluxoFechamentoComanda({ usuarioId, onComplete, onCancel }: FluxoFechamentoComandaProps) {
  const [etapa, setEtapa] = useState<Etapa>('selecao');
  const [resultado, setResultado] = useState<ResultadoFechamento | null>(null);

  // Handler para seleção de origem
  const handleOrigemSelecionada = (tipo: TipoOrigem) => {
    setEtapa(tipo);
  };

  // Handler de sucesso genérico
  const handleSucesso = (res: { comandaId: number; mensagem: string; valorConsumo?: number }) => {
    setResultado({
      sucesso: true,
      mensagem: res.mensagem,
      comandaId: res.comandaId,
      valorConsumo: res.valorConsumo
    });
    setEtapa('resultado');
  };

  // Handler de erro genérico
  const handleErro = (erro: string) => {
    setResultado({
      sucesso: false,
      mensagem: erro
    });
    setEtapa('resultado');
  };

  // Handler para voltar à seleção
  const handleVoltar = () => {
    setEtapa('selecao');
  };

  // Handler para fechar o resultado
  const handleFecharResultado = () => {
    if (resultado?.sucesso) {
      onComplete();
    } else {
      setResultado(null);
      setEtapa('selecao');
    }
  };

  return (
    <>
      {/* Etapa 1: Seleção de origem */}
      {etapa === 'selecao' && (
        <OrigemSelector
          onSelect={handleOrigemSelecionada}
          onCancel={onCancel}
          titulo="Fechar Comanda"
          subtitulo="Selecione o tipo de identificação"
        />
      )}

      {/* Etapa 2a: Cartão Físico */}
      {etapa === 'cartao' && (
        <FecharPorCartao
          usuarioId={usuarioId}
          onSuccess={handleSucesso}
          onError={handleErro}
          onVoltar={handleVoltar}
        />
      )}

      {/* Etapa 2b: Mesa */}
      {etapa === 'mesa' && (
        <FecharPorMesa
          usuarioId={usuarioId}
          onSuccess={handleSucesso}
          onError={handleErro}
          onVoltar={handleVoltar}
        />
      )}

      {/* Etapa 2c: QR Code */}
      {etapa === 'qrcode' && (
        <FecharPorQrCode
          usuarioId={usuarioId}
          onSuccess={handleSucesso}
          onError={handleErro}
          onVoltar={handleVoltar}
        />
      )}

      {/* Etapa 3: Resultado */}
      {etapa === 'resultado' && resultado && (
        <ResultadoFechamentoModal
          resultado={resultado}
          onClose={handleFecharResultado}
        />
      )}
    </>
  );
}
