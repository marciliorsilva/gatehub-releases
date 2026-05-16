namespace comandasXml.Models
{
    /// <summary>
    /// Classificação do estado de saúde do banco de dados
    /// </summary>
    public enum DatabaseHealthState
    {
        /// <summary>Banco disponível e esquema válido</summary>
        Healthy,

        /// <summary>Banco disponivel, mas com alerta operacional que deve ser corrigido</summary>
        Degraded,

        /// <summary>Configuração ausente ou incompleta (sem connection string)</summary>
        MissingConfiguration,

        /// <summary>Servidor inacessível (rede, SQL Server parado, firewall)</summary>
        Unavailable,

        /// <summary>Timeout ao tentar conectar</summary>
        Timeout,

        /// <summary>Login/senha inválidos</summary>
        InvalidCredentials,

        /// <summary>Servidor acessível mas o banco não existe</summary>
        DatabaseNotFound,

        /// <summary>Banco existe mas faltam tabelas obrigatórias</summary>
        SchemaInvalid,

        /// <summary>Erro não classificado</summary>
        UnknownError
    }

    /// <summary>
    /// Resultado da verificação de saúde do banco de dados
    /// </summary>
    public class DatabaseHealthResult
    {
        public DatabaseHealthState State { get; set; } = DatabaseHealthState.UnknownError;

        /// <summary>True quando o banco pode ser usado sem bloquear a aplicação</summary>
        public bool IsHealthy => State == DatabaseHealthState.Healthy || State == DatabaseHealthState.Degraded;

        /// <summary>Mensagem legível para exibição ao usuário</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Detalhe técnico (stack trace reduzido, mensagem SQL, etc.)</summary>
        public string? TechnicalDetail { get; set; }

        /// <summary>Tabelas faltando (preenchido apenas quando State == SchemaInvalid)</summary>
        public List<string>? MissingTables { get; set; }

        /// <summary>True quando o indice unico de uso ativo da comanda existe.</summary>
        public bool? ComandaUsoActiveUniqueIndexExists { get; set; }

        /// <summary>Primeiras comandas com mais de um uso ativo, quando detectadas.</summary>
        public List<ComandaUsoDuplicateInfo>? DuplicateActiveComandaUsos { get; set; }
    }

    public class ComandaUsoDuplicateInfo
    {
        public int ComandaId { get; set; }
        public int Total { get; set; }
    }
}
