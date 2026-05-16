using comandasXml.Services;
using comandasXml.Constants;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço de autorização baseado em roles
    /// </summary>
    public class AuthorizationService
    {
        /// <summary>
        /// Resultado de uma verificação de autorização
        /// </summary>
        public class AuthorizationResult
        {
            public bool IsAuthorized { get; set; }
            public string? ErrorMessage { get; set; }
            public string? ErrorCode { get; set; }

            public static AuthorizationResult Success()
            {
                return new AuthorizationResult { IsAuthorized = true };
            }

            public static AuthorizationResult Fail(string errorMessage, string errorCode)
            {
                return new AuthorizationResult
                {
                    IsAuthorized = false,
                    ErrorMessage = errorMessage,
                    ErrorCode = errorCode
                };
            }
        }

        /// <summary>
        /// Verifica se o usuário pode criar outro usuário com determinada role
        /// </summary>
        public AuthorizationResult CanCreateUser(UserInfo currentUser, string targetRole)
        {
            // Verificar se usuário está ativo
            if (!currentUser.IsActive)
            {
                return AuthorizationResult.Fail(
                    "Usuário inativo não pode criar outros usuários",
                    "USER_INACTIVE"
                );
            }

            // Validar role de destino
            if (!IsValidRole(targetRole))
            {
                return AuthorizationResult.Fail(
                    $"Role inválida: {targetRole}",
                    "INVALID_ROLE"
                );
            }

            // ADMIN_MASTER pode criar qualquer role
            if (currentUser.IsAdminMaster)
            {
                // ADMIN_MASTER pode criar ADMIN, OPERADOR_SAIDA, OPERADOR_ENTRADA, OPERADOR_GERAL
                    // Mas NÃO pode criar outro ADMIN_MASTER (garantido pelo banco)
                    if (targetRole == UserRoles.ADMIN_MASTER)
                    {
                        return AuthorizationResult.Fail(
                            "Não é possível criar outro ADMIN_MASTER. Apenas um pode existir não sistema.",
                            "ADMIN_MASTER_ALREADY_EXISTS"
                        );
                    }
                    return AuthorizationResult.Success();
                }

                // ADMIN pode criar operadores
                if (currentUser.IsAdmin)
                {
                    if (targetRole == UserRoles.ADMIN_MASTER || targetRole == UserRoles.ADMIN)
                    {
                        return AuthorizationResult.Fail(
                            "Usuários ADMIN não podem criar outros administradores. Apenas ADMIN_MASTER pode.",
                            "INSUFFICIENT_PERMISSIONS"
                        );
                    }

                    if (targetRole == UserRoles.OPERADOR_SAIDA || targetRole == UserRoles.OPERADOR_ENTRADA || targetRole == UserRoles.OPERADOR_GERAL)
                    {
                        return AuthorizationResult.Success();
                    }

                    return AuthorizationResult.Fail(
                        $"Usuários ADMIN não podem criar usuários com role {targetRole}",
                        "INSUFFICIENT_PERMISSIONS"
                    );
                }

                // Operadores não podem criar usuários
            return AuthorizationResult.Fail(
                "Você não tem permissão para criar usuários. Apenas administradores podem.",
                "INSUFFICIENT_PERMISSIONS"
            );
        }

        /// <summary>
        /// Verifica se o usuário pode editar outro usuário
        /// </summary>
        public AuthorizationResult CanEditUser(UserInfo currentUser, UserInfo targetUser)
        {
            // Verificar se usuário está ativo
            if (!currentUser.IsActive)
            {
                return AuthorizationResult.Fail(
                    "Usuário inativo não pode editar outros usuários",
                    "USER_INACTIVE"
                );
            }

            // Ninguém pode editar o ADMIN_MASTER
            if (targetUser.IsAdminMaster)
            {
                return AuthorizationResult.Fail(
                    "ADMIN_MASTER não pode ser editado",
                    "ADMIN_MASTER_PROTECTED"
                );
            }

            // ADMIN_MASTER pode editar qualquer usuário
            if (currentUser.IsAdminMaster)
            {
                return AuthorizationResult.Success();
            }

            // ADMIN pode editar operadores
            if (currentUser.IsAdmin)
            {
                if (targetUser.IsAdmin || targetUser.IsAdminMaster)
                {
                    return AuthorizationResult.Fail(
                        "Usuários ADMIN não podem editar outros administradores",
                        "INSUFFICIENT_PERMISSIONS"
                    );
                }

                if (targetUser.IsOperadorSaida || targetUser.IsOperadorEntrada || targetUser.IsOperadorGeral)
                {
                    return AuthorizationResult.Success();
                }
            }

            // Operadores não podem editar usuários
            return AuthorizationResult.Fail(
                "Você não tem permissão para editar usuários",
                "INSUFFICIENT_PERMISSIONS"
            );
        }

        /// <summary>
        /// Verifica se o usuário pode bloquear/desbloquear outro usuário
        /// </summary>
        public AuthorizationResult CanToggleUserStatus(UserInfo currentUser, UserInfo targetUser)
        {
            // Verificar se usuário está ativo
            if (!currentUser.IsActive)
            {
                return AuthorizationResult.Fail(
                    "Usuário inativo não pode bloquear/desbloquear outros usuários",
                    "USER_INACTIVE"
                );
            }

            // Ninguém pode bloquear o ADMIN_MASTER
            if (targetUser.IsAdminMaster)
            {
                return AuthorizationResult.Fail(
                    "ADMIN_MASTER não pode ser bloqueado",
                    "ADMIN_MASTER_PROTECTED"
                );
            }

            // Usuário não pode bloquear a si mesmo
            if (currentUser.Id == targetUser.Id)
            {
                return AuthorizationResult.Fail(
                    "Você não pode bloquear/desbloquear sua própria conta",
                    "CANNOT_BLOCK_SELF"
                );
            }

            // ADMIN_MASTER pode bloquear qualquer usuário
            if (currentUser.IsAdminMaster)
            {
                return AuthorizationResult.Success();
            }

            // ADMIN pode bloquear operadores
            if (currentUser.IsAdmin)
            {
                if (targetUser.IsAdmin || targetUser.IsAdminMaster)
                {
                    return AuthorizationResult.Fail(
                        "Usuários ADMIN não podem bloquear outros administradores",
                        "INSUFFICIENT_PERMISSIONS"
                    );
                }

                if (targetUser.IsOperadorSaida || targetUser.IsOperadorEntrada || targetUser.IsOperadorGeral)
                {
                    return AuthorizationResult.Success();
                }
            }

            // Operadores não podem bloquear usuários
            return AuthorizationResult.Fail(
                "Você não tem permissão para bloquear/desbloquear usuários",
                "INSUFFICIENT_PERMISSIONS"
            );
        }

        /// <summary>
        /// Verifica se o usuário pode deletar outro usuário
        /// </summary>
        public AuthorizationResult CanDeleteUser(UserInfo currentUser, UserInfo targetUser)
        {
            // Verificar se usuário está ativo
            if (!currentUser.IsActive)
            {
                return AuthorizationResult.Fail(
                    "Usuário inativo não pode deletar outros usuários",
                    "USER_INACTIVE"
                );
            }

            // Ninguém pode deletar o ADMIN_MASTER
            if (targetUser.IsAdminMaster)
            {
                return AuthorizationResult.Fail(
                    "ADMIN_MASTER não pode ser deletado",
                    "ADMIN_MASTER_PROTECTED"
                );
            }

            // Usuário não pode deletar a si mesmo
            if (currentUser.Id == targetUser.Id)
            {
                return AuthorizationResult.Fail(
                    "Você não pode deletar sua própria conta",
                    "CANNOT_DELETE_SELF"
                );
            }

            // Apenas ADMIN_MASTER pode deletar usuários
            if (currentUser.IsAdminMaster)
            {
                return AuthorizationResult.Success();
            }

            return AuthorizationResult.Fail(
                "Apenas ADMIN_MASTER pode deletar usuários",
                "INSUFFICIENT_PERMISSIONS"
            );
        }

        /// <summary>
        /// Verifica se o usuário pode listar usuários
        /// </summary>
        public AuthorizationResult CanListUsers(UserInfo currentUser)
        {
            // Verificar se usuário está ativo
            if (!currentUser.IsActive)
            {
                return AuthorizationResult.Fail(
                    "Usuário inativo não pode listar usuários",
                    "USER_INACTIVE"
                );
            }

            // Apenas administradores podem listar usuários
            if (currentUser.IsAdmin || currentUser.IsAdminMaster)
            {
                return AuthorizationResult.Success();
            }

            return AuthorizationResult.Fail(
                "Você não tem permissão para listar usuários",
                "INSUFFICIENT_PERMISSIONS"
            );
        }

        /// <summary>
        /// Obtém uma descrição das permissões do usuário
        /// </summary>
        public string GetUserPermissionsDescription(UserInfo user)
        {
            if (user.IsAdminMaster)
            {
                return "Administrador Master: Acesso total ao sistema, pode criar e gerenciar todos os usuários (exceto criar outro ADMIN_MASTER).";
            }

            if (user.IsAdmin)
            {
                return "Administrador: Pode criar e gerenciar Operadores de Saída, Entrada e Geral. Não pode gerenciar outros administradores.";
            }

            if (user.IsOperadorSaida)
            {
                return "Operador de Saída: Pode liberar comandas não terminal de saída. Não pode gerenciar usuários.";
            }

            if (user.IsOperadorEntrada)
            {
                return "Operador de Entrada: Pode bloquear comandas não terminal de entrada. Não pode gerenciar usuários.";
            }

            if (user.IsOperadorGeral)
            {
                return "Operador Geral: Pode liberar e bloquear comandas em ambos os terminais. Não pode gerenciar usuários.";
            }

            return "Sem permissões definidas.";
        }

        /// <summary>
        /// Verifica se uma role é válida
        /// </summary>
        private bool IsValidRole(string role)
        {
            return UserRoles.IsValidRole(role);
        }
    }
}

