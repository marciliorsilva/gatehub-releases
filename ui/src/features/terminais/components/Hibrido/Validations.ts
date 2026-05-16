/**
 * Terminal Híbrido - Validações de Negócio
 * Valida operações antes de executar
 */

import { ComandaContexto, ItemComanda, StatusComanda } from './ComandaContext';

// ============================================
// TIPOS DE ERRO
// ============================================

export interface ValidacaoResultado {
  valido: boolean;
  codigo?: string;
  mensagem?: string;
  detalhe?: string;
}

// ============================================
// CÓDIGOS DE ERRO
// ============================================

export const ERROS = {
  // Comanda
  COMANDA_NAO_ATIVA: {
    codigo: 'COMANDA_NAO_ATIVA',
    mensagem: 'Nenhuma comanda ativa',
    detalhe: 'Identifique uma comanda antes de continuar',
  },
  COMANDA_BLOQUEADA: {
    codigo: 'COMANDA_BLOQUEADA',
    mensagem: 'Comanda bloqueada',
    detalhe: 'Não é possível lançar itens em comanda bloqueada',
  },
  COMANDA_INEXISTENTE: {
    codigo: 'COMANDA_INEXISTENTE',
    mensagem: 'Comanda não encontrada',
    detalhe: 'Verifique o número e tente novamente',
  },
  COMANDA_JA_ABERTA: {
    codigo: 'COMANDA_JA_ABERTA',
    mensagem: 'Comanda já está em uso',
    detalhe: 'Esta comanda já está aberta em outro terminal',
  },

  // Cartão
  CARTAO_INATIVO: {
    codigo: 'CARTAO_INATIVO',
    mensagem: 'Cartão inativo',
    detalhe: 'Este cartão foi desativado pelo administrador',
  },
  CARTAO_INDISPONIVEL: {
    codigo: 'CARTAO_INDISPONIVEL',
    mensagem: 'Cartão indisponível',
    detalhe: 'Este cartão está marcado como perdido ou danificado',
  },
  CARTAO_NAO_ENCONTRADO: {
    codigo: 'CARTAO_NAO_ENCONTRADO',
    mensagem: 'Cartão não cadastrado',
    detalhe: 'Verifique o número do cartão',
  },

  // Mesa
  MESA_INATIVA: {
    codigo: 'MESA_INATIVA',
    mensagem: 'Mesa inativa',
    detalhe: 'Esta mesa foi desativada pelo administrador',
  },
  MESA_NAO_ENCONTRADA: {
    codigo: 'MESA_NAO_ENCONTRADA',
    mensagem: 'Mesa não cadastrada',
    detalhe: 'Verifique o número da mesa',
  },

  // QR Code
  QRCODE_INVALIDO: {
    codigo: 'QRCODE_INVALIDO',
    mensagem: 'QR Code inválido',
    detalhe: 'Escaneie novamente ou digite manualmente',
  },
  QRCODE_EXPIRADO: {
    codigo: 'QRCODE_EXPIRADO',
    mensagem: 'QR Code expirado',
    detalhe: 'Solicite um novo QR Code',
  },

  // Itens
  SEM_ITENS: {
    codigo: 'SEM_ITENS',
    mensagem: 'Nenhum item lançado',
    detalhe: 'Adicione ao menos um produto antes de bloquear',
  },
  PRODUTO_INDISPONIVEL: {
    codigo: 'PRODUTO_INDISPONIVEL',
    mensagem: 'Produto indisponível',
    detalhe: 'Este produto está esgotado ou foi desativado',
  },

  // Geral
  ENTRADA_INVALIDA: {
    codigo: 'ENTRADA_INVALIDA',
    mensagem: 'Entrada inválida',
    detalhe: 'Digite um valor válido',
  },
  OPERACAO_NAO_PERMITIDA: {
    codigo: 'OPERACAO_NAO_PERMITIDA',
    mensagem: 'Operação não permitida',
    detalhe: 'Você não tem permissão para esta ação',
  },
  ERRO_CONEXAO: {
    codigo: 'ERRO_CONEXAO',
    mensagem: 'Erro de conexão',
    detalhe: 'Verifique sua conexão e tente novamente',
  },
} as const;

// ============================================
// VALIDADORES
// ============================================

/**
 * Valida se pode lançar produto
 */
export function validarLancamentoProduto(
  comanda: ComandaContexto | null
): ValidacaoResultado {
  // Deve ter comanda ativa
  if (!comanda) {
    return { valido: false, ...ERROS.COMANDA_NAO_ATIVA };
  }

  // Comanda não pode estar bloqueada
  if (comanda.status === 'bloqueada') {
    return { valido: false, ...ERROS.COMANDA_BLOQUEADA };
  }

  return { valido: true };
}

/**
 * Valida se pode bloquear comanda
 */
