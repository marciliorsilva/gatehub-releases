/**
 * Tela: Acessos do Estabelecimento
 * Gerenciamento de Cartões, Mesas e QR Codes
 */

import { useState, useEffect } from 'react';
import { CreditCard, UtensilsCrossed, QrCode, Plus, Download, RefreshCw, Trash2 } from 'lucide-react';
import { 
  Tabs, SearchInput, Button, DataTable, StatusBadge, Modal, 
  FormField, Input, Select, ConfirmDialog, AlertMessage, OrigemIcon, StatsCard
} from './AdminComponents';
import type { 
  CartaoFisico, Mesa, QrCode as QrCodeType, TabAcessos,
  CartaoFisicoForm, MesaForm, QrCodeForm
} from '../types/admin.types';
import { cartaoService, mesaService, qrCodeService } from '../services/admin.service';
import { useAuth } from '../../../app/contexts/AuthContext';

// ============================================
// COMPONENTE PRINCIPAL
// ============================================

export function AcessosEstabelecimentoContent() {
  const [activeTab, setActiveTab] = useState<TabAcessos>('cartoes');
  const [loading, setLoading] = useState(false);
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  // Contadores para badges
  const [counts, setCounts] = useState({
    cartoes: 0,
    mesas: 0,
    qrcodes: 0,
  });

  // Carregar contagens de todas as abas ao montar o componente
  useEffect(() => {
    loadAllCounts();
  }, []);

  const loadAllCounts = async () => {
    try {
      const cartoes = await cartaoService.listar();
      setCounts(prev => ({ ...prev, cartoes: cartoes.filter(cartao => cartao.ativo).length }));
    } catch (error) {
      console.error('[AcessosEstabelecimentoContent] Erro ao carregar contagens:', error);
    }
  };

  const tabs = [
    { 
      id: 'cartoes' as TabAcessos, 
      label: 'Cartões Físicos',
      icon: <CreditCard className="w-4 h-4" />,
      count: counts.cartoes 
    },
    // Mesa e QR Code - desativados temporariamente (implementar em versao futura)
    // { 
    //   id: 'mesas' as TabAcessos, 
    //   label: 'Mesas', 
    //   icon: <UtensilsCrossed className="w-4 h-4" />,
    //   count: counts.mesas 
    // },
    // { 
    //   id: 'qrcodes' as TabAcessos, 
    //   label: 'QR Codes', 
    //   icon: <QrCode className="w-4 h-4" />,
    //   count: counts.qrcodes 
    // },
  ];

  // Callback para atualizar contadores
  const handleCountUpdate = (tab: TabAcessos, count: number) => {
    setCounts(prev => ({ ...prev, [tab]: count }));
  };

  return (
    <div className="h-full flex flex-col">
      {/* Header */}
      <div className="px-6 py-4 border-b border-gray-200 bg-white">
        <h1 className="text-xl font-bold text-gray-800">Acessos do Estabelecimento</h1>
        <p className="text-sm text-gray-500">Gerencie cartões para comandas</p>
      </div>

      {/* Mensagem de Feedback */}
      {message && (
        <div className="px-6 pt-4">
          <AlertMessage 
            type={message.type} 
            message={message.text}
            onClose={() => setMessage(null)}
          />
        </div>
      )}

      {/* Tabs */}
      <div className="px-6 pt-4 bg-white">
        <Tabs tabs={tabs} activeTab={activeTab} onChange={(id) => setActiveTab(id as TabAcessos)} />
      </div>

      {/* Content */}
      <div className="flex-1 overflow-auto p-6 bg-gray-50">
        {activeTab === 'cartoes' && (
          <TabCartoes 
            onMessage={setMessage} 
            onCountUpdate={(count) => handleCountUpdate('cartoes', count)}
          />
        )}
        {/* Mesa e QR Code - desativados temporariamente */}
        {/* {activeTab === 'mesas' && (
          <TabMesas 
            onMessage={setMessage}
            onCountUpdate={(count) => handleCountUpdate('mesas', count)}
          />
        )}
        {activeTab === 'qrcodes' && (
          <TabQrCodes 
            onMessage={setMessage}
            onCountUpdate={(count) => handleCountUpdate('qrcodes', count)}
          />
        )} */}
      </div>
    </div>
  );
}

