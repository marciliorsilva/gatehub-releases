import { useState, useEffect } from 'react';
import { Search, Plus, PlusCircle, Edit, Trash2, ChevronLeft, ChevronRight, CheckCircle, XCircle, AlertCircle } from 'lucide-react';
import { comandaService, type Comanda } from '../../atendimento/services/comandaService';

// Tipo para notificações
type NotificationType = 'success' | 'error' | 'warning' | 'info';

interface Notification {
  id: string;
  type: NotificationType;
  message: string;
}

export function ComandasManagementContent() {
  const [comandas, setComandas] = useState<Comanda[]>([]);
  const [searchTerm, setSearchTerm] = useState('');
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [currentPage, setCurrentPage] = useState(1);
  const itemsPerPage = 10;

  // Modais
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [showLoteModal, setShowLoteModal] = useState(false);
  const [showEditModal, setShowEditModal] = useState(false);
  const [showDeleteModal, setShowDeleteModal] = useState(false);

  // Formulários
  const [novoNumero, setNovoNumero] = useState('');
  const [loteInicio, setLoteInicio] = useState('');
  const [loteFim, setLoteFim] = useState('');
  const [editingComanda, setEditingComanda] = useState<Comanda | null>(null);
  const [deletingComanda, setDeletingComanda] = useState<Comanda | null>(null);

  // Loading states
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Notificações
  const [notifications, setNotifications] = useState<Notification[]>([]);

  // Função para adicionar notificação
  const addNotification = (type: NotificationType, message: string) => {
    const id = `${Date.now()}-${Math.random()}`;
    setNotifications(prev => [...prev, { id, type, message }]);

    // Auto-remover após 5 segundos
    setTimeout(() => {
      setNotifications(prev => prev.filter(n => n.id !== id));
    }, 5000);
  };

  // Função para remover notificação
  const removeNotification = (id: string) => {
    setNotifications(prev => prev.filter(n => n.id !== id));
  };

  // Formatar número para 001-999
  const formatarNumeroComanda = (numero: number): number => {
    if (numero < 0) return 0;
    if (numero > 999) return 999;
    return numero;
  };

  // Validar número de comanda
  const validarNumeroComanda = (numeroStr: string): { valido: boolean; erro?: string } => {
    const numero = parseInt(numeroStr);

    if (isNaN(numero)) {
      return { valido: false, erro: 'Número inválido' };
    }

    if (numero < 0 || numero > 999) {
      return { valido: false, erro: 'Número deve estar entre 000 e 999' };
    }

    return { valido: true };
  };

  // Carregar comandas ao montar
  useEffect(() => {
    loadComandas();
  }, []);

  // Carregar comandas do backend
  const loadComandas = async () => {
    try {
      setLoading(true);
      setError(null);
      console.log('[ComandasManagement] Carregando comandas...');
      const data = await comandaService.listComandas();
      console.log('[ComandasManagement] Comandas recebidas:', data);
      setComandas(data);
    } catch (err) {
      const errorMsg = 'Erro ao carregar comandas';
      setError(errorMsg);
      addNotification('error', errorMsg);
      console.error('[ComandasManagement] Erro ao carregar:', err);
    } finally {
      setLoading(false);
    }
  };

  // Filtrar comandas
  const filteredComandas = comandas.filter(comanda => {
    try {
      // Validar se comanda e numero existem
      if (!comanda || comanda.numero === undefined || comanda.numero === null) {
        console.warn('[ComandasManagement] Comanda com numero indefinido:', comanda);
        return false;
      }
      
      const numeroFormatado = String(comanda.numero).padStart(3, '0');
      const numeroStr = String(comanda.numero);
      const matchesSearch = numeroFormatado.includes(searchTerm) || numeroStr.includes(searchTerm);
      const matchesStatus = !statusFilter || comanda.statusAtual === statusFilter;
      return matchesSearch && matchesStatus;
    } catch (error) {
      console.error('[ComandasManagement] Erro ao filtrar comanda:', error, comanda);
      return false;
    }
  });

  const totalPages = Math.ceil(filteredComandas.length / itemsPerPage);
  const startIndex = (currentPage - 1) * itemsPerPage;
  const paginatedComandas = filteredComandas.slice(startIndex, startIndex + itemsPerPage);

  // Criar comanda única
  const handleCreateComanda = async () => {
    const validacao = validarNumeroComanda(novoNumero);

    if (!validacao.valido) {
      addNotification('error', validacao.erro!);
      return;
    }

    const numero = formatarNumeroComanda(parseInt(novoNumero));

    try {
      setLoading(true);
      await comandaService.createComanda(numero);
      await loadComandas();
      setNovoNumero('');
      setShowCreateModal(false);
      addNotification('success', `Comanda ${numero.toString().padStart(3, '0')} criada com sucesso!`);
    } catch (err: any) {
      const errorMsg = err.message || 'Erro ao criar comanda';
      addNotification('error', errorMsg);
    } finally {
      setLoading(false);
    }
  };

  // Criar lote de comandas
  const handleCreateLote = async () => {
    const validacaoInicio = validarNumeroComanda(loteInicio);
    const validacaoFim = validarNumeroComanda(loteFim);

    if (!validacaoInicio.valido) {
      addNotification('error', `Número inicial: ${validacaoInicio.erro}`);
      return;
    }

    if (!validacaoFim.valido) {
      addNotification('error', `Número final: ${validacaoFim.erro}`);
      return;
    }

    const inicio = formatarNumeroComanda(parseInt(loteInicio));
    const fim = formatarNumeroComanda(parseInt(loteFim));

    if (inicio >= fim) {
      addNotification('error', 'Número inicial deve ser menor que o final');
      return;
    }

    try {
      setLoading(true);
      const result = await comandaService.createComandaRange(inicio, fim);
      await loadComandas();
      setLoteInicio('');
      setLoteFim('');
      setShowLoteModal(false);
      addNotification('success', result.message);
    } catch (err: any) {
      const errorMsg = err.message || 'Erro ao criar lote';
      addNotification('error', errorMsg);
    } finally {
      setLoading(false);
    }
  };

  // Editar comanda
  const handleEditComanda = async () => {
    if (!editingComanda) return;

    const validacao = validarNumeroComanda(editingComanda.numero.toString());
    
    if (!validacao.valido) {
      addNotification('error', validacao.erro!);
      return;
    }

    try {
      setLoading(true);
      const numeroFormatado = formatarNumeroComanda(editingComanda.numero);
      await comandaService.updateComanda(editingComanda.id, {
        numero: numeroFormatado,
        statusAtual: editingComanda.statusAtual
      });
      await loadComandas();
      setEditingComanda(null);
      setShowEditModal(false);
      addNotification('success', `Comanda ${numeroFormatado.toString().padStart(3, '0')} atualizada com sucesso!`);
    } catch (err: any) {
      const errorMsg = err.message || 'Erro ao atualizar comanda';
      addNotification('error', errorMsg);
    } finally {
      setLoading(false);
    }
  };

  // Deletar comanda
  const handleDeleteComanda = async () => {
    if (!deletingComanda) return;

    try {
      setLoading(true);
      await comandaService.deleteComanda(deletingComanda.id);
      await loadComandas();
      const numeroFormatado = deletingComanda.numero.toString().padStart(3, '0');
      setDeletingComanda(null);
      setShowDeleteModal(false);
      addNotification('success', `Comanda ${numeroFormatado} deletada com sucesso!`);
    } catch (err: any) {
      const errorMsg = err.message || 'Erro ao deletar comanda';
      addNotification('error', errorMsg);
    } finally {
      setLoading(false);
    }
  };

  // Abrir modais
  const openEditModal = (comanda: Comanda) => {
    setEditingComanda({ ...comanda });
    setShowEditModal(true);
  };

  const openDeleteModal = (comanda: Comanda) => {
    setDeletingComanda(comanda);
    setShowDeleteModal(true);
  };

  // Stats
  const totalComandas = comandas.length;
  const liberadas = comandas.filter(c => c.statusAtual === 'LIBERADA').length;
  const bloqueadas = comandas.filter(c => c.statusAtual === 'BLOQUEADA').length;

  return (
    <div className="h-full w-full overflow-y-auto bg-gray-50 p-6">
      {/* Notificações Toast */}
      <div className="fixed top-4 right-4 z-50 flex flex-col gap-2 max-w-md">
        {notifications.map((notification) => (
          <div
            key={notification.id}
            className={`flex items-start gap-3 p-4 rounded-lg shadow-lg border animate-slide-in ${
              notification.type === 'success'
                ? 'bg-success-50 border-success-200 text-success-800'
                : notification.type === 'error'
                ? 'bg-error-50 border-error-200 text-error-800'
                : notification.type === 'warning'
                ? 'bg-warning-50 border-warning-200 text-warning-800'
                : 'bg-blue-50 border-blue-200 text-blue-800'
            }`}
          >
            <div className="flex-shrink-0 mt-0.5">
              {notification.type === 'success' && <CheckCircle className="w-5 h-5 text-success-600" />}
              {notification.type === 'error' && <XCircle className="w-5 h-5 text-error-600" />}
              {notification.type === 'warning' && <AlertCircle className="w-5 h-5 text-warning-600" />}
              {notification.type === 'info' && <AlertCircle className="w-5 h-5 text-blue-600" />}
            </div>
            <div className="flex-1 text-sm font-medium">{notification.message}</div>
            <button
              onClick={() => removeNotification(notification.id)}
              className="flex-shrink-0 text-gray-400 hover:text-gray-600 transition-colors"
            >
              <XCircle className="w-4 h-4" />
            </button>
          </div>
        ))}
      </div>

      {/* Header */}
      <div className="mb-6">
        <h2 className="text-2xl font-bold text-gray-800 mb-2">Gerenciamento de Comandas</h2>
        <p className="text-gray-500">Cadastro e gerenciamento de comandas do sistema</p>
      </div>

      {/* Error Message */}
      {error && (
        <div className="mb-4 p-4 bg-error-50 border border-error-200 rounded-lg text-error-700">
          {error}
        </div>
      )}

      {/* Stats */}
      <div className="grid grid-cols-3 gap-4 mb-6">
        <div className="bg-white rounded-lg border border-gray-200 p-4">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-primary-50 rounded-lg flex items-center justify-center">
              <Plus className="w-5 h-5 text-primary-600" />
            </div>
            <div>
              <p className="text-sm text-gray-500">Total de Comandas</p>
              <p className="text-2xl font-bold text-gray-800">{totalComandas}</p>
            </div>
          </div>
        </div>

        <div className="bg-white rounded-lg border border-gray-200 p-4">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-success-50 rounded-lg flex items-center justify-center">
              <div className="w-2 h-2 bg-success-500 rounded-full"></div>
            </div>
            <div>
              <p className="text-sm text-gray-500">Liberadas</p>
              <p className="text-2xl font-bold text-gray-800">{liberadas}</p>
            </div>
          </div>
        </div>

        <div className="bg-white rounded-lg border border-gray-200 p-4">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-warning-50 rounded-lg flex items-center justify-center">
              <div className="w-2 h-2 bg-warning-500 rounded-full"></div>
            </div>
            <div>
              <p className="text-sm text-gray-500">Bloqueadas</p>
              <p className="text-2xl font-bold text-gray-800">{bloqueadas}</p>
            </div>
          </div>
        </div>
      </div>

      {/* Filtros e Ações */}
      <div className="bg-white rounded-xl border border-gray-200 p-6 shadow-sm mb-6">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-3">
            {/* Busca */}
            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" />
              <input
                type="text"
                placeholder="Buscar por número..."
                value={searchTerm}
                onChange={(e) => {
                  setSearchTerm(e.target.value);
                  setCurrentPage(1);
                }}
                className="pl-10 pr-4 py-2 border border-gray-300 rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-primary-500 w-64"
              />
            </div>

            {/* Filtro de Status */}
            <select
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value);
                setCurrentPage(1);
              }}
              className="px-4 py-2 border border-gray-300 rounded-lg text-sm text-gray-700 focus:outline-none focus:ring-2 focus:ring-primary-500"
            >
              <option value="">Todos os Status</option>
              <option value="LIBERADA">Liberadas</option>
              <option value="BLOQUEADA">Bloqueadas</option>
            </select>
          </div>

          <div className="flex items-center gap-2">
            <button
              onClick={() => setShowLoteModal(true)}
              disabled={loading}
              className="flex items-center gap-2 px-4 py-2 bg-primary-50 text-primary-600 border border-primary-200 rounded-lg hover:bg-primary-100 transition-colors disabled:opacity-50"
            >
              <PlusCircle className="w-4 h-4" />
              <span>Cadastrar Lote</span>
            </button>

            <button
              onClick={() => setShowCreateModal(true)}
              disabled={loading}
              className="flex items-center gap-2 px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600 transition-colors shadow-sm hover:shadow-md disabled:opacity-50"
            >
              <Plus className="w-4 h-4" />
              <span>Nova Comanda</span>
            </button>
          </div>
        </div>
      </div>

      {/* Tabela */}
      <div className="bg-white rounded-xl border border-gray-200 shadow-sm">
        {loading && paginatedComandas.length === 0 ? (
          <div className="text-center py-12">
            <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-primary-600 mx-auto mb-4"></div>
            <p className="text-sm text-gray-500">Carregando comandas...</p>
          </div>
        ) : paginatedComandas.length === 0 ? (
          <div className="text-center py-12">
            <Plus className="w-12 h-12 mx-auto mb-4 text-gray-400" />
            <p className="text-sm text-gray-500">
              {searchTerm || statusFilter ? 'Nenhuma comanda encontrada com os filtros aplicados' : 'Nenhuma comanda cadastrada'}
            </p>
          </div>
        ) : (
          <>
            <table className="w-full">
              <thead>
                <tr className="border-b border-gray-200 bg-gray-50">
                  <th className="text-left py-3 px-4 text-xs font-semibold text-gray-600 uppercase">Número</th>
                  <th className="text-center py-3 px-4 text-xs font-semibold text-gray-600 uppercase">Status</th>
                  <th className="text-left py-3 px-4 text-xs font-semibold text-gray-600 uppercase">Criado em</th>
                  <th className="text-right py-3 px-4 text-xs font-semibold text-gray-600 uppercase">Ações</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-200">
                {paginatedComandas.map((comanda) => {
                  try {
                    return (
                      <tr key={comanda.id} className="hover:bg-gray-50">
                        <td className="py-4 px-4">
                          <p className="text-sm font-medium text-gray-800">
                            Comanda #{String(comanda.numero).padStart(3, '0')}
                          </p>
                        </td>
                        <td className="py-4 px-4 text-center">
                          <span className={`inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-xs font-medium border ${
                            comanda.statusAtual === 'LIBERADA' 
                              ? 'bg-success-50 text-success-700 border-success-200' 
                              : 'bg-warning-50 text-warning-700 border-warning-200'
                          }`}>
                            <div className={`w-1.5 h-1.5 rounded-full ${
                              comanda.statusAtual === 'LIBERADA' ? 'bg-success-500' : 'bg-warning-500'
                            }`}></div>
                            {comanda.statusAtual}
                          </span>
                        </td>
                        <td className="py-4 px-4">
                          <p className="text-sm text-gray-600">
                            {(() => {
                              try {
                                const date = new Date(comanda.criadoEm);
                                if (isNaN(date.getTime())) {
                                  return 'Data inválida';
                                }
                                return date.toLocaleDateString('pt-BR', {
                                  day: '2-digit',
                                  month: '2-digit',
                                  year: 'numeric',
                                  hour: '2-digit',
                                  minute: '2-digit'
                                });
                              } catch (error) {
                                console.error('[ComandasManagement] Erro ao formatar data:', error);
                                return 'Data inválida';
                              }
                            })()}
                          </p>
                        </td>
                        <td className="py-4 px-4">
                          <div className="flex items-center justify-end gap-2">
                            <button
                              onClick={() => openEditModal(comanda)}
                              disabled={loading}
                              className="p-2 text-gray-600 hover:text-primary-600 hover:bg-primary-50 rounded-lg transition-all disabled:opacity-50"
                              title="Editar"
                            >
                              <Edit className="w-4 h-4" />
                            </button>
                            <button
                              onClick={() => openDeleteModal(comanda)}
                              disabled={loading}
                              className="p-2 text-gray-600 hover:text-error-600 hover:bg-error-50 rounded-lg transition-all disabled:opacity-50"
                              title="Deletar"
                            >
                              <Trash2 className="w-4 h-4" />
                            </button>
                          </div>
                        </td>
                      </tr>
                    );
                  } catch (error) {
                    console.error('[ComandasManagement] Erro ao renderizar linha:', error, comanda);
                    return (
                      <tr key={comanda.id} className="hover:bg-gray-50">
                        <td colSpan={4} className="py-4 px-4 text-center text-error-600">
                          Erro ao exibir comanda #{comanda.id}
                        </td>
                      </tr>
                    );
                  }
                })}
              </tbody>
            </table>

            {totalPages > 1 && (
              <div className="flex items-center justify-between px-4 py-3 border-t border-gray-200">
                <div className="text-sm text-gray-600">
                  Exibindo {startIndex + 1} a {Math.min(startIndex + itemsPerPage, filteredComandas.length)} de {filteredComandas.length} comandas
                </div>
                <div className="flex items-center gap-2">
                  <button
                    onClick={() => setCurrentPage(prev => Math.max(1, prev - 1))}
                    disabled={currentPage === 1 || loading}
                    className="flex items-center gap-1 px-3 py-2 text-sm font-medium text-gray-600 hover:bg-gray-100 rounded-lg disabled:opacity-50"
                  >
                    <ChevronLeft className="w-4 h-4" />
                    Anterior
                  </button>
                  <button
                    onClick={() => setCurrentPage(prev => Math.min(totalPages, prev + 1))}
                    disabled={currentPage === totalPages || loading}
                    className="flex items-center gap-1 px-3 py-2 text-sm font-medium text-gray-600 hover:bg-gray-100 rounded-lg disabled:opacity-50"
                  >
                    Próximo
                    <ChevronRight className="w-4 h-4" />
                  </button>
                </div>
              </div>
            )}
          </>
        )}
      </div>

      {/* Modal: Nova Comanda */}
      {showCreateModal && (
        <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50 p-4">
          <div className="bg-white rounded-xl max-w-md w-full shadow-2xl">
            <div className="px-6 py-4 border-b border-gray-200">
              <h3 className="text-lg font-semibold text-gray-800">Nova Comanda</h3>
              <p className="text-sm text-gray-500 mt-1">Números de 000 a 999</p>
            </div>
            <div className="p-6">
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Número da Comanda <span className="text-error-600">*</span>
              </label>
              <input
                type="number"
                value={novoNumero}
                onChange={(e) => {
                  const val = parseInt(e.target.value);
                  if (e.target.value === '' || (val >= 0 && val <= 999)) {
                    setNovoNumero(e.target.value);
                  }
                }}
                placeholder="Ex: 15"
                className="w-full px-3 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-primary-500"
                min="0"
                max="999"
                disabled={loading}
              />
            </div>
            <div className="px-6 py-4 bg-gray-50 border-t border-gray-200 flex items-center gap-3">
              <button
                onClick={() => {
                  setShowCreateModal(false);
                  setNovoNumero('');
                }}
                disabled={loading}
                className="flex-1 px-4 py-2 border border-gray-300 text-gray-700 rounded-lg hover:bg-gray-100 disabled:opacity-50"
              >
                Cancelar
              </button>
              <button
                onClick={handleCreateComanda}
                disabled={loading}
                className="flex-1 px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600 disabled:opacity-50"
              >
                {loading ? 'Aguarde...' : 'Cadastrar'}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Modal: Lote de Comandas */}
      {showLoteModal && (
        <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50 p-4">
          <div className="bg-white rounded-xl max-w-md w-full shadow-2xl">
            <div className="px-6 py-4 border-b border-gray-200">
              <h3 className="text-lg font-semibold text-gray-800">Cadastrar Comandas em Lote</h3>
              <p className="text-sm text-gray-500 mt-1">Crie múltiplas comandas de uma vez (000-999)</p>
            </div>
            <div className="p-6 space-y-4">
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">
                  Número Inicial <span className="text-error-600">*</span>
                </label>
                <input
                  type="number"
                  value={loteInicio}
                  onChange={(e) => {
                    const val = parseInt(e.target.value);
                    if (e.target.value === '' || (val >= 0 && val <= 999)) {
                      setLoteInicio(e.target.value);
                    }
                  }}
                  placeholder="Ex: 1"
                  className="w-full px-3 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-primary-500"
                  min="0"
                  max="999"
                  disabled={loading}
                />
              </div>
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">
                  Número Final <span className="text-error-600">*</span>
                </label>
                <input
                  type="number"
                  value={loteFim}
                  onChange={(e) => {
                    const val = parseInt(e.target.value);
                    if (e.target.value === '' || (val >= 0 && val <= 999)) {
                      setLoteFim(e.target.value);
                    }
                  }}
                  placeholder="Ex: 50"
                  className="w-full px-3 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-primary-500"
                  min="0"
                  max="999"
                  disabled={loading}
                />
              </div>
              {loteInicio && loteFim && parseInt(loteFim) > parseInt(loteInicio) && (
                <div className="p-3 bg-blue-50 border border-blue-200 rounded-lg">
                  <p className="text-sm text-blue-800">
                    📋 Serão criadas <strong>{parseInt(loteFim) - parseInt(loteInicio) + 1}</strong> comandas
                  </p>
                  <p className="text-xs text-blue-600 mt-1">
                    De {parseInt(loteInicio).toString().padStart(3, '0')} até {parseInt(loteFim).toString().padStart(3, '0')}
                  </p>
                </div>
              )}
            </div>
            <div className="px-6 py-4 bg-gray-50 border-t border-gray-200 flex items-center gap-3">
              <button
                onClick={() => {
                  setShowLoteModal(false);
                  setLoteInicio('');
                  setLoteFim('');
                }}
                disabled={loading}
                className="flex-1 px-4 py-2 border border-gray-300 text-gray-700 rounded-lg hover:bg-gray-100 disabled:opacity-50"
              >
                Cancelar
              </button>
              <button
                onClick={handleCreateLote}
                disabled={loading}
                className="flex-1 px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600 disabled:opacity-50"
              >
                {loading ? 'Aguarde...' : 'Criar Lote'}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Modal: Editar Comanda */}
      {showEditModal && editingComanda && (
        <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50 p-4">
          <div className="bg-white rounded-xl max-w-md w-full shadow-2xl">
            <div className="px-6 py-4 border-b border-gray-200">
              <h3 className="text-lg font-semibold text-gray-800">Editar Comanda</h3>
            </div>
            <div className="p-6 space-y-4">
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">Número (000-999)</label>
                <input
                  type="number"
                  value={editingComanda.numero}
                  onChange={(e) => {
                    const val = parseInt(e.target.value);
                    if (e.target.value === '' || (val >= 0 && val <= 999)) {
                      setEditingComanda({ ...editingComanda, numero: val || 0 });
                    }
                  }}
                  className="w-full px-3 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-primary-500"
                  min="0"
                  max="999"
                  disabled={loading}
                />
                <p className="text-xs text-gray-500 mt-2">
                  Formato: {editingComanda.numero.toString().padStart(3, '0')}
                </p>
              </div>
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">Status</label>
                <select
                  value={editingComanda.statusAtual}
                  onChange={(e) => setEditingComanda({ ...editingComanda, statusAtual: e.target.value as 'LIBERADA' | 'BLOQUEADA' })}
                  className="w-full px-3 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-primary-500"
                  disabled={loading}
                >
                  <option value="LIBERADA">Liberada</option>
                  <option value="BLOQUEADA">Bloqueada</option>
                </select>
              </div>
            </div>
            <div className="px-6 py-4 bg-gray-50 border-t border-gray-200 flex items-center gap-3">
              <button
                onClick={() => {
                  setShowEditModal(false);
                  setEditingComanda(null);
                }}
                disabled={loading}
                className="flex-1 px-4 py-2 border border-gray-300 text-gray-700 rounded-lg hover:bg-gray-100 disabled:opacity-50"
              >
                Cancelar
              </button>
              <button
                onClick={handleEditComanda}
                disabled={loading}
                className="flex-1 px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600 disabled:opacity-50"
              >
                {loading ? 'Aguarde...' : 'Salvar'}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Modal: Deletar Comanda */}
      {showDeleteModal && deletingComanda && (
        <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50 p-4">
          <div className="bg-white rounded-xl max-w-md w-full shadow-2xl">
            <div className="px-6 py-4 border-b border-gray-200">
              <h3 className="text-lg font-semibold text-gray-800">Confirmar Exclusão</h3>
            </div>
            <div className="p-6">
              <p className="text-sm text-gray-700">
                Tem certeza que deseja deletar a <strong>Comanda #{deletingComanda.numero.toString().padStart(3, '0')}</strong>?
              </p>
              <p className="text-sm text-gray-500 mt-2">
                Esta ação não pode ser desfeita.
              </p>
            </div>
            <div className="px-6 py-4 bg-gray-50 border-t border-gray-200 flex items-center gap-3">
              <button
                onClick={() => {
                  setShowDeleteModal(false);
                  setDeletingComanda(null);
                }}
                disabled={loading}
                className="flex-1 px-4 py-2 border border-gray-300 text-gray-700 rounded-lg hover:bg-gray-100 disabled:opacity-50"
              >
                Cancelar
              </button>
              <button
                onClick={handleDeleteComanda}
                disabled={loading}
                className="flex-1 px-4 py-2 bg-error-500 text-white rounded-lg hover:bg-error-600 disabled:opacity-50"
              >
                {loading ? 'Aguarde...' : 'Deletar'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
