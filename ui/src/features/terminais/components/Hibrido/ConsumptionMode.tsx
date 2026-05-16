/**
 * Terminal Híbrido - Modo Consumo
 * Lançamento de produtos em comanda ativa
 */

import { useState, useRef, useEffect } from 'react';
import { 
  Search, Plus, Minus, Trash2, Lock, ShoppingCart,
  CreditCard, UtensilsCrossed, QrCode, Hash, Clock, 
  CheckCircle, X, ChevronRight, Coffee, Sandwich, Pizza,
  Salad, Cake, Beer, Wine, IceCream, Package, AlertTriangle
} from 'lucide-react';
import { useTerminal, ComandaContexto, TipoOrigemConsumo, Produto, Categoria } from './ComandaContext';
import { InputGrande, BotaoAcao, SeletorTipo, CardInfo } from './SharedComponents';
import { FeedbackConfig } from '../TerminalComponents';
import { 
  validarLancamentoProduto, 
  validarBloqueioComanda, 
  interpretarErroBackend,
  ERROS
} from './Validations';
import { useToast } from './ToastSystem';

// ============================================
// DADOS MOCK
// ============================================

const CATEGORIAS: Categoria[] = [
  { id: 1, nome: 'Bebidas', icone: 'Coffee', cor: 'amber' },
  { id: 2, nome: 'Lanches', icone: 'Sandwich', cor: 'orange' },
  { id: 3, nome: 'Pizzas', icone: 'Pizza', cor: 'red' },
  { id: 4, nome: 'Saladas', icone: 'Salad', cor: 'green' },
  { id: 5, nome: 'Sobremesas', icone: 'Cake', cor: 'pink' },
  { id: 6, nome: 'Cervejas', icone: 'Beer', cor: 'yellow' },
  { id: 7, nome: 'Vinhos', icone: 'Wine', cor: 'purple' },
  { id: 8, nome: 'Sorvetes', icone: 'IceCream', cor: 'cyan' },
];

const PRODUTOS: Produto[] = [
  { id: 1, codigo: 'BEB001', nome: 'Coca-Cola 350ml', preco: 6.00, categoriaId: 1 },
  { id: 2, codigo: 'BEB002', nome: 'Água Mineral 500ml', preco: 4.00, categoriaId: 1 },
  { id: 3, codigo: 'BEB003', nome: 'Suco Natural 300ml', preco: 8.00, categoriaId: 1 },
  { id: 4, codigo: 'BEB004', nome: 'Café Expresso', preco: 5.00, categoriaId: 1 },
  { id: 5, codigo: 'LAN001', nome: 'X-Burger', preco: 18.00, categoriaId: 2 },
  { id: 6, codigo: 'LAN002', nome: 'X-Salada', preco: 20.00, categoriaId: 2 },
  { id: 7, codigo: 'LAN003', nome: 'X-Bacon', preco: 22.00, categoriaId: 2 },
  { id: 8, codigo: 'LAN004', nome: 'Hot Dog', preco: 12.00, categoriaId: 2 },
  { id: 9, codigo: 'PIZ001', nome: 'Pizza Margherita', preco: 45.00, categoriaId: 3 },
  { id: 10, codigo: 'PIZ002', nome: 'Pizza Calabresa', preco: 48.00, categoriaId: 3 },
  { id: 11, codigo: 'PIZ003', nome: 'Pizza 4 Queijos', preco: 52.00, categoriaId: 3 },
  { id: 12, codigo: 'SAL001', nome: 'Salada Caesar', preco: 25.00, categoriaId: 4 },
  { id: 13, codigo: 'SAL002', nome: 'Salada Tropical', preco: 22.00, categoriaId: 4 },
  { id: 14, codigo: 'SOB001', nome: 'Pudim', preco: 12.00, categoriaId: 5 },
  { id: 15, codigo: 'SOB002', nome: 'Petit Gateau', preco: 18.00, categoriaId: 5 },
  { id: 16, codigo: 'CER001', nome: 'Brahma 600ml', preco: 12.00, categoriaId: 6 },
  { id: 17, codigo: 'CER002', nome: 'Heineken Long Neck', preco: 14.00, categoriaId: 6 },
  { id: 18, codigo: 'VIN001', nome: 'Vinho Tinto Taça', preco: 18.00, categoriaId: 7 },
  { id: 19, codigo: 'SOR001', nome: 'Sorvete 2 Bolas', preco: 10.00, categoriaId: 8 },
  { id: 20, codigo: 'SOR002', nome: 'Milkshake', preco: 15.00, categoriaId: 8 },
];

