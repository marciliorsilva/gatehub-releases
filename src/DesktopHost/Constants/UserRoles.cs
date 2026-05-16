namespace comandasXml.Constants
{
    /// <summary>
    /// Constantes de roles do sistema
    /// Centraliza definições para evitar hardcode
    /// </summary>
    public static class UserRoles
    {
        public const string ADMIN_MASTER = "ADMIN_MASTER";
        public const string ADMIN = "ADMIN";
        public const string OPERADOR_SAIDA = "OPERADOR_SAIDA";       // Antigo LIBERADOR - acesso ao terminal de saída
        public const string OPERADOR_ENTRADA = "OPERADOR_ENTRADA";   // Antigo BLOQUEADOR - acesso ao terminal de entrada
        public const string OPERADOR_GERAL = "OPERADOR_GERAL";       // Novo - acesso a ambos os terminais

        /// <summary>
        /// Roles que são consideradas administrativas
        /// </summary>
        public static readonly string[] AdministrativeRoles = new[]
        {
            ADMIN_MASTER,
            ADMIN
        };

        /// <summary>
        /// Roles operacionais (terminais)
        /// </summary>
        public static readonly string[] OperationalRoles = new[]
        {
            OPERADOR_SAIDA,
            OPERADOR_ENTRADA,
            OPERADOR_GERAL
        };

        /// <summary>
        /// Todas as roles válidas do sistema
        /// </summary>
        public static readonly string[] AllRoles = new[]
        {
            ADMIN_MASTER,
            ADMIN,
            OPERADOR_SAIDA,
            OPERADOR_ENTRADA,
            OPERADOR_GERAL
        };

        /// <summary>
        /// Verifica se uma role é válida
        /// </summary>
        public static bool IsValidRole(string role)
        {
            return AllRoles.Contains(role);
        }

        /// <summary>
        /// Verifica se uma role é administrativa
        /// </summary>
        public static bool IsAdministrative(string role)
        {
            return AdministrativeRoles.Contains(role);
        }

        /// <summary>
        /// Verifica se uma role é operacional
        /// </summary>
        public static bool IsOperational(string role)
        {
            return OperationalRoles.Contains(role);
        }
    }
}

