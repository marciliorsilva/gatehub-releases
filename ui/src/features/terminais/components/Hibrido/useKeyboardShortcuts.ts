/**
 * Terminal Híbrido - Hook de Atalhos de Teclado
 * Gerencia todos os atalhos do terminal
 */

import { useEffect, useCallback } from 'react';
import { useTerminal } from './ComandaContext';

interface KeyboardShortcutsOptions {
  onModoAcesso?: () => void;
  onModoConsumo?: () => void;
  onTipoCartao?: () => void;
  onTipoMesa?: () => void;
  onTipoQrCode?: () => void;
  onConfirmar?: () => void;
  onLimpar?: () => void;
  onBloquear?: () => void;
  enabled?: boolean;
}

/**
 * Hook para gerenciar atalhos de teclado do terminal
 */
export function useKeyboardShortcuts(options: KeyboardShortcutsOptions = {}) {
  const { 
    modo, 
    setModo, 
    itens, 
    itemSelecionadoId, 
    alterarQuantidade, 
    removerItem,
    selecionarItem 
  } = useTerminal();

  const {
    onModoAcesso,
    onModoConsumo,
    onTipoCartao,
    onTipoMesa,
    onTipoQrCode,
    onConfirmar,
    onLimpar,
    onBloquear,
    enabled = true,
  } = options;

  const handleKeyDown = useCallback((e: KeyboardEvent) => {
    if (!enabled) return;

    // ============================================
    // ATALHOS GLOBAIS
    // ============================================
    
    // F1 ? Modo Acesso
    if (e.key === 'F1') {
      e.preventDefault();
      setModo('acesso');
      onModoAcesso?.();
      return;
    }

    // F2 ? Modo Consumo
    if (e.key === 'F2') {
      e.preventDefault();
      setModo('consumo');
      onModoConsumo?.();
      return;
    }

    // ESC ? Limpar
    if (e.key === 'Escape') {
      e.preventDefault();
      if (itemSelecionadoId && modo === 'consumo') {
        selecionarItem(null);
      } else {
        onLimpar?.();
      }
      return;
    }

    // ============================================
    // ATALHOS MODO ACESSO
    // ============================================
    if (modo === 'acesso') {
      // F5 ? Cartão
      if (e.key === 'F5') {
        e.preventDefault();
        onTipoCartao?.();
        return;
      }

      // F6 ? Mesa
      if (e.key === 'F6') {
        e.preventDefault();
        onTipoMesa?.();
        return;
      }

      // F7 ? QR Code
      if (e.key === 'F7') {
        e.preventDefault();
        onTipoQrCode?.();
        return;
      }
    }

    // ============================================
    // ATALHOS MODO CONSUMO
    // ============================================
    if (modo === 'consumo' && itens.length > 0) {
      const ultimoItem = itens[itens.length - 1];
      const itemAtivo = itemSelecionadoId 
        ? itens.find(i => i.id === itemSelecionadoId) 
        : ultimoItem;

      // + ou = ? Aumentar quantidade
      if ((e.key === '+' || e.key === '=') && itemAtivo) {
        e.preventDefault();
        alterarQuantidade(itemAtivo.id, 1);
        return;
      }

      // - ? Reduzir quantidade
      if (e.key === '-' && itemAtivo) {
        e.preventDefault();
        alterarQuantidade(itemAtivo.id, -1);
        return;
      }

      // Del ? Remover item
      if (e.key === 'Delete' && itemAtivo) {
        e.preventDefault();
        removerItem(itemAtivo.id);
        return;
      }

      // Ctrl+B ? Bloquear comanda
      if (e.ctrlKey && e.key.toLowerCase() === 'b') {
        e.preventDefault();
        onBloquear?.();
        return;
      }
    }
  }, [
    enabled, 
    modo, 
    setModo, 
    itens, 
    itemSelecionadoId, 
    alterarQuantidade, 
    removerItem,
    selecionarItem,
    onModoAcesso,
    onModoConsumo,
    onTipoCartao,
    onTipoMesa,
    onTipoQrCode,
    onLimpar,
    onBloquear,
  ]);

  useEffect(() => {
    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [handleKeyDown]);
}

/**
 * Configuração de atalhos por modo
 */
export const ATALHOS = {
  global: [
    { tecla: 'F1', descricao: 'Acesso' },
    { tecla: 'F2', descricao: 'Consumo' },
    { tecla: 'Enter', descricao: 'Confirmar' },
    { tecla: 'Esc', descricao: 'Limpar' },
  ],
  acesso: [
    { tecla: 'F5', descricao: 'Cartão' },
    { tecla: 'F6', descricao: 'Mesa' },
    { tecla: 'F7', descricao: 'QR' },
  ],
  consumo: [
    { tecla: '+/-', descricao: 'Qtd' },
    { tecla: 'Del', descricao: 'Remover' },
    { tecla: 'Ctrl+B', descricao: 'Bloquear' },
  ],
} as const;