// ============================================
// TIPOS DE IDENTIFICAÇÃO
// ============================================

const TIPOS_IDENTIFICACAO = [
  { id: 'cartao' as TipoOrigemConsumo, label: 'Cartão', icon: CreditCard, cor: 'blue' },
  { id: 'mesa' as TipoOrigemConsumo, label: 'Mesa', icon: UtensilsCrossed, cor: 'amber' },
  { id: 'qrcode' as TipoOrigemConsumo, label: 'QR Code', icon: QrCode, cor: 'violet' },
  { id: 'numero' as TipoOrigemConsumo, label: 'Nº Comanda', icon: Hash, cor: 'gray' },
];

// ============================================
// COMPONENTE: IDENTIFICAR COMANDA
// ============================================

interface IdentificarComandaProps {
  onComandaIdentificada: (comanda: ComandaContexto) => void;
}

function IdentificarComanda({ onComandaIdentificada }: IdentificarComandaProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [tipoOrigem, setTipoOrigem] = useState<TipoOrigemConsumo>('cartao');
  const [valorInput, setValorInput] = useState('');
  const [loading, setLoading] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  useEffect(() => { inputRef.current?.focus(); }, [tipoOrigem]);

  const handleBuscar = async () => {
    if (!valorInput) return;
    setLoading(true);
    setErro(null);

    try {
      // TODO: Implementar busca real
      const comanda: ComandaContexto = {
        id: parseInt(valorInput) || 1,
        numero: parseInt(valorInput) || 1,
        tipoOrigem: tipoOrigem === 'cartao' ? 'CARTAO' : tipoOrigem === 'mesa' ? 'MESA' : 'QRCODE',
        identificador: tipoOrigem === 'cartao' ? `Cartão #${valorInput.padStart(3, '0')}` 
          : tipoOrigem === 'mesa' ? `Mesa ${valorInput}` 
          : tipoOrigem === 'qrcode' ? `QR ${valorInput}`
          : `Comanda #${valorInput}`,
        horaAbertura: new Date(Date.now() - Math.random() * 3600000),
        status: 'aberta',
      };
      onComandaIdentificada(comanda);
    } catch (error: any) {
      setErro(error.message || 'Comanda não encontrada');
    } finally {
      setLoading(false);
    }
  };

  const formatarInput = (v: string) => {
    if (tipoOrigem === 'qrcode') {
      return v.toUpperCase().replace(/[^A-Z0-9]/g, '').slice(0, 20);
    }
    return v.replace(/\D/g, '').slice(0, 10);
  };

  return (
    <div className="flex-1 flex items-center justify-center p-8 bg-primary-50">
      <div className="w-full max-w-xl">
        <CardInfo
          titulo="Identificar Comanda"
          subtitulo="Selecione o tipo e informe o identificador"
          icon={Search}
          cor="primary"
        >
          {/* Seletor de Tipo */}
          <div className="mb-6">
            <SeletorTipo
              opcoes={TIPOS_IDENTIFICACAO}
              selecionado={tipoOrigem}
              onChange={(t) => { setTipoOrigem(t); setValorInput(''); setErro(null); }}
              layout="grid"
            />
          </div>

          {/* Input */}
          <div className="mb-4">
            <InputGrande
              value={valorInput}
              onChange={(v) => setValorInput(formatarInput(v))}
              onSubmit={handleBuscar}
              placeholder="000"
              inputRef={inputRef}
              inputMode={tipoOrigem === 'qrcode' ? 'text' : 'numeric'}
              maxLength={tipoOrigem === 'qrcode' ? 20 : 10}
            />
          </div>

          {/* Erro */}
          {erro && (
            <div className="flex items-center justify-center gap-2 py-2 px-4 rounded-lg mb-4 bg-error-100 text-error-700">
              <span className="text-sm">{erro}</span>
            </div>
          )}

          {/* Botão */}
          <BotaoAcao onClick={handleBuscar} disabled={!valorInput} loading={loading} variante="primary">
            <Search className="w-5 h-5" />
            <span>BUSCAR COMANDA</span>
            <kbd className="ml-2 px-2 py-1 text-sm bg-white/20 rounded">ENTER</kbd>
          </BotaoAcao>

          <p className="text-center text-gray-400 text-sm mt-4">
            Não é possível abrir comandas neste modo
          </p>
        </CardInfo>
      </div>
    </div>
  );
}

// ============================================
// COMPONENTE: CONTEXTO DA COMANDA
// ============================================

interface ContextoComandaBarProps {
  comanda: ComandaContexto;
  onTrocar: () => void;
}

