namespace comandasXml.Models.Enums
{
    /// <summary>
    /// Enum que define os tipos de origem de uma comanda.
    /// Indica como o cliente est identificado não estabelecimento.
    /// </summary>
    public enum TipoOrigemComanda
    {
        /// <summary>
        /// Cartão físico tradicional - cliente recebe um cartão numerado na entrada
        /// </summary>
        CartaoFisico = 1,

        /// <summary>
        /// Mesa fixa - cliente senta em uma mesa identificada
        /// </summary>
        Mesa = 2,

        /// <summary>
        /// QR Code dinmico - cliente escaneia QR code para abrir comanda digital
        /// </summary>
        QrCode = 3
    }
}
