// Componentes de Atendimento - Fluxos de Abertura e Fechamento de Comanda

// Seletor de Origem
export { OrigemSelector, type TipoOrigem } from './OrigemSelector';

// Seletor Centralizado (novo layout)
export { SeletorOrigemCentralizado, ListaCartoes, ListaMesas, type ModoVisualizacao } from './SeletorOrigemCentralizado';

// Acoes Rapidas
export { AcoesRapidasAbertura, type TipoOrigem as TipoOrigemAcaoRapida } from './AcoesRapidasAbertura';

// Leitura Rapida (fluxo otimizado para velocidade)
export { LeituraCartaoRapida } from './LeituraCartaoRapida';
export { SelecaoMesaRapida } from './SelecaoMesaRapida';
export { GeracaoQrCodeRapida } from './GeracaoQrCodeRapida';

// Entrada Unificada e Detalhe (Terminal de Saida)
export { EntradaUnificadaLiberacao } from './EntradaUnificadaLiberacao';
export { DetalheComandaLiberacao } from './DetalheComandaLiberacao';

// Fluxo de Abertura
export { FluxoAberturaComanda } from './FluxoAberturaComanda';
export { AbrirPorCartao } from './AbrirPorCartao';
export { AbrirPorMesa } from './AbrirPorMesa';
export { AbrirPorQrCode } from './AbrirPorQrCode';
export { ResultadoAberturaModal } from './ResultadoAberturaModal';

// Fluxo de Fechamento
export { FluxoFechamentoComanda } from './FluxoFechamentoComanda';
export { FecharPorCartao } from './FecharPorCartao';
export { FecharPorMesa } from './FecharPorMesa';
export { FecharPorQrCode } from './FecharPorQrCode';
export { ResultadoFechamentoModal } from './ResultadoFechamentoModal';

// Telas principais
export { BloqueioComandas } from './BloqueioComandas';
export { LiberacaoComandas } from './LiberacaoComandas';