function ContextoComandaBar({ comanda, onTrocar }: ContextoComandaBarProps) {
  const [tempoAberta, setTempoAberta] = useState('');

  useEffect(() => {
    const calcularTempo = () => {
      const diff = Date.now() - comanda.horaAbertura.getTime();
      const horas = Math.floor(diff / 3600000);
      const minutos = Math.floor((diff % 3600000) / 60000);
      setTempoAberta(horas > 0 ? `${horas}h ${minutos}min` : `${minutos}min`);
    };
    calcularTempo();
    const interval = setInterval(calcularTempo, 60000);
    return () => clearInterval(interval);
  }, [comanda.horaAbertura]);

  const IconOrigem = comanda.tipoOrigem === 'CARTAO' ? CreditCard 
    : comanda.tipoOrigem === 'MESA' ? UtensilsCrossed : QrCode;

  return (
    <div className="bg-primary-600 text-white px-6 py-4 shrink-0">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-8">
          {/* Número - GRANDE e legível */}
          <div className="flex items-center gap-3">
            <div className="w-14 h-14 bg-white/20 rounded-xl flex items-center justify-center">
              <Hash className="w-7 h-7" />
            </div>
            <div>
              <p className="text-sm opacity-70 uppercase tracking-wide">Comanda</p>
              <p className="text-3xl font-bold tabular-nums">#{String(comanda.numero).padStart(4, '0')}</p>
            </div>
          </div>

          {/* Origem */}
          <div className="flex items-center gap-3 px-4 py-2 bg-white/10 rounded-xl">
            <IconOrigem className="w-6 h-6" />
            <span className="text-lg font-medium">{comanda.identificador}</span>
          </div>

          {/* Tempo */}
          <div className="flex items-center gap-3 px-4 py-2 bg-white/10 rounded-xl">
            <Clock className="w-6 h-6" />
            <span className="text-lg font-medium tabular-nums">{tempoAberta}</span>
          </div>

          {/* Status - Mais visível */}
          <div className={`flex items-center gap-2 px-4 py-2 rounded-xl text-lg font-bold ${
            comanda.status === 'aberta' ? 'bg-success-500' : 'bg-warning-500'
          }`}>
            {comanda.status === 'aberta' ? <CheckCircle className="w-5 h-5" /> : <Lock className="w-5 h-5" />}
            <span className="uppercase">{comanda.status}</span>
          </div>
        </div>

        {/* Botão Trocar - Maior */}
        <button 
          onClick={onTrocar} 
          className="flex items-center gap-2 px-5 py-3 bg-white/10 hover:bg-white/20 active:bg-white/30 rounded-xl transition-all min-h-[48px] select-none"
        >
          <X className="w-5 h-5" />
          <span className="font-medium">Trocar</span>
        </button>
      </div>
    </div>
  );
}

// ============================================
// COMPONENTE: CATEGORIAS
// ============================================

interface CategoriasListProps {
  categoriaAtiva: number;
  onChange: (id: number) => void;
}

function CategoriasList({ categoriaAtiva, onChange }: CategoriasListProps) {
  const getIcone = (nome: string) => {
    const icons: Record<string, any> = {
      Coffee, Sandwich, Pizza, Salad, Cake, Beer, Wine, IceCream,
    };
    return icons[nome] || Package;
  };

  return (
    <div className="w-48 bg-gray-100 border-r border-gray-200 overflow-y-auto shrink-0">
      {CATEGORIAS.map(cat => {
        const Icon = getIcone(cat.icone);
        const isAtiva = categoriaAtiva === cat.id;

        return (
          <button
            key={cat.id}
            onClick={() => onChange(cat.id)}
            className={`
              w-full flex items-center gap-4 px-5 py-5 text-left transition-all
              min-h-[64px] select-none
              ${isAtiva 
                ? `bg-white border-r-4 border-${cat.cor}-500 text-${cat.cor}-700 shadow-sm` 
                : 'hover:bg-gray-50 text-gray-600'
              }
            `}
          >
            <Icon className="w-6 h-6" />
            <span className="font-semibold text-base">{cat.nome}</span>
            {isAtiva && <ChevronRight className="w-5 h-5 ml-auto" />}
          </button>
        );
      })}
    </div>
  );
}

// ============================================
// COMPONENTE: GRID DE PRODUTOS
// ============================================

interface ProdutosGridProps {
  categoriaId: number;
  onAdicionarProduto: (produto: Produto) => void;
}

