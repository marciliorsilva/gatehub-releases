/**
 * Terminal Híbrido - Layout Principal
 * Estrutura base com Header e Footer
 * 
 * NOTA: Nome do usuário e horas já estão no header principal do sistema
 */

import { ReactNode } from 'react';
import { 
  ShoppingCart, Wifi, WifiOff, Keyboard 
} from 'lucide-react';
import { ATALHOS } from './useKeyboardShortcuts';

// ============================================
// HEADER SIMPLIFICADO
// ============================================

interface HeaderProps {
  online?: boolean;
}

export function TerminalHeader({ online = true }: HeaderProps) {
  return (
    <header className="bg-gray-900 text-white px-6 py-4 shrink-0">
      <div className="flex items-center justify-between">
        {/* Logo e Título */}
        <div className="flex items-center gap-4">
          <div className="w-12 h-12 bg-primary-500 rounded-xl flex items-center justify-center">
            <ShoppingCart className="w-7 h-7" />
          </div>
          <div>
            <h1 className="text-2xl font-bold tracking-wide">TERMINAL DE CONSUMO</h1>
            <p className="text-sm text-gray-400">Lançamento de Produtos</p>
          </div>
        </div>

        {/* Status de Conexão */}
        <StatusIndicator online={online} />
      </div>
    </header>
  );
}

function StatusIndicator({ online }: { online: boolean }) {
  return (
    <div className={`
      flex items-center gap-2 px-4 py-2 rounded-xl text-sm font-medium
      ${online ? 'bg-success-500/20 text-success-400' : 'bg-error-500/20 text-error-400'}
    `}>
      {online ? <Wifi className="w-5 h-5" /> : <WifiOff className="w-5 h-5" />}
      <span>{online ? 'ONLINE' : 'OFFLINE'}</span>
    </div>
  );
}

// ============================================
// FOOTER COM ATALHOS (apenas consumo)
// ============================================

export function TerminalFooter() {
  return (
    <footer className="bg-gray-800 text-gray-400 px-6 py-3 shrink-0">
      <div className="flex items-center justify-center gap-8 text-sm">
        <div className="flex items-center gap-2">
          <Keyboard className="w-4 h-4" />
          <span className="font-medium text-gray-300">ATALHOS:</span>
        </div>

        {/* Atalhos de Consumo */}
        {ATALHOS.consumo.map(a => (
          <AtalhoBadge key={a.tecla} tecla={a.tecla} descricao={a.descricao} />
        ))}

        <span className="text-gray-600">|</span>

        {/* Atalhos de Ação */}
        <AtalhoBadge tecla="Enter" descricao="Confirmar" />
        <AtalhoBadge tecla="Esc" descricao="Limpar" />
      </div>
    </footer>
  );
}

function AtalhoBadge({ tecla, descricao }: { tecla: string; descricao: string }) {
  return (
    <span className="flex items-center gap-1">
      <kbd className="px-2 py-1 bg-gray-700 rounded font-mono text-xs">{tecla}</kbd>
      <span>{descricao}</span>
    </span>
  );
}

// ============================================
// LAYOUT PRINCIPAL
// ============================================

interface TerminalLayoutProps {
  online?: boolean;
  children: ReactNode;
}

export function TerminalLayout({ online = true, children }: TerminalLayoutProps) {
  return (
    <div className="h-full flex flex-col bg-gray-100">
      <TerminalHeader online={online} />
      {children}
      <TerminalFooter />
    </div>
  );
}