// ============================================
// TAB: CARTÕES FÍSICOS
// ============================================

interface TabProps {
  onMessage: (msg: { type: 'success' | 'error'; text: string } | null) => void;
  onCountUpdate: (count: number) => void;
}

function TabCartoes({ onMessage, onCountUpdate }: TabProps) {
  const { isAdminMaster } = useAuth();
  const [cartoes, setCartoes] = useState<CartaoFisico[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [showLoteModal, setShowLoteModal] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [deleteDialog, setDeleteDialog] = useState<
    | { type: 'single'; cartao: CartaoFisico }
    | { type: 'all' }
    | null
  >(null);

  // Form state
  const [form, setForm] = useState<CartaoFisicoForm>({ numeroCartao: 0, descricao: '' });
  const [loteForm, setLoteForm] = useState({ inicio: '', fim: '' });

  useEffect(() => {
    loadCartoes();
  }, []);

  const loadCartoes = async () => {
    setLoading(true);
    try {
      const data = await cartaoService.listar();
      setCartoes(data);
      onCountUpdate(data.length);
    } catch (error: any) {
      console.error('[TabCartoes] Erro ao carregar:', error);
      onMessage({ type: 'error', text: error.message || 'Erro ao carregar cartões' });
    } finally {
      setLoading(false);
    }
  };

  const filteredCartoes = cartoes.filter(c => 
    String(c.numeroCartao).includes(search) || 
    (c.descricao && c.descricao.toLowerCase().includes(search.toLowerCase()))
  );

  const canCreateMoreCartoes = (additionalCount: number) => {
    if (isAdminMaster) {
      return true;
    }

    const ativosEmOperacao = cartoes.filter(c => c.ativo).length;
    return ativosEmOperacao + additionalCount <= 150;
  };

  const handleCreate = async () => {
    if (!canCreateMoreCartoes(1)) {
      onMessage({
        type: 'error',
        text: 'O usuário admin pode manter no máximo 150 cartões físicos ativos. Entre em contato com o suporte para ampliar esse limite.',
      });
      return;
    }

    try {
      await cartaoService.criar(form);
      onMessage({ type: 'success', text: `Cartão #${String(form.numeroCartao).padStart(3, '0')} criado com sucesso` });
      setShowCreateModal(false);
      setForm({ numeroCartao: 0, descricao: '' });
      loadCartoes();
    } catch (error: any) {
      onMessage({ type: 'error', text: error.message || 'Erro ao criar cartão' });
    }
  };

  const handleCreateLote = async () => {
    const inicio = parseInt(loteForm.inicio);
    const fim = parseInt(loteForm.fim);
    const totalSolicitado = Number.isNaN(inicio) || Number.isNaN(fim) ? 0 : Math.max(0, fim - inicio + 1);

    if (!canCreateMoreCartoes(totalSolicitado)) {
      onMessage({
        type: 'error',
        text: 'O usuário admin pode manter no máximo 150 cartões físicos ativos. Reduza o lote ou entre em contato com o suporte para ampliar esse limite.',
      });
      return;
    }

    try {
      const resultado = await cartaoService.criarLote({ inicio, fim });
      onMessage({ type: 'success', text: `${resultado.total} cartões criados com sucesso` });
      setShowLoteModal(false);
      setLoteForm({ inicio: '', fim: '' });
      loadCartoes();
    } catch (error: any) {
      onMessage({ type: 'error', text: error.message || 'Erro ao criar cartões em lote' });
    }
  };

  const confirmDeleteCartao = async (cartao: CartaoFisico) => {
    const numero = String(cartao.numeroCartao).padStart(3, '0');
    try {
      setDeleting(true);
      await cartaoService.deletar(cartao.id);
      onMessage({ type: 'success', text: `Cartão #${numero} excluído sem apagar histórico/métricas` });
      setDeleteDialog(null);
      loadCartoes();
    } catch (error: any) {
      onMessage({ type: 'error', text: error.message || 'Erro ao excluir cartão' });
    } finally {
      setDeleting(false);
    }
  };

  const confirmDeleteAllCartoes = async () => {
    if (cartoes.length === 0) return;

    try {
      setDeleting(true);
      const result = await cartaoService.deletarTodos();
      onMessage({ type: 'success', text: `${result.total} cartões excluídos sem apagar histórico/métricas` });
      setDeleteDialog(null);
      loadCartoes();
    } catch (error: any) {
      onMessage({ type: 'error', text: error.message || 'Erro ao excluir todos os cartões' });
    } finally {
      setDeleting(false);
    }
  };

  const columns = [
    {
      key: 'numeroCartao',
      header: 'Número',
      width: 'w-24',
      render: (item: CartaoFisico) => (
        <div className="flex items-center gap-2">
          <OrigemIcon tipo="CARTAO" size="sm" />
          <span className="font-mono font-semibold">
            #{String(item.numeroCartao).padStart(3, '0')}
          </span>
        </div>
      ),
    },
    // Coluna de codigo de barras oculta
    // {
    //   key: 'codigoBarras',
    //   header: 'Codigo de Barras',
    //   render: (item: CartaoFisico) => (
    //     <span className="font-mono text-gray-600">{item.codigoBarras}</span>
    //   ),
    // },
    {
      key: 'status',
      header: 'Status',
      render: (item: CartaoFisico) => {
        if (item.emUso) {
          return <StatusBadge label="Em Uso" variant="warning" />;
        }
        if (!item.disponivel) {
          return <StatusBadge label="Indisponível" variant="error" />;
        }
        return <StatusBadge label="Disponível" variant="success" />;
      },
    },
    {
      key: 'descricao',
      header: 'Descrição',
      render: (item: CartaoFisico) => (
        <span className="text-gray-500">{item.descricao || '-'}</span>
      ),
    },
    {
      key: 'acoes',
      header: 'Ações',
      width: 'w-32',
      render: (item: CartaoFisico) => (
        <div className="flex items-center gap-2">
          <Button
            variant="ghost"
            size="sm"
            onClick={() => setDeleteDialog({ type: 'single', cartao: item })}
            disabled={item.emUso || deleting}
            icon={<Trash2 className="w-4 h-4" />}
          >
            Excluir
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      {/* Toolbar */}
      <div className="flex items-center justify-between gap-4">
        <SearchInput 
          value={search} 
          onChange={setSearch} 
          placeholder="Buscar por número ou descrição..."
          className="w-80"
        />
        <div className="flex items-center gap-2">
          <Button variant="secondary" onClick={loadCartoes} icon={<RefreshCw className="w-4 h-4" />}>
            Atualizar
          </Button>
          <Button
            variant="secondary"
            onClick={() => setDeleteDialog({ type: 'all' })}
            disabled={deleting || cartoes.length === 0}
            icon={<Trash2 className="w-4 h-4" />}
          >
            Excluir todos
          </Button>
          <Button variant="secondary" onClick={() => setShowLoteModal(true)} icon={<Plus className="w-4 h-4" />}>
            Criar em Lote
          </Button>
          <Button onClick={() => setShowCreateModal(true)} icon={<Plus className="w-4 h-4" />}>
            Novo cartão
          </Button>
        </div>
      </div>

      {/* Stats */}
      <div className="grid grid-cols-3 gap-4">
        <StatsCard
          title="Cartões em operação"
          value={cartoes.length}
          icon={<CreditCard className="w-6 h-6 text-primary-600" />}
          iconBg="bg-primary-50"
        />
        <StatsCard
          title="Livres para uso"
          value={cartoes.filter(c => c.disponivel && !c.emUso).length}
          icon={<CreditCard className="w-6 h-6 text-success-600" />}
          iconBg="bg-success-50"
        />
        <StatsCard
          title="Em Uso"
          value={cartoes.filter(c => c.emUso).length}
          icon={<CreditCard className="w-6 h-6 text-warning-600" />}
          iconBg="bg-warning-50"
        />
      </div>

      <div className="rounded-lg border border-primary-100 bg-primary-50/60 px-4 py-3 text-sm text-gray-600">
        <span className="font-medium text-gray-800">Observação:</span>{' '}
        cartões excluídos deixam de aparecer na operação. O histórico de uso permanece preservado para o dashboard.
      </div>

      {/* Table */}
      <div className="bg-white rounded-lg border border-gray-200 shadow-sm overflow-hidden">
        <DataTable
          data={filteredCartoes}
          columns={columns}
          keyField="id"
          loading={loading}
          emptyMessage="Nenhum cartão cadastrado"
          emptyIcon={<CreditCard className="w-12 h-12 text-gray-300" />}
        />
      </div>

      {/* Modal Criar Individual */}
      <Modal
        isOpen={showCreateModal}
        onClose={() => setShowCreateModal(false)}
        title="Novo cartão"
        footer={
          <>
            <Button variant="secondary" onClick={() => setShowCreateModal(false)}>Cancelar</Button>
            <Button onClick={handleCreate}>Criar cartão</Button>
          </>
        }
      >
        <div className="space-y-4">
          <FormField label="Número do cartão" required>
            <Input
              type="number"
              min={0}
              max={999}
              value={form.numeroCartao}
              onChange={(e) => setForm({ ...form, numeroCartao: parseInt(e.target.value) || 0 })}
              placeholder="001"
            />
          </FormField>
          <FormField label="Descrição">
            <Input
              value={form.descricao || ''}
              onChange={(e) => setForm({ ...form, descricao: e.target.value })}
              placeholder="Ex: Cartão azul"
            />
          </FormField>
        </div>
      </Modal>

      {/* Modal Criar Lote */}
      <Modal
        isOpen={showLoteModal}
        onClose={() => setShowLoteModal(false)}
        title="Criar cartões em lote"
        footer={
          <>
            <Button variant="secondary" onClick={() => setShowLoteModal(false)}>Cancelar</Button>
            <Button onClick={handleCreateLote}>Criar lote</Button>
          </>
        }
      >
        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-4">
            <FormField label="De" required>
              <Input
                type="number"
                min={0}
                max={999}
                value={loteForm.inicio}
                onChange={(e) => setLoteForm({ ...loteForm, inicio: e.target.value })}
                placeholder="001"
              />
            </FormField>
            <FormField label="Até" required>
              <Input
                type="number"
                min={0}
                max={999}
                value={loteForm.fim}
                onChange={(e) => setLoteForm({ ...loteForm, fim: e.target.value })}
                placeholder="100"
              />
            </FormField>
          </div>
          <p className="text-sm text-gray-500">
            Serão criados {Math.max(0, (parseInt(loteForm.fim) || 0) - (parseInt(loteForm.inicio) || 0) + 1)} cartões
          </p>
        </div>
      </Modal>

      <ConfirmDialog
        isOpen={deleteDialog !== null}
        onClose={() => !deleting && setDeleteDialog(null)}
        onConfirm={() => {
          if (!deleteDialog) return;
          if (deleteDialog.type === 'single') {
            confirmDeleteCartao(deleteDialog.cartao);
            return;
          }
          confirmDeleteAllCartoes();
        }}
        title={deleteDialog?.type === 'all' ? 'Excluir todos os cartões?' : 'Excluir cartão?'}
        message={
          deleteDialog?.type === 'all'
            ? 'Os cartões sairão da operação, mas o histórico e as métricas do dashboard serão preservados. Cartões em uso precisam ser liberados antes.'
            : `O cartão #${String(deleteDialog?.cartao.numeroCartao ?? 0).padStart(3, '0')} sairá da operação, mas o histórico e as métricas do dashboard serão preservados.`
        }
        confirmLabel={deleteDialog?.type === 'all' ? 'Excluir todos' : 'Excluir cartão'}
        cancelLabel="Cancelar"
        variant="warning"
        loading={deleting}
      />
    </div>
  );
}

// ============================================
// TAB: MESAS
// ============================================

interface MesaFormState {
  numeroMesa: number;
  identificador: string;
  setor: string;
  capacidade: number;
  descricao: string;
}

function TabMesas({ onMessage, onCountUpdate }: TabProps) {
  const [mesas, setMesas] = useState<Mesa[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [creating, setCreating] = useState(false);
  const [form, setForm] = useState<MesaFormState>({
    numeroMesa: 1,
    identificador: '',
    setor: '',
    capacidade: 4,
    descricao: ''
  });

  useEffect(() => {
    loadMesas();
  }, []);

  const loadMesas = async () => {
    setLoading(true);
    try {
      const data = await mesaService.listar();
      setMesas(data);
      onCountUpdate(data.length);
    } catch (error: any) {
      console.error('[TabMesas] Erro ao carregar:', error);
      onMessage({ type: 'error', text: error.message || 'Erro ao carregar mesas' });
    } finally {
      setLoading(false);
    }
  };

  const handleCreate = async () => {
    if (form.numeroMesa <= 0) {
      onMessage({ type: 'error', text: 'Numero da mesa deve ser maior que zero' });
      return;
    }

    setCreating(true);
    try {
      await mesaService.criar({
        numeroMesa: form.numeroMesa,
        identificador: form.identificador || `Mesa ${form.numeroMesa}`,
        setor: form.setor || undefined,
        capacidade: form.capacidade,
        descricao: form.descricao || undefined
      });
      onMessage({ type: 'success', text: `Mesa #${form.numeroMesa} criada com sucesso` });
      setShowCreateModal(false);
      setForm({ numeroMesa: mesas.length + 2, identificador: '', setor: '', capacidade: 4, descricao: '' });
      loadMesas();
    } catch (error: any) {
      onMessage({ type: 'error', text: error.message || 'Erro ao criar mesa' });
    } finally {
      setCreating(false);
    }
  };

  const handleToggleAtiva = async (mesa: Mesa) => {
    try {
      await mesaService.alternarStatus(mesa.id);
      onMessage({ type: 'success', text: `Mesa ${mesa.ativa ? 'desativada' : 'ativada'} com sucesso` });
      loadMesas();
    } catch (error: any) {
      onMessage({ type: 'error', text: error.message || 'Erro ao alterar status' });
    }
  };

  const filteredMesas = mesas.filter(m => 
    String(m.numeroMesa).includes(search) || 
    m.identificador.toLowerCase().includes(search.toLowerCase()) ||
    m.setor?.toLowerCase().includes(search.toLowerCase())
  );

  const columns = [
    {
      key: 'numeroMesa',
      header: 'Mesa',
      width: 'w-24',
      render: (item: Mesa) => (
        <div className="flex items-center gap-2">
          <OrigemIcon tipo="MESA" size="sm" />
          <span className="font-semibold">{item.numeroMesa}</span>
        </div>
      ),
    },
    {
      key: 'identificador',
      header: 'Identificador',
    },
    {
      key: 'setor',
      header: 'Setor',
      render: (item: Mesa) => (
        <span className="text-gray-600">{item.setor || '-'}</span>
      ),
    },
    {
      key: 'capacidade',
      header: 'Capacidade',
      render: (item: Mesa) => (
        <span>{item.capacidade} lugares</span>
      ),
    },
    {
      key: 'status',
      header: 'Status',
      render: (item: Mesa) => {
        if (item.emUso) return <StatusBadge label="Ocupada" variant="warning" />;
        if (item.reservada) return <StatusBadge label="Reservada" variant="info" />;
        if (!item.ativa) return <StatusBadge label="Manutencao" variant="error" />;
        return <StatusBadge label="Livre" variant="success" />;
      },
    },
    {
      key: 'acoes',
      header: 'Acoes',
      width: 'w-32',
      render: (item: Mesa) => (
        <Button 
          variant="ghost" 
          size="sm"
          onClick={() => handleToggleAtiva(item)}
          disabled={item.emUso}
        >
          {item.ativa ? 'Desativar' : 'Ativar'}
        </Button>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      {/* Toolbar */}
      <div className="flex items-center justify-between gap-4">
        <SearchInput 
          value={search} 
          onChange={setSearch} 
          placeholder="Buscar por numero, identificador ou setor..."
          className="w-80"
        />
        <div className="flex items-center gap-2">
          <Button variant="secondary" onClick={loadMesas} icon={<RefreshCw className="w-4 h-4" />}>
            Atualizar
          </Button>
          <Button onClick={() => {
            setForm({ numeroMesa: mesas.length + 1, identificador: '', setor: '', capacidade: 4, descricao: '' });
            setShowCreateModal(true);
          }} icon={<Plus className="w-4 h-4" />}>
            Nova Mesa
          </Button>
        </div>
      </div>

      {/* Stats */}
      <div className="grid grid-cols-4 gap-4">
        <StatsCard
          title="Total de Mesas"
          value={mesas.length}
          icon={<UtensilsCrossed className="w-6 h-6 text-primary-600" />}
          iconBg="bg-primary-50"
        />
        <StatsCard
          title="Livres"
          value={mesas.filter(m => m.ativa && !m.emUso && !m.reservada).length}
          icon={<UtensilsCrossed className="w-6 h-6 text-success-600" />}
          iconBg="bg-success-50"
        />
        <StatsCard
          title="Ocupadas"
          value={mesas.filter(m => m.emUso).length}
          icon={<UtensilsCrossed className="w-6 h-6 text-warning-600" />}
          iconBg="bg-warning-50"
        />
        <StatsCard
          title="Reservadas"
          value={mesas.filter(m => m.reservada).length}
          icon={<UtensilsCrossed className="w-6 h-6 text-blue-600" />}
          iconBg="bg-blue-50"
        />
      </div>

      {/* Table */}
      <div className="bg-white rounded-lg border border-gray-200 shadow-sm overflow-hidden">
        <DataTable
          data={filteredMesas}
          columns={columns}
          keyField="id"
          loading={loading}
          emptyMessage="Nenhuma mesa cadastrada"
          emptyIcon={<UtensilsCrossed className="w-12 h-12 text-gray-300" />}
        />
      </div>

      {/* Modal Criar Mesa */}
      <Modal
        isOpen={showCreateModal}
        onClose={() => setShowCreateModal(false)}
        title="Nova Mesa"
        footer={
          <>
            <Button variant="secondary" onClick={() => setShowCreateModal(false)}>Cancelar</Button>
            <Button onClick={handleCreate} loading={creating}>Criar Mesa</Button>
          </>
        }
      >
        <div className="space-y-4">
          <FormField label="Numero da Mesa" required>
            <Input
              type="number"
              min={1}
              value={form.numeroMesa}
              onChange={(e) => setForm({ ...form, numeroMesa: parseInt(e.target.value) || 1 })}
              placeholder="1"
            />
          </FormField>
          <FormField label="Identificador">
            <Input
              value={form.identificador}
              onChange={(e) => setForm({ ...form, identificador: e.target.value })}
              placeholder="Ex: Mesa 1, Varanda 1, etc."
            />
            <p className="text-xs text-gray-500 mt-1">Se vazio, sera usado "Mesa X"</p>
          </FormField>
          <FormField label="Setor">
            <Input
              value={form.setor}
              onChange={(e) => setForm({ ...form, setor: e.target.value })}
              placeholder="Ex: Salao, Varanda, VIP"
            />
          </FormField>
          <FormField label="Capacidade">
            <Input
              type="number"
              min={1}
              max={50}
              value={form.capacidade}
              onChange={(e) => setForm({ ...form, capacidade: parseInt(e.target.value) || 4 })}
              placeholder="4"
            />
          </FormField>
          <FormField label="Descricao">
            <Input
              value={form.descricao}
              onChange={(e) => setForm({ ...form, descricao: e.target.value })}
              placeholder="Observacoes sobre a mesa"
            />
          </FormField>
        </div>
      </Modal>
    </div>
  );
}

// ============================================
// TAB: QR CODES
// ============================================

interface QrCodeFormState {
  tipo: number; // 1 = MESA, 2 = AVULSO
  mesaId: number | null;
  descricao: string;
  usoUnico: boolean;
}

function TabQrCodes({ onMessage, onCountUpdate }: TabProps) {
  const [qrCodes, setQrCodes] = useState<QrCodeType[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [showGenerateModal, setShowGenerateModal] = useState(false);
  const [showLoteModal, setShowLoteModal] = useState(false);
  const [creating, setCreating] = useState(false);
  const [form, setForm] = useState<QrCodeFormState>({
    tipo: 2,
    mesaId: null,
    descricao: '',
    usoUnico: false
  });
  const [loteForm, setLoteForm] = useState({ quantidade: 5, prefixoDescricao: '' });

  useEffect(() => {
    loadQrCodes();
  }, []);

  const loadQrCodes = async () => {
    setLoading(true);
    try {
      const data = await qrCodeService.listar();
      setQrCodes(data);
      onCountUpdate(data.length);
    } catch (error: any) {
      console.error('[TabQrCodes] Erro ao carregar:', error);
      onMessage({ type: 'error', text: error.message || 'Erro ao carregar QR Codes' });
    } finally {
      setLoading(false);
    }
  };

  const handleCreate = async () => {
    setCreating(true);
    try {
      await qrCodeService.criar({
        tipo: form.tipo,
        mesaId: form.mesaId || undefined,
        descricao: form.descricao || undefined,
        usoUnico: form.usoUnico
      });
      onMessage({ type: 'success', text: 'QR Code criado com sucesso' });
      setShowGenerateModal(false);
      setForm({ tipo: 2, mesaId: null, descricao: '', usoUnico: false });
      loadQrCodes();
    } catch (error: any) {
      onMessage({ type: 'error', text: error.message || 'Erro ao criar QR Code' });
    } finally {
      setCreating(false);
    }
  };

  const handleCreateLote = async () => {
    if (loteForm.quantidade <= 0 || loteForm.quantidade > 50) {
      onMessage({ type: 'error', text: 'Quantidade deve ser entre 1 e 50' });
      return;
    }

    setCreating(true);
    try {
      const resultado = await qrCodeService.criarLote({
        quantidade: loteForm.quantidade,
        tipo: 2, // Avulso
        prefixoDescricao: loteForm.prefixoDescricao || undefined
      });
      onMessage({ type: 'success', text: `${resultado.total} QR Codes criados com sucesso` });
      setShowLoteModal(false);
      setLoteForm({ quantidade: 5, prefixoDescricao: '' });
      loadQrCodes();
    } catch (error: any) {
      onMessage({ type: 'error', text: error.message || 'Erro ao criar QR Codes em lote' });
    } finally {
      setCreating(false);
    }
  };

  const handleToggleAtivo = async (qrCode: QrCodeType) => {
    try {
      await qrCodeService.alternarStatus(qrCode.id);
      onMessage({ type: 'success', text: `QR Code ${qrCode.ativo ? 'desativado' : 'ativado'} com sucesso` });
      loadQrCodes();
    } catch (error: any) {
      onMessage({ type: 'error', text: error.message || 'Erro ao alterar status' });
    }
  };

  const filteredQrCodes = qrCodes.filter(q => 
    q.codigoUnico.toLowerCase().includes(search.toLowerCase()) ||
    (q.descricao && q.descricao.toLowerCase().includes(search.toLowerCase()))
  );

  const columns = [
    {
      key: 'codigoUnico',
      header: 'Codigo',
      render: (item: QrCodeType) => (
        <div className="flex items-center gap-2">
          <OrigemIcon tipo="QRCODE" size="sm" />
          <span className="font-mono text-sm">{item.codigoUnico}</span>
        </div>
      ),
    },
    {
      key: 'tipo',
      header: 'Tipo',
      render: (item: QrCodeType) => (
        <StatusBadge 
          label={item.tipo === 1 ? 'Mesa' : 'Avulso'} 
          variant={item.tipo === 1 ? 'info' : 'neutral'} 
        />
      ),
    },
    {
      key: 'descricao',
      header: 'Descricao',
      render: (item: QrCodeType) => (
        <span className="text-gray-600">{item.descricao || '-'}</span>
      ),
    },
    {
      key: 'totalEscaneamentos',
      header: 'Escaneamentos',
      render: (item: QrCodeType) => (
        <span className="font-medium">{item.totalEscaneamentos || 0}</span>
      ),
    },
    {
      key: 'status',
      header: 'Status',
      render: (item: QrCodeType) => {
        if (item.emUso) return <StatusBadge label="Em Uso" variant="warning" />;
        if (!item.ativo) return <StatusBadge label="Desativado" variant="error" />;
        return <StatusBadge label="Ativo" variant="success" />;
      },
    },
    {
      key: 'acoes',
      header: 'Acoes',
      width: 'w-32',
      render: (item: QrCodeType) => (
        <Button 
          variant="ghost" 
          size="sm"
          onClick={() => handleToggleAtivo(item)}
          disabled={item.emUso}
        >
          {item.ativo ? 'Desativar' : 'Ativar'}
        </Button>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      {/* Toolbar */}
      <div className="flex items-center justify-between gap-4">
        <SearchInput 
          value={search} 
          onChange={setSearch} 
          placeholder="Buscar por codigo ou descricao..."
          className="w-80"
        />
        <div className="flex items-center gap-2">
          <Button variant="secondary" onClick={loadQrCodes} icon={<RefreshCw className="w-4 h-4" />}>
            Atualizar
          </Button>
          <Button variant="secondary" onClick={() => setShowLoteModal(true)} icon={<Plus className="w-4 h-4" />}>
            Gerar em Lote
          </Button>
          <Button onClick={() => setShowGenerateModal(true)} icon={<Plus className="w-4 h-4" />}>
            Novo QR Code
          </Button>
        </div>
      </div>

      {/* Stats */}
      <div className="grid grid-cols-4 gap-4">
        <StatsCard
          title="Total de QR Codes"
          value={qrCodes.length}
          icon={<QrCode className="w-6 h-6 text-primary-600" />}
          iconBg="bg-primary-50"
        />
        <StatsCard
          title="Vinculados a Mesa"
          value={qrCodes.filter(q => q.tipo === 1).length}
          icon={<QrCode className="w-6 h-6 text-blue-600" />}
          iconBg="bg-blue-50"
        />
        <StatsCard
          title="Avulsos"
          value={qrCodes.filter(q => q.tipo === 2 || q.tipo !== 1).length}
          icon={<QrCode className="w-6 h-6 text-violet-600" />}
          iconBg="bg-violet-50"
        />
        <StatsCard
          title="Ativos"
          value={qrCodes.filter(q => q.ativo).length}
          icon={<QrCode className="w-6 h-6 text-success-600" />}
          iconBg="bg-success-50"
        />
      </div>

      {/* Table */}
      <div className="bg-white rounded-lg border border-gray-200 shadow-sm overflow-hidden">
        <DataTable
          data={filteredQrCodes}
          columns={columns}
          keyField="id"
          loading={loading}
          emptyMessage="Nenhum QR Code cadastrado"
          emptyIcon={<QrCode className="w-12 h-12 text-gray-300" />}
        />
      </div>

      {/* Modal Criar QR Code */}
      <Modal
        isOpen={showGenerateModal}
        onClose={() => setShowGenerateModal(false)}
        title="Novo QR Code"
        footer={
          <>
            <Button variant="secondary" onClick={() => setShowGenerateModal(false)}>Cancelar</Button>
            <Button onClick={handleCreate} loading={creating}>Criar QR Code</Button>
          </>
        }
      >
        <div className="space-y-4">
          <FormField label="Tipo">
            <Select
              value={String(form.tipo)}
              onChange={(e) => setForm({ ...form, tipo: parseInt(e.target.value) })}
              options={[
                { value: '2', label: 'Avulso' },
                { value: '1', label: 'Vinculado a Mesa' }
              ]}
            />
          </FormField>
          <FormField label="Descricao">
            <Input
              value={form.descricao}
              onChange={(e) => setForm({ ...form, descricao: e.target.value })}
              placeholder="Ex: QR Code entrada principal"
            />
          </FormField>
          <div className="flex items-center gap-2">
            <input
              type="checkbox"
              id="usoUnico"
              checked={form.usoUnico}
              onChange={(e) => setForm({ ...form, usoUnico: e.target.checked })}
              className="rounded border-gray-300"
            />
            <label htmlFor="usoUnico" className="text-sm text-gray-700">Uso unico (expira apos primeiro escaneamento)</label>
          </div>
        </div>
      </Modal>

      {/* Modal Criar em Lote */}
      <Modal
        isOpen={showLoteModal}
        onClose={() => setShowLoteModal(false)}
        title="Gerar QR Codes em Lote"
        footer={
          <>
            <Button variant="secondary" onClick={() => setShowLoteModal(false)}>Cancelar</Button>
            <Button onClick={handleCreateLote} loading={creating}>Gerar QR Codes</Button>
          </>
        }
      >
        <div className="space-y-4">
          <FormField label="Quantidade" required>
            <Input
              type="number"
              min={1}
              max={50}
              value={loteForm.quantidade}
              onChange={(e) => setLoteForm({ ...loteForm, quantidade: parseInt(e.target.value) || 5 })}
              placeholder="5"
            />
            <p className="text-xs text-gray-500 mt-1">Maximo de 50 QR Codes por vez</p>
          </FormField>
          <FormField label="Prefixo da Descricao">
            <Input
              value={loteForm.prefixoDescricao}
              onChange={(e) => setLoteForm({ ...loteForm, prefixoDescricao: e.target.value })}
              placeholder="Ex: Evento X"
            />
            <p className="text-xs text-gray-500 mt-1">Se vazio, sera usado "QR Code #N"</p>
          </FormField>
        </div>
      </Modal>
    </div>
  );
}