function ProdutosGrid({ categoriaId, onAdicionarProduto }: ProdutosGridProps) {
  const produtos = PRODUTOS.filter(p => p.categoriaId === categoriaId);

  if (produtos.length === 0) {
    return (
      <div className="flex-1 flex items-center justify-center text-gray-400">
        <p>Nenhum produto nesta categoria</p>
      </div>
    );
  }

  return (
    <div className="grid grid-cols-2 xl:grid-cols-3 gap-4 p-5 content-start">
      {produtos.map(produto => (
        <button
          key={produto.id}
          onClick={() => onAdicionarProduto(produto)}
          className="bg-white rounded-2xl p-5 border-2 border-gray-100 
                     hover:border-primary-400 hover:shadow-lg hover:scale-[1.02]
                     active:scale-[0.98]
                     transition-all duration-150 text-left
                     min-h-[140px] select-none"
        >
          <div className="w-14 h-14 bg-gray-100 rounded-xl mb-3 flex items-center justify-center">
            <Package className="w-7 h-7 text-gray-400" />
          </div>
          <p className="font-semibold text-gray-800 text-lg line-clamp-2 leading-tight">{produto.nome}</p>
          <p className="text-sm text-gray-500 mt-1">{produto.codigo}</p>
          <p className="text-2xl font-bold text-primary-600 mt-3 tabular-nums">
            R$ {produto.preco.toFixed(2)}
          </p>
        </button>
      ))}
    </div>
  );
}

// ============================================
// COMPONENTE: SIDEBAR DE ITENS
// ============================================

