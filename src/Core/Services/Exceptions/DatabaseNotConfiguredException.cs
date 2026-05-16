namespace comandasXml.Services.Exceptions
{
    /// <summary>
    /// Lançada quando nenhuma configuração válida de banco de dados é encontrada.
    /// Sinaliza para o IPCManager retornar DB_NOT_CONFIGURED ao frontend,
    /// que exibirá uma mensagem amigável ao usuário.
    /// </summary>
    public class DatabaseNotConfiguredException : Exception
    {
        public DatabaseNotConfiguredException()
            : base("Banco de dados não configurado. Acesse a área administrativa para configurar a conexão.") { }

        public DatabaseNotConfiguredException(string message)
            : base(message) { }

        public DatabaseNotConfiguredException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