export function validarBloqueioComanda(
  comanda: ComandaContexto | null,
  itens: ItemComanda[]
): ValidacaoResultado {
  // Deve ter comanda ativa
  if (!comanda) {
    return { valido: false, ...ERROS.COMANDA_NAO_ATIVA };
  }

  // Deve ter ao menos um item
  if (itens.length === 0) {
    return { valido: false, ...ERROS.SEM_ITENS };
  }

  // Comanda já bloqueada
  if (comanda.status === 'bloqueada') {
    return { valido: false, ...ERROS.COMANDA_BLOQUEADA };
  }

  return { valido: true };
}

/**
 * Valida entrada numérica
 */
export function validarEntradaNumerica(valor: string): ValidacaoResultado {
  if (!valor || valor.trim() === '') {
    return { valido: false, ...ERROS.ENTRADA_INVALIDA };
  }

  const numero = parseInt(valor, 10);
  if (isNaN(numero) || numero <= 0) {
    return { 
      valido: false, 
      codigo: 'NUMERO_INVALIDO',
      mensagem: 'Número inválido',
      detalhe: 'Digite um número maior que zero',
    };
  }

  return { valido: true };
}

/**
 * Valida número do cartão
 */
export function validarNumeroCartao(numero: string): ValidacaoResultado {
  const validacaoNumerica = validarEntradaNumerica(numero);
  if (!validacaoNumerica.valido) return validacaoNumerica;

  const num = parseInt(numero, 10);
  if (num < 1 || num > 999) {
    return {
      valido: false,
      codigo: 'CARTAO_FORA_RANGE',
      mensagem: 'Número fora do intervalo',
      detalhe: 'O cartão deve ser entre 001 e 999',
    };
  }

  return { valido: true };
}

/**
 * Valida número da mesa
 */
export function validarNumeroMesa(numero: string): ValidacaoResultado {
  const validacaoNumerica = validarEntradaNumerica(numero);
  if (!validacaoNumerica.valido) return validacaoNumerica;

  const num = parseInt(numero, 10);
  if (num < 1 || num > 999) {
    return {
      valido: false,
      codigo: 'MESA_FORA_RANGE',
      mensagem: 'Número fora do intervalo',
      detalhe: 'A mesa deve ser entre 1 e 999',
    };
  }

  return { valido: true };
}

/**
 * Valida código QR
 */
export function validarCodigoQR(codigo: string): ValidacaoResultado {
  if (!codigo || codigo.trim() === '') {
    return { valido: false, ...ERROS.ENTRADA_INVALIDA };
  }

  if (codigo.length < 4) {
    return {
      valido: false,
      codigo: 'QRCODE_CURTO',
      mensagem: 'Código muito curto',
      detalhe: 'O código deve ter pelo menos 4 caracteres',
    };
  }

  return { valido: true };
}

// ============================================
// PARSER DE ERROS DO BACKEND
// ============================================

/**
 * Interpreta erro do backend e retorna mensagem amigável
 */
export function interpretarErroBackend(error: any): ValidacaoResultado {
  const mensagem = error?.message || error?.toString() || 'Erro desconhecido';
  const mensagemLower = mensagem.toLowerCase();

  // Mapear erros conhecidos
  if (mensagemLower.includes('inativo') || mensagemLower.includes('inactive')) {
    if (mensagemLower.includes('cartao') || mensagemLower.includes('card')) {
      return { valido: false, ...ERROS.CARTAO_INATIVO };
    }
    if (mensagemLower.includes('mesa') || mensagemLower.includes('table')) {
      return { valido: false, ...ERROS.MESA_INATIVA };
    }
  }

  if (mensagemLower.includes('não encontrad') || mensagemLower.includes('not found')) {
    if (mensagemLower.includes('cartao') || mensagemLower.includes('card')) {
      return { valido: false, ...ERROS.CARTAO_NAO_ENCONTRADO };
    }
    if (mensagemLower.includes('mesa') || mensagemLower.includes('table')) {
      return { valido: false, ...ERROS.MESA_NAO_ENCONTRADA };
    }
    return { valido: false, ...ERROS.COMANDA_INEXISTENTE };
  }

  if (mensagemLower.includes('já em uso') || mensagemLower.includes('already') || mensagemLower.includes('in use')) {
    return { valido: false, ...ERROS.COMANDA_JA_ABERTA };
  }

  if (mensagemLower.includes('bloqueada') || mensagemLower.includes('blocked')) {
    return { valido: false, ...ERROS.COMANDA_BLOQUEADA };
  }

  if (mensagemLower.includes('indisponível') || mensagemLower.includes('unavailable')) {
    return { valido: false, ...ERROS.CARTAO_INDISPONIVEL };
  }

  if (mensagemLower.includes('expirado') || mensagemLower.includes('expired')) {
    return { valido: false, ...ERROS.QRCODE_EXPIRADO };
  }

  if (mensagemLower.includes('conexão') || mensagemLower.includes('connection') || mensagemLower.includes('network')) {
    return { valido: false, ...ERROS.ERRO_CONEXAO };
  }

  // Erro genérico
  return {
    valido: false,
    codigo: 'ERRO_DESCONHECIDO',
    mensagem: 'Erro inesperado',
    detalhe: mensagem,
  };
}