function ItensSidebar({ onBloquear }: { onBloquear: () => void }) {
  const { 
    itens, 
    itemSelecionadoId, 
    alterarQuantidade, 
    removerItem, 
    selecionarItem,
    totalItens,
    valorTotal,
    loading,
  } = useTerminal();


  return (
    <div className="w-96 bg-white border-l-2 border-gray-200 flex flex-col shrink-0">
      {/* Header - Maior e mais legível */}
      <div className="px-5 py-4 border-b-2 border-gray-200 bg-gray-50 shrink-0">
        <div className="flex items-center justify-between">
          <h3 className="font-bold text-xl text-gray-800">Itens Lançados</h3>
          <span className="text-lg font-semibold text-primary-600 bg-primary-100 px-3 py-1 rounded-full">
            {totalItens} item(s)
          </span>
        </div>
      </div>

      {/* Lista - Itens maiores e mais fáceis de tocar */}
      <div className="flex-1 overflow-y-auto">
        {itens.length === 0 ? (
          <div className="flex-1 flex items-center justify-center p-8 text-gray-400 text-center h-full">
            <div>
              <ShoppingCart className="w-16 h-16 mx-auto mb-3 opacity-50" />
              <p className="text-lg">Nenhum item lançado</p>
              <p className="text-sm mt-1">Selecione produtos ao lado</p>
            </div>
          </div>
        ) : (
          <div className="divide-y divide-gray-100">
            {itens.map(item => (
              <div 
                key={item.id}
                onClick={() => selecionarItem(item.id)}
                className={`p-4 cursor-pointer transition-all min-h-[80px] ${
                  itemSelecionadoId === item.id 
                    ? 'bg-primary-50 border-l-4 border-primary-500' 
                    : 'hover:bg-gray-50 border-l-4 border-transparent'
                }`}
              >
                <div className="flex items-start justify-between gap-3">
                  <div className="flex-1 min-w-0">
                    <p className="font-semibold text-gray-800 text-lg truncate">{item.nome}</p>
                    <p className="text-sm text-gray-500">{item.codigo}</p>
                  </div>
                  <button 
                    onClick={(e) => { e.stopPropagation(); removerItem(item.id); }} 
                    className="p-2 text-gray-400 hover:text-error-500 hover:bg-error-50 rounded-lg transition-colors"
                  >
                    <Trash2 className="w-5 h-5" />
                  </button>
                </div>
                <div className="flex items-center justify-between mt-3">
                  {/* Botões de quantidade maiores */}
                  <div className="flex items-center gap-2">
                    <button
                      onClick={(e) => { e.stopPropagation(); alterarQuantidade(item.id, -1); }}
                      className="w-10 h-10 flex items-center justify-center rounded-xl bg-gray-100 hover:bg-gray-200 text-xl font-bold active:scale-90 transition-all"
                    >
                      ?
                    </button>
                    <span className="w-12 text-center font-bold text-2xl tabular-nums">{item.quantidade}</span>
                    <button
                      onClick={(e) => { e.stopPropagation(); alterarQuantidade(item.id, 1); }}
                      className="w-10 h-10 flex items-center justify-center rounded-xl bg-success-100 hover:bg-success-200 text-xl font-bold text-success-700 active:scale-90 transition-all"
                    >
                      +
                    </button>
                  </div>
                  <p className="font-bold text-xl text-gray-800 tabular-nums">
                    R$ {(item.preco * item.quantidade).toFixed(2)}
                  </p>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Footer - Total maior e botão mais proeminente */}
      <div className="border-t-2 border-gray-200 p-5 bg-gray-50 shrink-0">
        <div className="flex items-center justify-between mb-5">
          <span className="text-lg text-gray-600 font-semibold">SUBTOTAL</span>
          <span className="text-3xl font-bold text-gray-800 tabular-nums">
            R$ {valorTotal.toFixed(2)}
          </span>
        </div>

        <button
          onClick={onBloquear}
          disabled={itens.length === 0 || loading}
          className="w-full min-h-[64px] py-4 bg-warning-500 text-white rounded-2xl font-bold text-xl
                     hover:bg-warning-600 active:scale-[0.98] transition-all disabled:opacity-50 disabled:active:scale-100
                     flex items-center justify-center gap-3 select-none"
        >
          <Lock className="w-6 h-6" />
          <span>BLOQUEAR COMANDA</span>
          <kbd className="ml-2 px-3 py-1 text-sm bg-white/20 rounded-lg">Ctrl+B</kbd>
        </button>
      </div>
    </div>
  );
}

// ============================================
// COMPONENTE PRINCIPAL
// ============================================

interface ConsumptionModeProps {
  onFeedback?: (config: FeedbackConfig) => void;
}

export function ConsumptionMode({ onFeedback }: ConsumptionModeProps) {
  const { comanda, setComanda, adicionarItem, itens, limparItens, setLoading } = useTerminal();
  const [categoriaAtiva, setCategoriaAtiva] = useState(CATEGORIAS[0].id);

  // Adicionar produto com validação
  const handleAdicionarProduto = (produto: Produto) => {
    // Validar se pode lançar
    const validacao = validarLancamentoProduto(comanda);
    
    if (!validacao.valido) {
      onFeedback?.({
        tipo: 'alerta',
        titulo: validacao.mensagem || 'Não permitido',
        mensagem: validacao.detalhe || 'Operação não permitida',
      });
      return;
    }

    // Adicionar item
    adicionarItem(produto);
  };

  const handleTrocarComanda = () => {
    if (itens.length > 0) {
      if (!window.confirm('Existem itens não lançados. Deseja realmente trocar de comanda?')) {
        return;
      }
    }
    limparItens();
    setComanda(null);
  };

  const handleBloquear = async () => {
    // Validar se pode bloquear
    const validacao = validarBloqueioComanda(comanda, itens);
    
    if (!validacao.valido) {
      onFeedback?.({
        tipo: 'alerta',
        titulo: validacao.mensagem || 'Não permitido',
        mensagem: validacao.detalhe || 'Operação não permitida',
      });
      return;
    }

    setLoading(true);
    try {
      await new Promise(resolve => setTimeout(resolve, 1000));

      const valorTotal = itens.reduce((acc, i) => acc + i.preco * i.quantidade, 0);

      onFeedback?.({
        tipo: 'sucesso',
        titulo: 'COMANDA BLOQUEADA',
        mensagem: `${itens.length} item(s) | Total: R$ ${valorTotal.toFixed(2)}`,
        detalhes: comanda!.identificador,
      });

      limparItens();
      setComanda(null);
    } catch (error: any) {
      const erroInterpretado = interpretarErroBackend(error);
      onFeedback?.({ 
        tipo: 'erro', 
        titulo: erroInterpretado.mensagem || 'ERRO', 
        mensagem: erroInterpretado.detalhe || 'Tente novamente'
      });
    } finally {
      setLoading(false);
    }
  };

  // Se não tem comanda, mostrar tela de identificação
  if (!comanda) {
    return <IdentificarComanda onComandaIdentificada={setComanda} />;
  }

  return (
    <div className="flex-1 flex flex-col bg-gray-100 overflow-hidden">
      {/* Barra de Contexto */}
      <ContextoComandaBar comanda={comanda} onTrocar={handleTrocarComanda} />

      {/* Área Principal */}
      <div className="flex-1 flex overflow-hidden">
        {/* Categorias */}
        <CategoriasList categoriaAtiva={categoriaAtiva} onChange={setCategoriaAtiva} />

        {/* Produtos */}
        <div className="flex-1 bg-gray-50 overflow-y-auto">
          <ProdutosGrid categoriaId={categoriaAtiva} onAdicionarProduto={handleAdicionarProduto} />
        </div>

        {/* Sidebar de Itens */}
        <ItensSidebar onBloquear={handleBloquear} />
      </div>
    </div>
  );
}
