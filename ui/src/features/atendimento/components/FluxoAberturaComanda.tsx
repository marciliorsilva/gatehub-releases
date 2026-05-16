import { useState, useEffect } from 'react';
import { OrigemSelector, type TipoOrigem } from './OrigemSelector';
import { AbrirPorCartao } from './AbrirPorCartao';
import { AbrirPorMesa } from './AbrirPorMesa';
import { AbrirPorQrCode } from './AbrirPorQrCode';
import { ResultadoAberturaModal } from './ResultadoAberturaModal';

type Etapa = 'selecao' | 'cartao' | 'mesa' | 'qrcode' | 'resultado';

interface ResultadoAbertura {
  sucesso: boolean;
  mensagem: string;
  usoId?: number;
}

interface FluxoAberturaComandaProps {
  usuarioId: number;
  tipoOrigemInicial?: TipoOrigem;
  onComplete: () => void;
  onCancel: () => void;
}

/**
 * Componente principal do fluxo de abertura de comanda
 * Gerencia a navegacao entre as etapas e integra todos os subcomponentes
 * Suporta inicio direto em uma etapa especifica via tipoOrigemInicial
 */
export function FluxoAberturaComanda({ usuarioId, tipoOrigemInicial, onComplete, onCancel }: FluxoAberturaComandaProps) {
  // Se tipoOrigemInicial for passado, pular direto para a etapa correspondente
  const [etapa, setEtapa] = useState<Etapa>(tipoOrigemInicial || 'selecao');
  const [resultado, setResultado] = useState<ResultadoAbertura | null>(null);

  // Se tipoOrigemInicial mudar, atualizar a etapa
  useEffect(() => {
    if (tipoOrigemInicial) {
      setEtapa(tipoOrigemInicial);
    }
  }, [tipoOrigemInicial]);

  // Handler para selecao de origem
  const handleOrigemSelecionada = (tipo: TipoOrigem) => {
    setEtapa(tipo);
  };

  // Handler de sucesso genérico
  const handleSucesso = (res: { usoId: number; mensagem: string }) => {
    setResultado({
      sucesso: true,
      mensagem: res.mensagem,
      usoId: res.usoId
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
      // Em caso de erro, volta para a seleção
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
          titulo="Abrir Comanda"
          subtitulo="Selecione o tipo de identificação"
        />
      )}

      {/* Etapa 2a: Cartão Físico */}
      {etapa === 'cartao' && (
        <AbrirPorCartao
          usuarioId={usuarioId}
          onSuccess={handleSucesso}
          onError={handleErro}
          onVoltar={handleVoltar}
        />
      )}

      {/* Etapa 2b: Mesa */}
      {etapa === 'mesa' && (
        <AbrirPorMesa
          usuarioId={usuarioId}
          onSuccess={handleSucesso}
          onError={handleErro}
          onVoltar={handleVoltar}
        />
      )}

      {/* Etapa 2c: QR Code */}
      {etapa === 'qrcode' && (
        <AbrirPorQrCode
          usuarioId={usuarioId}
          onSuccess={handleSucesso}
          onError={handleErro}
          onVoltar={handleVoltar}
        />
      )}

      {/* Etapa 3: Resultado */}
      {etapa === 'resultado' && resultado && (
        <ResultadoAberturaModal
          resultado={resultado}
          onClose={handleFecharResultado}
        />
      )}
    </>
  );
}
