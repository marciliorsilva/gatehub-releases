/**
 * Terminal Híbrido - Context
 * Estado global para comanda ativa no modo consumo
 */

import { createContext, useContext, useState, useCallback, ReactNode } from 'react';

// ============================================
// TIPOS
// ============================================

export type ModoOperacao = 'acesso' | 'consumo';
export type TipoOrigem = 'cartao' | 'mesa' | 'qrcode';
export type TipoOrigemConsumo = 'cartao' | 'mesa' | 'qrcode' | 'numero';
export type StatusComanda = 'aberta' | 'bloqueada';

export interface ComandaContexto {
  id: number;
  numero: number;
  tipoOrigem: 'CARTAO' | 'MESA' | 'QRCODE';
  identificador: string;
  horaAbertura: Date;
  status: StatusComanda;
}

export interface ItemComanda {
  id: number;
  codigo: string;
  nome: string;
  preco: number;
  quantidade: number;
  categoriaId: number;
}

export interface Produto {
  id: number;
  codigo: string;
  nome: string;
  preco: number;
  categoriaId: number;
}

export interface Categoria {
  id: number;
  nome: string;
  icone: string;
  cor: string;
}

// ============================================
// CONTEXTO
// ============================================

interface TerminalContextType {
  // Modo de operação
  modo: ModoOperacao;
  setModo: (m: ModoOperacao) => void;
  
  // Comanda ativa (modo consumo)
  comanda: ComandaContexto | null;
  setComanda: (c: ComandaContexto | null) => void;
  
  // Itens lançados
  itens: ItemComanda[];
  itemSelecionadoId: number | null;
  
  // Ações nos itens
  adicionarItem: (produto: Produto) => void;
  alterarQuantidade: (id: number, delta: number) => void;
  removerItem: (id: number) => void;
  selecionarItem: (id: number | null) => void;
  limparItens: () => void;
  
  // Totais
  totalItens: number;
  valorTotal: number;
  
  // Loading
  loading: boolean;
  setLoading: (l: boolean) => void;
}

const TerminalContext = createContext<TerminalContextType | undefined>(undefined);

// ============================================
// PROVIDER
// ============================================

export function TerminalProvider({ children }: { children: ReactNode }) {
  const [modo, setModo] = useState<ModoOperacao>('acesso');
  const [comanda, setComanda] = useState<ComandaContexto | null>(null);
  const [itens, setItens] = useState<ItemComanda[]>([]);
  const [itemSelecionadoId, setItemSelecionadoId] = useState<number | null>(null);
  const [loading, setLoading] = useState(false);

  // Adicionar item ou incrementar quantidade
  const adicionarItem = useCallback((produto: Produto) => {
    setItens(prev => {
      const existente = prev.find(i => i.id === produto.id);
      if (existente) {
        return prev.map(i => 
          i.id === produto.id ? { ...i, quantidade: i.quantidade + 1 } : i
        );
      }
      return [...prev, { ...produto, quantidade: 1 }];
    });
    setItemSelecionadoId(produto.id);
  }, []);

  // Alterar quantidade do item
  const alterarQuantidade = useCallback((id: number, delta: number) => {
    setItens(prev => 
      prev
        .map(i => i.id === id ? { ...i, quantidade: Math.max(0, i.quantidade + delta) } : i)
        .filter(i => i.quantidade > 0)
    );
  }, []);

  // Remover item
  const removerItem = useCallback((id: number) => {
    setItens(prev => {
      const novaLista = prev.filter(i => i.id !== id);
      if (itemSelecionadoId === id) {
        setItemSelecionadoId(novaLista.length > 0 ? novaLista[novaLista.length - 1].id : null);
      }
      return novaLista;
    });
  }, [itemSelecionadoId]);

  // Selecionar item
  const selecionarItem = useCallback((id: number | null) => {
    setItemSelecionadoId(id);
  }, []);

  // Limpar todos os itens
  const limparItens = useCallback(() => {
    setItens([]);
    setItemSelecionadoId(null);
  }, []);

  // Calcular totais
  const totalItens = itens.reduce((acc, i) => acc + i.quantidade, 0);
  const valorTotal = itens.reduce((acc, i) => acc + (i.preco * i.quantidade), 0);

  // Limpar estado ao mudar de modo
  const handleSetModo = useCallback((m: ModoOperacao) => {
    setModo(m);
    if (m === 'acesso') {
      setComanda(null);
      limparItens();
    }
  }, [limparItens]);

  // Limpar itens ao trocar comanda
  const handleSetComanda = useCallback((c: ComandaContexto | null) => {
    if (!c) {
      limparItens();
    }
    setComanda(c);
  }, [limparItens]);

  return (
    <TerminalContext.Provider value={{
      modo,
      setModo: handleSetModo,
      comanda,
      setComanda: handleSetComanda,
      itens,
      itemSelecionadoId,
      adicionarItem,
      alterarQuantidade,
      removerItem,
      selecionarItem,
      limparItens,
      totalItens,
      valorTotal,
      loading,
      setLoading,
    }}>
      {children}
    </TerminalContext.Provider>
  );
}

// ============================================
// HOOK
// ============================================

export function useTerminal() {
  const context = useContext(TerminalContext);
  if (!context) {
    throw new Error('useTerminal deve ser usado dentro de TerminalProvider');
  }
  return context;
}
