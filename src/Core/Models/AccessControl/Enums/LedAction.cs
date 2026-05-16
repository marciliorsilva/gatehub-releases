namespace comandasXml.Models.AccessControl.Enums
{
    /// <summary>
    /// Ação a ser executada em um LED da controladora
    /// </summary>
    public enum LedAction
    {
        /// <summary>Liga o LED</summary>
        TurnOn = 0,

        /// <summary>Desliga o LED</summary>
        TurnOff = 1,

        /// <summary>Faz o LED piscar</summary>
        Blink = 2
    }
}
