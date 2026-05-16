import { Users, UserPlus, Shield, Search, Edit, CheckCircle, XCircle, ChevronLeft, ChevronRight, X, Eye, EyeOff, Lock, Unlock, RefreshCw, KeyRound, Copy, Check } from 'lucide-react';
import { useAuth } from '../../../app/contexts/AuthContext';
import { useState, useEffect } from 'react';
import { getRoleDisplayName } from '../../auth/services/authService';
import { userManagementService, type User, type CreateUserData, type UpdateUserData } from '../../admin/services/userManagementService';

interface CreateUserFormData {
  username: string;
  password: string;
  confirmPassword: string;
  fullName: string;
  email: string;
  role: string;
}

interface EditUserFormData {
  fullName: string;
  email: string;
  role: string;
}

export function UsersManagementContent() {
  const { user: currentUser } = useAuth();
  const [users, setUsers] = useState<User[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  
  // Filtros e paginaçào
  const [searchTerm, setSearchTerm] = useState('');
  const [roleFilter, setRoleFilter] = useState<string>('');
  const [currentPage, setCurrentPage] = useState(1);
  const itemsPerPage = 10;

  // Modal de criar Usuário
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [formData, setFormData] = useState<CreateUserFormData>({
    username: '',
    password: '',
    confirmPassword: '',
    fullName: '',
    email: '',
    role: ''
  });
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const [formErrors, setFormErrors] = useState<Partial<CreateUserFormData>>({});
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const [showPassword, setShowPassword] = useState(false);
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);

  // Modal de editar Usuário
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const [showEditModal, setShowEditModal] = useState(false);
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const [editingUser, setEditingUser] = useState<User | null>(null);
  const [editFormData, setEditFormData] = useState<EditUserFormData>({
    fullName: '',
    email: '',
    role: ''
  });
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const [editFormErrors, setEditFormErrors] = useState<Partial<EditUserFormData>>({});

  // Modal de reset de senha
  const [resetTargetUser, setResetTargetUser] = useState<User | null>(null);
  const [resetTempPassword, setResetTempPassword] = useState<string | null>(null);
  const [resetLoading, setResetLoading] = useState(false);
  const [copied, setCopied] = useState(false);

  // Carregar Usuários ao montar o componente
  useEffect(() => {
    loadUsers();
  }, []);

  // Auto-hide success message after 5 seconds
  useEffect(() => {
    if (successMessage) {
      const timer = setTimeout(() => {
        setSuccessMessage(null);
      }, 5000);
      return () => clearTimeout(timer);
    }
  }, [successMessage]);

  // Auto-hide error message after 8 seconds
  useEffect(() => {
    if (error) {
      const timer = setTimeout(() => {
        setError(null);
      }, 8000);
      return () => clearTimeout(timer);
    }
  }, [error]);

  const loadUsers = async () => {
    try {
      setLoading(true);
      setError(null);

      const usersList = await userManagementService.listUsers();
      setUsers(usersList);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao carregar Usuários');
    } finally {
      setLoading(false);
    }
  };

  const handleToggleUserStatus = async (userId: number, currentStatus: boolean) => {
    try {
      setError(null);
      setSuccessMessage(null);

      const updatedUser = await userManagementService.toggleUserStatus(userId, !currentStatus);

      setSuccessMessage(`Usuário ${updatedUser.username} ${currentStatus ? 'bloqueado' : 'ativado'} com sucesso`);
      await loadUsers();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao alterar status do Usuário');
    }
  };

  const handleResetPassword = async (user: User) => {
    setResetTargetUser(user);
    setResetTempPassword(null);
    setResetLoading(true);
    setCopied(false);
    try {
      const tempPassword = await userManagementService.resetUserPassword(user.id);
      setResetTempPassword(tempPassword);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao resetar senha');
      setResetTargetUser(null);
    } finally {
      setResetLoading(false);
    }
  };

  const handleCopyPassword = async () => {
    if (!resetTempPassword) return;
    await navigator.clipboard.writeText(resetTempPassword);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const getAvailableRoles = (): { value: string; label: string }[] => {
    if (currentUser?.isAdminMaster) {
      return [
        { value: 'ADMIN', label: 'Administrador' },
        { value: 'OPERADOR_SAIDA', label: 'Operador de Saída' },
        { value: 'OPERADOR_ENTRADA', label: 'Operador de Entrada' },
        { value: 'OPERADOR_GERAL', label: 'Operador Geral' }
      ];
    } else if (currentUser?.isAdmin) {
      return [
        { value: 'OPERADOR_SAIDA', label: 'Operador de Saída' },
        { value: 'OPERADOR_ENTRADA', label: 'Operador de Entrada' },
        { value: 'OPERADOR_GERAL', label: 'Operador Geral' }
      ];
    }
    return [];
  };

  // Validação do formulário de criação
  const validateForm = (): boolean => {
    const errors: Record<string, string> = {};

    if (!formData.username.trim()) {
      errors.username = 'Nome de usuário é obrigatório';
    } else if (formData.username.length < 3) {
      errors.username = 'Nome de usuário deve ter no mínimo 3 caracteres';
    } else if (!/^[a-zA-Z0-9_]+$/.test(formData.username)) {
      errors.username = 'Nome de usuário deve conter apenas letras, números e underscore';
    }

    if (!formData.password.trim()) {
      errors.password = 'Senha é obrigatória';
    } else if (formData.password.length < 6) {
      errors.password = 'Senha deve ter no mínimo 6 caracteres';
    }

    if (formData.password !== formData.confirmPassword) {
      errors.confirmPassword = 'As senhas não coincidem';
    }

    if (!formData.fullName.trim()) {
      errors.fullName = 'Nome completo é obrigatório';
    }

    if (formData.email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(formData.email)) {
      errors.email = 'Email inválido';
    }

    if (!formData.role) {
      errors.role = 'Perfil é obrigatório';
    }

    setFormErrors(errors);
    return Object.keys(errors).length === 0;
  };

  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const handleCreateUser = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!validateForm()) {
      return;
    }

    try {
      setSubmitting(true);
      setError(null);

      const createData: CreateUserData = {
        username: formData.username,
        password: formData.password,
        fullName: formData.fullName,
        email: formData.email || undefined,
        role: formData.role
      };

      const newUser = await userManagementService.createUser(createData);

      setSuccessMessage(`Usuário ${newUser.username} criado com sucesso!`);
      setShowCreateModal(false);
      resetForm();
      await loadUsers();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao criar Usuário');
    } finally {
      setSubmitting(false);
    }
  };

  const resetForm = () => {
    setFormData({
      username: '',
      password: '',
      confirmPassword: '',
      fullName: '',
      email: '',
      role: ''
    });
    setFormErrors({});
    setShowPassword(false);
    setShowConfirmPassword(false);
  };

  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const handleCloseModal = () => {
    if (!submitting) {
      setShowCreateModal(false);
      resetForm();
    }
  };

  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const handleEditUser = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!validateEditForm()) {
      return;
    }

    if (!editingUser) {
      return;
    }

    try {
      setSubmitting(true);
      setError(null);

      const updateData: UpdateUserData = {
        userId: editingUser.id,
        fullName: editFormData.fullName,
        email: editFormData.email || undefined,
        role: editFormData.role
      };

      const updatedUser = await userManagementService.updateUser(updateData);

      setSuccessMessage(`Usuário ${updatedUser.username} atualizado com sucesso!`);
      setShowEditModal(false);
      setEditingUser(null);
      resetEditForm();
      await loadUsers();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao atualizar Usuário');
    } finally {
      setSubmitting(false);
    }
  };

  const openEditModal = (user: User) => {
    setEditingUser(user);
    setEditFormData({
      fullName: user.fullName || '',
      email: user.email || '',
      role: user.role
    });
    setEditFormErrors({});
    setShowEditModal(true);
  };

  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const closeEditModal = () => {
    if (!submitting) {
      setShowEditModal(false);
      setEditingUser(null);
      resetEditForm();
    }
  };

  const resetEditForm = () => {
    setEditFormData({
      fullName: '',
      email: '',
      role: ''
    });
    setEditFormErrors({});
  };

  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const validateEditForm = (): boolean => {
    const errors: Partial<EditUserFormData> = {};

    // Full Name
    if (!editFormData.fullName.trim()) {
      errors.fullName = 'Nome completo é Obrigatório';
    }

    // Email (opcional, mas se preenchido deve ser Válido)
    if (editFormData.email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(editFormData.email)) {
      errors.email = 'Email inVálido';
    }

    // Role
    if (!editFormData.role) {
      errors.role = 'Tipo de Usuário é Obrigatório';
    }

    setEditFormErrors(errors);
    return Object.keys(errors).length === 0;
  };

  // Filtrar e paginar Usuários
  const filteredUsers = users.filter(user => {
    // Se não for ADMIN_MASTER, não exibe o usuário logado na tabela
    if (!currentUser?.isAdminMaster && user.id === currentUser?.id) {
      return false;
    }

    const matchesSearch = 
      user.username.toLowerCase().includes(searchTerm.toLowerCase()) ||
      user.fullName?.toLowerCase().includes(searchTerm.toLowerCase()) ||
      user.email?.toLowerCase().includes(searchTerm.toLowerCase());

    const matchesRole = !roleFilter || user.role === roleFilter;

    return matchesSearch && matchesRole;
  });

  const totalPages = Math.ceil(filteredUsers.length / itemsPerPage);
  const startIndex = (currentPage - 1) * itemsPerPage;
  const paginatedUsers = filteredUsers.slice(startIndex, startIndex + itemsPerPage);

  // Stats - Filtra para não contar o usuário admin logado (apenas operadores)
  const operatorUsers = users.filter(u => u.id !== currentUser?.id && !u.role.includes('ADMIN'));
  const totalUsers = operatorUsers.length;
  const activeUsers = operatorUsers.filter(u => u.isActive).length;
  const blockedUsers = operatorUsers.filter(u => !u.isActive).length;

  return (
    <div className="h-full w-full overflow-y-auto bg-gray-50 p-6">
      {/* Header */}
      <div className="mb-6">
        <h2 className="text-2xl font-bold text-gray-800 mb-2">Gerenciamento de Usuários</h2>
        <p className="text-gray-500">Gerencie Usuários do sistema</p>
      </div>

      {/* Permission Badge */}
      <div className="mb-6 p-4 bg-primary-50 border border-primary-200 rounded-lg flex items-start gap-3 animate-fade-in">
        <Shield className="w-5 h-5 text-primary-600 flex-shrink-0 mt-0.5" />
        <div>
          <p className="text-sm font-medium text-primary-800">Área Restrita - Administradores</p>
          <p className="text-xs text-primary-600 mt-1">
            {currentUser?.isAdminMaster 
              ? 'Como ADMIN_MASTER, Você pode criar e gerenciar todos os tipos de Usuários (exceto outro ADMIN_MASTER).'
              : 'Como ADMIN, Você pode criar e gerenciar operadores de Entrada, Saída e Geral.'}
          </p>
        </div>
      </div>

      {/* Messages */}
      {error && (
        <div className="mb-4 p-4 bg-error-50 border border-error-200 rounded-lg flex items-start gap-3 animate-fade-in">
          <XCircle className="w-5 h-5 text-error-600 flex-shrink-0 mt-0.5" />
          <div className="flex-1">
            <p className="text-sm font-medium text-error-800">Erro</p>
            <p className="text-xs text-error-600 mt-1">{error}</p>
          </div>
          <button
            onClick={() => setError(null)}
            className="text-error-600 hover:text-error-800"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
      )}

      {successMessage && (
        <div className="mb-4 p-4 bg-success-50 border border-success-200 rounded-lg flex items-start gap-3 animate-fade-in">
          <CheckCircle className="w-5 h-5 text-success-600 flex-shrink-0 mt-0.5" />
          <div className="flex-1">
            <p className="text-sm font-medium text-success-800">Sucesso</p>
            <p className="text-xs text-success-600 mt-1">{successMessage}</p>
          </div>
          <button
            onClick={() => setSuccessMessage(null)}
            className="text-success-600 hover:text-success-800"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
      )}

      {/* Stats */}
      <div className="grid grid-cols-3 gap-4 mb-6">
        <div className="bg-white rounded-lg border border-gray-200 p-4 animate-fade-in" style={{ animationDelay: '0ms' }}>
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-primary-50 rounded-lg flex items-center justify-center">
              <Users className="w-5 h-5 text-primary-600" />
            </div>
            <div>
              <p className="text-sm text-gray-500">Total de Usuários</p>
              <p className="text-2xl font-bold text-gray-800">{totalUsers}</p>
            </div>
          </div>
        </div>

        <div className="bg-white rounded-lg border border-gray-200 p-4 animate-fade-in" style={{ animationDelay: '100ms' }}>
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-success-50 rounded-lg flex items-center justify-center">
              <CheckCircle className="w-5 h-5 text-success-600" />
            </div>
            <div>
              <p className="text-sm text-gray-500">Ativos</p>
              <p className="text-2xl font-bold text-gray-800">{activeUsers}</p>
            </div>
          </div>
        </div>

        <div className="bg-white rounded-lg border border-gray-200 p-4 animate-fade-in" style={{ animationDelay: '200ms' }}>
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-error-50 rounded-lg flex items-center justify-center">
              <Lock className="w-5 h-5 text-error-600" />
            </div>
            <div>
              <p className="text-sm text-gray-500">Bloqueados</p>
              <p className="text-2xl font-bold text-gray-800">{blockedUsers}</p>
            </div>
          </div>
        </div>
      </div>

      {/* Filters and Actions */}
      <div className="bg-white rounded-xl border border-gray-200 p-6 shadow-sm animate-fade-in" style={{ animationDelay: '300ms' }}>
        <div className="flex items-center justify-between mb-6">
          <div className="flex items-center gap-3">
            {/* Search */}
            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" />
              <input
                type="text"
                placeholder="Buscar por nome ou email..."
                value={searchTerm}
                onChange={(e) => {
                  setSearchTerm(e.target.value);
                  setCurrentPage(1);
                }}
                className="pl-10 pr-4 py-2 border border-gray-300 rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-primary-500 focus:border-transparent transition-all duration-200 w-80"
              />
            </div>

            {/* Role Filter */}
            <select
              value={roleFilter}
              onChange={(e) => {
                setRoleFilter(e.target.value);
                setCurrentPage(1);
              }}
              className="px-4 py-2 border border-gray-300 rounded-lg text-sm focus:ring-2 focus:ring-primary-500 focus:border-transparent"
            >
              <option value="">Todos os Perfis</option>
              <option value="ADMIN_MASTER">Administrador Master</option>
              <option value="ADMIN">Administrador</option>
              <option value="OPERADOR_SAIDA">Operador de Saída</option>
              <option value="OPERADOR_ENTRADA">Operador de Entrada</option>
              <option value="OPERADOR_GERAL">Operador Geral</option>
            </select>
          </div>

          <div className="flex items-center gap-2">
            <button
              onClick={loadUsers}
              disabled={loading}
              className="flex items-center gap-2 px-4 py-2 border border-gray-300 text-gray-700 rounded-lg hover:bg-gray-50 transition-colors duration-200 disabled:opacity-50"
            >
              <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
              <span>Atualizar</span>
            </button>
            <button
              onClick={() => setShowCreateModal(true)}
              className="flex items-center gap-2 px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600 transition-colors duration-200 shadow-sm hover:shadow-md"
            >
              <UserPlus className="w-4 h-4" />
              <span>Cadastrar Usuário</span>
            </button>
          </div>
        </div>

        {/* Table */}
        {loading ? (
          <div className="text-center py-12">
            <div className="inline-block w-8 h-8 border-4 border-primary-500 border-t-transparent rounded-full animate-spin"></div>
            <p className="text-sm text-gray-500 mt-4">Carregando Usuários...</p>
          </div>
        ) : paginatedUsers.length === 0 ? (
          <div className="text-center py-12">
            <Users className="w-12 h-12 mx-auto mb-4 text-gray-400" />
            <p className="text-sm text-gray-500">
              {searchTerm || roleFilter ? 'Nenhum Usuário encontrado com os filtros aplicados' : 'Nenhum Usuário cadastrado'}
            </p>
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full">
                <thead>
                  <tr className="border-b border-gray-200">
                    <th className="text-left py-3 px-4 text-xs font-semibold text-gray-600 uppercase tracking-wider">
                      Usuário
                    </th>
                    <th className="text-left py-3 px-4 text-xs font-semibold text-gray-600 uppercase tracking-wider">
                      Perfil
                    </th>
                    <th className="text-center py-3 px-4 text-xs font-semibold text-gray-600 uppercase tracking-wider">
                      Status
                    </th>
                    <th className="text-center py-3 px-4 text-xs font-semibold text-gray-600 uppercase tracking-wider">
                      Último Acesso
                    </th>
                    <th className="text-right py-3 px-4 text-xs font-semibold text-gray-600 uppercase tracking-wider">
                      Ações
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-200">
                  {paginatedUsers.map((user, index) => (
                    <tr 
                      key={user.id} 
                      className="hover:bg-gray-50 transition-colors duration-200 animate-fade-in"
                      style={{ animationDelay: `${index * 50}ms` }}
                    >
                      <td className="py-4 px-4">
                        <div>
                          <p className="text-sm font-medium text-gray-800">{user.username}</p>
                          {user.fullName && (
                            <p className="text-xs text-gray-500">{user.fullName}</p>
                          )}
                          {user.email && (
                            <p className="text-xs text-gray-400">{user.email}</p>
                          )}
                        </div>
                      </td>
                      <td className="py-4 px-4">
                        <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium border ${
                          user.role === 'ADMIN' ? 'bg-primary-50 text-primary-700 border-primary-200' :
                          user.role === 'OPERADOR_SAIDA' ? 'bg-success-50 text-success-700 border-success-200' :
                          user.role === 'OPERADOR_ENTRADA' ? 'bg-warning-50 text-warning-700 border-warning-200' :
                          user.role === 'OPERADOR_GERAL' ? 'bg-blue-50 text-blue-700 border-blue-200' :
                          'bg-gray-50 text-gray-700 border-gray-200'
                        }`}>
                          {getRoleDisplayName(user.role)}
                        </span>
                      </td>
                      <td className="py-4 px-4 text-center">
                        {user.isActive ? (
                          <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-xs font-medium bg-success-50 text-success-700 border border-success-200">
                            <div className="w-1.5 h-1.5 bg-success-500 rounded-full"></div>
                            Ativo
                          </span>
                        ) : (
                          <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-xs font-medium bg-error-50 text-error-700 border border-error-200">
                            <div className="w-1.5 h-1.5 bg-error-500 rounded-full"></div>
                            Bloqueado
                          </span>
                        )}
                      </td>
                      <td className="py-4 px-4 text-center">
                        {user.lastLogin ? (
                          <span className="text-xs text-gray-600">
                            {new Date(user.lastLogin).toLocaleDateString('pt-BR', {
                              day: '2-digit',
                              month: '2-digit',
                              year: 'numeric',
                              hour: '2-digit',
                              minute: '2-digit'
                            })}
                          </span>
                        ) : (
                          <span className="text-xs text-gray-400">Nunca</span>
                        )}
                      </td>
                      <td className="py-4 px-4">
                        <div className="flex items-center justify-end gap-2">
                          <button
                            onClick={() => openEditModal(user)}
                            className="p-2 text-gray-600 hover:text-primary-600 hover:bg-primary-50 rounded-lg transition-all duration-200 hover:scale-110"
                            title="Editar Usuário"
                          >
                            <Edit className="w-4 h-4" />
                          </button>
                          <button
                            onClick={() => handleToggleUserStatus(user.id, user.isActive)}
                            className={`p-2 rounded-lg transition-all duration-200 hover:scale-110 ${
                              user.isActive
                                ? 'text-error-600 hover:bg-error-50'
                                : 'text-success-600 hover:bg-success-50'
                            }`}
                            title={user.isActive ? 'Bloquear Usuário' : 'Desbloquear Usuário'}
                          >
                            {user.isActive ? (
                              <Lock className="w-4 h-4" />
                            ) : (
                              <Unlock className="w-4 h-4" />
                            )}
                          </button>
                          <button
                            onClick={() => handleResetPassword(user)}
                            className="p-2 text-warning-600 hover:text-warning-700 hover:bg-warning-50 rounded-lg transition-all duration-200 hover:scale-110"
                            title="Resetar senha"
                          >
                            <KeyRound className="w-4 h-4" />
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {/* Pagination */}
            {totalPages > 1 && (
              <div className="flex items-center justify-between mt-6 pt-4 border-t border-gray-200">
                <div className="text-sm text-gray-600">
                  Exibindo <span className="font-medium">{startIndex + 1}</span> a{' '}
                  <span className="font-medium">{Math.min(startIndex + itemsPerPage, filteredUsers.length)}</span> de{' '}
                  <span className="font-medium">{filteredUsers.length}</span> Usuários
                </div>

                <div className="flex items-center gap-2">
                  <button
                    onClick={() => setCurrentPage(prev => Math.max(1, prev - 1))}
                    disabled={currentPage === 1}
                    className="flex items-center gap-1 px-3 py-2 text-sm font-medium text-gray-600 hover:text-gray-800 hover:bg-gray-100 rounded-lg transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed"
                  >
                    <ChevronLeft className="w-4 h-4" />
                    Anterior
                  </button>

                  <div className="flex items-center gap-1">
                    {Array.from({ length: totalPages }, (_, i) => i + 1).map(page => (
                      <button
                        key={page}
                        onClick={() => setCurrentPage(page)}
                        className={`w-8 h-8 text-sm font-medium rounded-lg transition-all duration-200 ${
                          currentPage === page
                            ? 'bg-primary-500 text-white'
                            : 'text-gray-600 hover:text-gray-800 hover:bg-gray-100'
                        }`}
                      >
                        {page}
                      </button>
                    ))}
                  </div>

                  <button
                    onClick={() => setCurrentPage(prev => Math.min(totalPages, prev + 1))}
                    disabled={currentPage === totalPages}
                    className="flex items-center gap-1 px-3 py-2 text-sm font-medium text-gray-600 hover:text-gray-800 hover:bg-gray-100 rounded-lg transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed"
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

      {/* MODALS - Continuaçào no Próximo arquivo devido ao limite de caracteres */}
      {/* Modal de Criar Usuário */}
      {showCreateModal && (
        <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4 animate-fade-in">
          <div className="bg-white rounded-xl max-w-md w-full max-h-[90vh] overflow-y-auto shadow-2xl animate-scale-in">
            {/* Header */}
            <div className="sticky top-0 bg-white border-b border-gray-200 px-6 py-4 flex items-center justify-between">
              <div>
                <h3 className="text-lg font-semibold text-gray-800">Cadastrar Novo Usuário</h3>
                <p className="text-xs text-gray-500 mt-1">Preencha os dados do novo Usuário</p>
              </div>
              <button
                onClick={handleCloseModal}
                disabled={submitting}
                className="text-gray-400 hover:text-gray-600 transition-colors disabled:opacity-50"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {/* Form */}
            <form onSubmit={handleCreateUser} className="p-6 space-y-4">
              {/* Usuário */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Usuário <span className="text-error-600">*</span>
                </label>
                <input
                  type="text"
                  value={formData.username}
                  onChange={(e) => setFormData({ ...formData, username: e.target.value })}
                  className={`w-full px-3 py-2 border rounded-lg text-sm focus:outline-none focus:ring-2 transition-all ${
                    formErrors.username
                      ? 'border-error-300 focus:ring-error-500'
                      : 'border-gray-300 focus:ring-primary-500'
                  }`}
                  placeholder="usuario123"
                  disabled={submitting}
                />
                {formErrors.username && (
                  <p className="mt-1 text-xs text-error-600">{formErrors.username}</p>
                )}
              </div>

              {/* Password */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Senha <span className="text-error-600">*</span>
                </label>
                <div className="relative">
                  <input
                    type={showPassword ? 'text' : 'password'}
                    value={formData.password}
                    onChange={(e) => setFormData({ ...formData, password: e.target.value })}
                    className={`w-full px-3 py-2 pr-10 border rounded-lg text-sm focus:outline-none focus:ring-2 transition-all ${
                      formErrors.password
                        ? 'border-error-300 focus:ring-error-500'
                        : 'border-gray-300 focus:ring-primary-500'
                    }`}
                    placeholder="******"
                    disabled={submitting}
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword(!showPassword)}
                    className="absolute right-3 top-1/2 -translate-y-1/2 text-gray-400 hover:text-gray-600"
                  >
                    {showPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                  </button>
                </div>
                {formErrors.password && (
                  <p className="mt-1 text-xs text-error-600">{formErrors.password}</p>
                )}
              </div>

              {/* Confirm Password */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Confirmar Senha <span className="text-error-600">*</span>
                </label>
                <div className="relative">
                  <input
                    type={showConfirmPassword ? 'text' : 'password'}
                    value={formData.confirmPassword}
                    onChange={(e) => setFormData({ ...formData, confirmPassword: e.target.value })}
                    className={`w-full px-3 py-2 pr-10 border rounded-lg text-sm focus:outline-none focus:ring-2 transition-all ${
                      formErrors.confirmPassword
                        ? 'border-error-300 focus:ring-error-500'
                        : 'border-gray-300 focus:ring-primary-500'
                    }`}
                    placeholder="******"
                    disabled={submitting}
                  />
                  <button
                    type="button"
                    onClick={() => setShowConfirmPassword(!showConfirmPassword)}
                    className="absolute right-3 top-1/2 -translate-y-1/2 text-gray-400 hover:text-gray-600"
                  >
                    {showConfirmPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                  </button>
                </div>
                {formErrors.confirmPassword && (
                  <p className="mt-1 text-xs text-error-600">{formErrors.confirmPassword}</p>
                )}
              </div>

              {/* Full Name */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Nome Completo <span className="text-error-600">*</span>
                </label>
                <input
                  type="text"
                  value={formData.fullName}
                  onChange={(e) => setFormData({ ...formData, fullName: e.target.value })}
                  className={`w-full px-3 py-2 border rounded-lg text-sm focus:outline-none focus:ring-2 transition-all ${
                    formErrors.fullName
                      ? 'border-error-300 focus:ring-error-500'
                      : 'border-gray-300 focus:ring-primary-500'
                  }`}
                  placeholder="Joào da Silva"
                  disabled={submitting}
                />
                {formErrors.fullName && (
                  <p className="mt-1 text-xs text-error-600">{formErrors.fullName}</p>
                )}
              </div>

              {/* Email */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Email
                </label>
                <input
                  type="email"
                  value={formData.email}
                  onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                  className={`w-full px-3 py-2 border rounded-lg text-sm focus:outline-none focus:ring-2 transition-all ${
                    formErrors.email
                      ? 'border-error-300 focus:ring-error-500'
                      : 'border-gray-300 focus:ring-primary-500'
                  }`}
                  placeholder="usuario@exemplo.com"
                  disabled={submitting}
                />
                {formErrors.email && (
                  <p className="mt-1 text-xs text-error-600">{formErrors.email}</p>
                )}
              </div>

              {/* Role/Perfil */}
              <div>
                <label htmlFor="role" className="block text-sm font-medium text-gray-700 mb-2">
                  Perfil *
                </label>
                <select
                  id="role"
                  value={formData.role}
                  onChange={(e) => setFormData({ ...formData, role: e.target.value })}
                  className={`w-full px-3 py-2 border rounded-lg text-sm focus:outline-none focus:ring-2 transition-all ${
                    formErrors.role
                      ? 'border-error-300 focus:ring-error-500'
                      : 'border-gray-300 focus:ring-primary-500'
                  }`}
                  disabled={submitting}
                >
                  <option value="">Selecione o perfil</option>
                  {getAvailableRoles().map(role => (
                    <option key={role.value} value={role.value}>
                      {role.label}
                    </option>
                  ))}
                </select>
                {formErrors.role && (
                  <p className="mt-1 text-xs text-error-600">{formErrors.role}</p>
                )}
                <p className="mt-1 text-xs text-gray-500">
                  {currentUser?.isAdminMaster
                    ? 'Você pode criar Administrador, Operador de Saída, Operador de Entrada ou Operador Geral'
                    : 'Você pode criar Operador de Saída, Operador de Entrada ou Operador Geral'}
                </p>
              </div>

              {/* Actions */}
              <div className="flex items-center gap-3 pt-4 border-t border-gray-200">
                <button
                  type="button"
                  onClick={handleCloseModal}
                  disabled={submitting}
                  className="flex-1 px-4 py-2 border border-gray-300 text-gray-700 rounded-lg hover:bg-gray-50 transition-colors disabled:opacity-50"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="flex-1 px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600 transition-colors disabled:opacity-50 flex items-center justify-center gap-2"
                >
                  {submitting ? (
                    <>
                      <div className="w-4 h-4 border-2 border-white border-t-transparent rounded-full animate-spin"></div>
                      <span>Cadastrando...</span>
                    </>
                  ) : (
                    <>
                      <UserPlus className="w-4 h-4" />
                      <span>Cadastrar</span>
                    </>
                  )}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
      
      {/* Modal de Editar Usuário */}
      {showEditModal && editingUser && (
        <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4 animate-fade-in">
          <div className="bg-white rounded-xl max-w-md w-full max-h-[90vh] overflow-y-auto shadow-2xl animate-scale-in">
            {/* Header */}
            <div className="sticky top-0 bg-white border-b border-gray-200 px-6 py-4 flex items-center justify-between">
              <div>
                <h3 className="text-lg font-semibold text-gray-800">Editar Usuário</h3>
                <p className="text-xs text-gray-500 mt-1">Editar dados de <strong>{editingUser.username}</strong></p>
              </div>
              <button
                onClick={closeEditModal}
                disabled={submitting}
                className="text-gray-400 hover:text-gray-600 transition-colors disabled:opacity-50"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {/* Form */}
            <form onSubmit={handleEditUser} className="p-6 space-y-4">
              {/* Full Name */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Nome Completo <span className="text-error-600">*</span>
                </label>
                <input
                  type="text"
                  value={editFormData.fullName}
                  onChange={(e) => setEditFormData({ ...editFormData, fullName: e.target.value })}
                  className={`w-full px-3 py-2 border rounded-lg text-sm focus:outline-none focus:ring-2 transition-all ${
                    editFormErrors.fullName
                      ? 'border-error-300 focus:ring-error-500'
                      : 'border-gray-300 focus:ring-primary-500'
                  }`}
                  placeholder="Joào da Silva"
                  disabled={submitting}
                />
                {editFormErrors.fullName && (
                  <p className="mt-1 text-xs text-error-600">{editFormErrors.fullName}</p>
                )}
              </div>

              {/* Email */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Email
                </label>
                <input
                  type="email"
                  value={editFormData.email}
                  onChange={(e) => setEditFormData({ ...editFormData, email: e.target.value })}
                  className={`w-full px-3 py-2 border rounded-lg text-sm focus:outline-none focus:ring-2 transition-all ${
                    editFormErrors.email
                      ? 'border-error-300 focus:ring-error-500'
                      : 'border-gray-300 focus:ring-primary-500'
                  }`}
                  placeholder="usuario@exemplo.com"
                  disabled={submitting}
                />
                {editFormErrors.email && (
                  <p className="mt-1 text-xs text-error-600">{editFormErrors.email}</p>
                )}
              </div>

              {/* Role/Perfil */}
              <div>
                <label htmlFor="role" className="block text-sm font-medium text-gray-700 mb-2">
                  Perfil *
                </label>
                <select
                  id="role"
                  value={editFormData.role}
                  onChange={(e) => setEditFormData({ ...editFormData, role: e.target.value })}
                  className={`w-full px-3 py-2 border rounded-lg text-sm focus:outline-none focus:ring-2 transition-all ${
                    editFormErrors.role
                      ? 'border-error-300 focus:ring-error-500'
                      : 'border-gray-300 focus:ring-primary-500'
                  }`}
                  disabled={submitting}
                >
                  <option value="">Selecione...</option>
                  {getAvailableRoles().map(role => (
                    <option key={role.value} value={role.value}>
                      {role.label}
                    </option>
                  ))}
                </select>
                {editFormErrors.role && (
                  <p className="mt-1 text-xs text-error-600">{editFormErrors.role}</p>
                )}
              </div>

              {/* Info Box */}
              <div className="p-3 bg-gray-50 rounded-lg border border-gray-200">
                <p className="text-xs text-gray-600 mb-2">
                  <strong>Informações do Usuário:</strong>
                </p>
                <div className="space-y-1 text-xs text-gray-600">
                  <p>Username: <strong>{editingUser.username}</strong></p>
                  <p>Criado em: <strong>{new Date(editingUser.createdAt).toLocaleDateString('pt-BR')}</strong></p>
                  <p>Status: <strong className={editingUser.isActive ? 'text-success-600' : 'text-error-600'}>
                    {editingUser.isActive ? 'Ativo' : 'Bloqueado'}
                  </strong></p>
                </div>
              </div>

              {/* Actions */}
              <div className="flex items-center gap-3 pt-4 border-t border-gray-200">
                <button
                  type="button"
                  onClick={closeEditModal}
                  disabled={submitting}
                  className="flex-1 px-4 py-2 border border-gray-300 text-gray-700 rounded-lg hover:bg-gray-50 transition-colors disabled:opacity-50"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="flex-1 px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600 transition-colors disabled:opacity-50 flex items-center justify-center gap-2"
                >
                  {submitting ? (
                    <>
                      <div className="w-4 h-4 border-2 border-white border-t-transparent rounded-full animate-spin"></div>
                      <span>Salvando...</span>
                    </>
                  ) : (
                    <>
                      <CheckCircle className="w-4 h-4" />
                      <span>Salvar Alterações</span>
                    </>
                  )}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal: resultado do reset de senha */}
      {resetTargetUser && (
        <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4">
          <div className="bg-white rounded-2xl shadow-2xl w-full max-w-sm overflow-hidden">
            {/* Header */}
            <div className="flex items-center justify-between px-6 py-4 border-b border-gray-200 bg-warning-50">
              <div className="flex items-center gap-2">
                <KeyRound className="w-5 h-5 text-warning-600" />
                <h3 className="text-base font-semibold text-dark-900">Reset de senha</h3>
              </div>
              <button
                onClick={() => { setResetTargetUser(null); setResetTempPassword(null); }}
                className="p-1 text-gray-400 hover:text-gray-600 rounded-lg transition-colors"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="p-6">
              {resetLoading ? (
                <div className="flex flex-col items-center gap-3 py-4">
                  <div className="w-8 h-8 border-2 border-primary-500 border-t-transparent rounded-full animate-spin" />
                  <p className="text-sm text-dark-500">Gerando senha temporária...</p>
                </div>
              ) : resetTempPassword ? (
                <>
                  <p className="mb-4 text-sm text-dark-600">
                    Senha temporária gerada para{' '}
                    <span className="font-semibold text-dark-900">{resetTargetUser.username}</span>.
                    Repasse esta senha ao usuário — ele será obrigado a trocá-la no próximo login.
                  </p>

                  {/* Senha em destaque */}
                  <div className="flex items-center gap-2 rounded-xl bg-dark-50 border border-dark-200 px-4 py-3 mb-4">
                    <span className="flex-1 font-mono text-lg font-bold tracking-widest text-dark-900 select-all">
                      {resetTempPassword}
                    </span>
                    <button
                      type="button"
                      onClick={handleCopyPassword}
                      className="p-2 rounded-lg text-dark-400 hover:text-primary-600 hover:bg-primary-50 transition-all"
                      title="Copiar senha"
                    >
                      {copied ? <Check className="w-4 h-4 text-success-600" /> : <Copy className="w-4 h-4" />}
                    </button>
                  </div>

                  <p className="text-xs text-dark-400">
                    Esta senha não será exibida novamente após fechar esta janela.
                  </p>

                  <button
                    type="button"
                    onClick={() => { setResetTargetUser(null); setResetTempPassword(null); }}
                    className="mt-5 w-full rounded-xl bg-primary-500 px-4 py-2.5 text-sm font-semibold text-dark-950 hover:bg-primary-600 transition-colors"
                  >
                    Fechar
                  </button>
                </>
              ) : null}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
