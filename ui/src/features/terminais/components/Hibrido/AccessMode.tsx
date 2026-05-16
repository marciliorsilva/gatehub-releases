/**
 * Terminal Híbrido - Modo Acesso
 * Fluxo rápido de abertura/bloqueio de comandas
 */

import { useState, useRef, useEffect } from 'react';
import { LogIn, CreditCard, UtensilsCrossed, QrCode } from 'lucide-react';
import { useAuth } from '../../../../app/contexts/AuthContext';
import { comandaService } from '../../../atendimento/services/comandaService';
import { TipoOrigem } from './ComandaContext';
import { InputGrande, BotaoAcao, FeedbackInline, SeletorTipo } from './SharedComponents';
import { FeedbackConfig } from '../TerminalComponents';
import { 
  validarNumeroCartao, 
  validarNumeroMesa, 
  validarCodigoQR, 
  interpretarErroBackend 
} from './Validations';
import { useToast } from './ToastSystem';

// ============================================
// CONFIGURAÇÃO DOS TIPOS
// ============================================

const TIPOS_ACESSO = [
  { 
    id: 'cartao' as TipoOrigem, 
    label: 'CARTÃO', 
    icon: CreditCard, 
    cor: 'blue', 
    atalho: 'F5',
    placeholder: 'Número do cartão...',
    formatarInput: (v: string) => v.replace(/\D/g, '').slice(0, 3),
  },
  { 
    id: 'mesa' as TipoOrigem, 
    label: 'MESA', 
    icon: UtensilsCrossed, 
    cor: 'amber', 
    atalho: 'F6',
    placeholder: 'Número da mesa...',
    formatarInput: (v: string) => v.replace(/\D/g, '').slice(0, 3),
  },
  { 
    id: 'qrcode' as TipoOrigem, 
    label: 'QR CODE', 
    icon: QrCode, 
    cor: 'violet', 
    atalho: 'F7',
    placeholder: 'Escaneie ou digite...',
    formatarInput: (v: string) => v.toUpperCase().slice(0, 20),
  },
];

// ============================================
// COMPONENTE PRINCIPAL
// ============================================

interface AccessModeProps {
  onFeedback?: (config: FeedbackConfig) => void;
}

