namespace comandasXml.Models.AccessControl.Enums
{
    /// <summary>
    /// Tipo de comando enviado à controladora
    /// </summary>
    public enum TurnstileCommandType
    {
        /// <summary>Controle de relé</summary>
        Relay = 0,

        /// <summary>Controle de LED</summary>
        Led = 1,

        /// <summary>Envio de mensagem no display</summary>
        Display = 2,

        /// <summary>Keep-alive / heartbeat</summary>
        KeepAlive = 3,

        /// <summary>Consulta de status</summary>
        StatusQuery = 4
    }
}
