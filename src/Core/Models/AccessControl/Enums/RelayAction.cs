namespace comandasXml.Models.AccessControl.Enums
{
    /// <summary>
    /// Ação a ser executada em um relé da controladora
    /// </summary>
    public enum RelayAction
    {
        /// <summary>Liga o relé indefinidamente</summary>
        TurnOn = 0,

        /// <summary>Desliga o relé</summary>
        TurnOff = 1,

        /// <summary>Liga o relé por um tempo determinado (ms)</summary>
        Timed = 2
    }
}