export function AccessMode({ onFeedback }: AccessModeProps) {
  const { user } = useAuth();
  const inputRef = useRef<HTMLInputElement>(null);
  
  const [tipoOrigem, setTipoOrigem] = useState<TipoOrigem>('cartao');
  const [valorInput, setValorInput] = useState('');
  const [loading, setLoading] = useState(false);
  const [ultimaAcao, setUltimaAcao] = useState<{ tipo: 'sucesso' | 'erro'; texto: string } | null>(null);

  // Configuração atual
  const config = TIPOS_ACESSO.find(t => t.id === tipoOrigem)!;
  const Icon = config.icon;

  // Foco automático
  useEffect(() => { 
    inputRef.current?.focus(); 
  }, [tipoOrigem]);

  // Atalhos de teclado do modo
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'F5') { e.preventDefault(); handleTrocarTipo('cartao'); }
      else if (e.key === 'F6') { e.preventDefault(); handleTrocarTipo('mesa'); }
      else if (e.key === 'F7') { e.preventDefault(); handleTrocarTipo('qrcode'); }
      else if (e.key === 'Escape') { 
        e.preventDefault(); 
        handleLimpar(); 
      }
    };
    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, []);

  // Trocar tipo de origem
  const handleTrocarTipo = (tipo: TipoOrigem) => {
    setTipoOrigem(tipo);
    setValorInput('');
    setUltimaAcao(null);
  };

  // Limpar campo
  const handleLimpar = () => {
    setValorInput('');
    setUltimaAcao(null);
    inputRef.current?.focus();
  };

  // Validar entrada antes de abrir
  const validarEntrada = (): boolean => {
    let validacao;
    
    if (tipoOrigem === 'cartao') {
      validacao = validarNumeroCartao(valorInput);
    } else if (tipoOrigem === 'mesa') {
      validacao = validarNumeroMesa(valorInput);
    } else {
      validacao = validarCodigoQR(valorInput);
    }

    if (!validacao.valido) {
      setUltimaAcao({ tipo: 'erro', texto: validacao.mensagem || 'Entrada inválida' });
      return false;
    }

    return true;
  };

  // Abrir comanda
  const handleAbrirComanda = async () => {
    if (!valorInput || loading) return;
    
    // Validar usuário
    if (!user?.id) {
      setUltimaAcao({ tipo: 'erro', texto: 'Usuário não autenticado' });
      return;
    }

    // Validar entrada
    if (!validarEntrada()) {
      inputRef.current?.focus();
      return;
    }
    
    setLoading(true);
    setUltimaAcao(null);

    try {
      let identificador = '';
      
      if (tipoOrigem === 'cartao') {
        await comandaService.abrirPorCartao(parseInt(valorInput), user.id);
        identificador = `Cartão #${valorInput.padStart(3, '0')}`;
      } else if (tipoOrigem === 'mesa') {
        await comandaService.abrirPorMesa(parseInt(valorInput), user.id);
        identificador = `Mesa ${valorInput}`;
      } else if (tipoOrigem === 'qrcode') {
        await comandaService.abrirPorQrCode(valorInput, user.id);
        identificador = `QR ${valorInput}`;
      }

      setUltimaAcao({ tipo: 'sucesso', texto: `${identificador} - ABERTA` });
      onFeedback?.({ tipo: 'sucesso', titulo: 'COMANDA ABERTA', mensagem: identificador });
      
      
      setValorInput('');
      setTimeout(() => inputRef.current?.focus(), 100);
    } catch (error: any) {
      // Interpretar erro do backend para mensagem amigável
      const erroInterpretado = interpretarErroBackend(error);
      setUltimaAcao({ 
        tipo: 'erro', 
        texto: erroInterpretado.detalhe || erroInterpretado.mensagem || 'Erro ao abrir' 
      });
      onFeedback?.({ 
        tipo: 'erro', 
        titulo: erroInterpretado.mensagem || 'ERRO', 
        mensagem: erroInterpretado.detalhe || 'Tente novamente'
      });
      setTimeout(() => inputRef.current?.focus(), 100);
    } finally {
      setLoading(false);
    }
  };

  // Atualizar input
  const handleInputChange = (value: string) => {
    setValorInput(config.formatarInput(value));
    setUltimaAcao(null);
  };

  return (
    <div className="flex-1 flex flex-col bg-gradient-to-b from-success-50 to-success-100 overflow-hidden">
      {/* Seletor de Tipo */}
      <div className="py-6 bg-white/50 border-b border-success-200 shrink-0">
        <SeletorTipo
          opcoes={TIPOS_ACESSO}
          selecionado={tipoOrigem}
          onChange={handleTrocarTipo}
        />
      </div>

      {/* Área Principal */}
      <div className="flex-1 flex items-center justify-center p-8 overflow-auto">
        <div className="w-full max-w-lg">
          {/* Ícone e Título */}
          <div className="text-center mb-8">
            <div className={`w-24 h-24 mx-auto mb-4 rounded-2xl bg-${config.cor}-100 flex items-center justify-center`}>
              <Icon className={`w-12 h-12 text-${config.cor}-500`} />
            </div>
            <h2 className={`text-2xl font-bold text-${config.cor}-700`}>{config.label}</h2>
          </div>

          {/* Input */}
          <div className="mb-6">
            <InputGrande
              value={valorInput}
              onChange={handleInputChange}
              onSubmit={handleAbrirComanda}
              placeholder={config.placeholder}
              disabled={loading}
              status={ultimaAcao?.tipo || 'normal'}
              corBorda={config.cor}
              inputRef={inputRef}
              inputMode={tipoOrigem === 'qrcode' ? 'text' : 'numeric'}
              maxLength={tipoOrigem === 'qrcode' ? 20 : 3}
            />
          </div>

          {/* Feedback Inline */}
          {ultimaAcao && (
            <div className="mb-6">
              <FeedbackInline tipo={ultimaAcao.tipo} texto={ultimaAcao.texto} />
            </div>
          )}

          {/* Botão Principal */}
          <BotaoAcao
            onClick={handleAbrirComanda}
            disabled={!valorInput}
            loading={loading}
            variante="success"
          >
            <LogIn className="w-6 h-6" />
            <span>ABRIR COMANDA</span>
            <kbd className="ml-2 px-2 py-1 text-sm bg-white/20 rounded">ENTER</kbd>
          </BotaoAcao>
        </div>
      </div>
    </div>
  );
}
