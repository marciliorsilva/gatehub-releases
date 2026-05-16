namespace comandasXml.Models.AccessControl.Enums
{
    /// <summary>
    /// Estado da conexão com a controladora
    /// </summary>
    public enum TurnstileConnectionState
    {
        /// <summary>Desconectado — nenhuma sessão ativa</summary>
        Disconnected = 0,

        /// <summary>Conectado apenas via UDP (consulta de status)</summary>
        UdpOnly = 1,

        /// <summary>TCP1 conectado (canal de comandos)</summary>
        Tcp1Connected = 2,

        /// <summary>TCP2 conectado (canal de monitoramento)</summary>
        Tcp2Connected = 3,

        /// <summary>Ambas as sessões TCP ativas</summary>
        FullyConnected = 4
    }
}
