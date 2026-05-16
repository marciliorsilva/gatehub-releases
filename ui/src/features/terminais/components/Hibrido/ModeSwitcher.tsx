/**
 * Terminal Híbrido - Alternador de Modos
 * Abas principais: ACESSO e CONSUMO
 */

import { LogIn, ShoppingCart } from 'lucide-react';
import { useTerminal, ModoOperacao } from './ComandaContext';

export function ModeSwitcher() {
  const { modo, setModo } = useTerminal();

  return (
    <div className="bg-gray-800 px-6 shrink-0">
      <div className="flex">
        <ModeTab
          modo="acesso"
          ativo={modo === 'acesso'}
          onClick={() => setModo('acesso')}
          icon={LogIn}
          label="ACESSO"
          atalho="F1"
          corAtivo="bg-success-500"
        />

        <ModeTab
          modo="consumo"
          ativo={modo === 'consumo'}
          onClick={() => setModo('consumo')}
          icon={ShoppingCart}
          label="CONSUMO"
          atalho="F2"
          corAtivo="bg-primary-500"
        />

        {/* Preenchimento */}
        <div className="flex-1 bg-gray-700" />
      </div>
    </div>
  );
}

interface ModeTabProps {
  modo: ModoOperacao;
  ativo: boolean;
  onClick: () => void;
  icon: React.ComponentType<{ className?: string }>;
  label: string;
  atalho: string;
  corAtivo: string;
}

function ModeTab({ ativo, onClick, icon: Icon, label, atalho, corAtivo }: ModeTabProps) {
  return (
    <button
      onClick={onClick}
      className={`
        relative flex items-center gap-3 px-8 py-4 font-bold text-lg transition-all
        ${ativo 
          ? `${corAtivo} text-white rounded-t-xl` 
          : 'bg-gray-700 text-gray-400 hover:bg-gray-600 hover:text-gray-200'
        }
      `}
    >
      <Icon className="w-6 h-6" />
      <span>{label}</span>
      <kbd className={`
        ml-2 px-2 py-0.5 text-xs rounded
        ${ativo ? 'bg-white/20' : 'bg-gray-600'}
      `}>
        {atalho}
      </kbd>
    </button>
  );
}
