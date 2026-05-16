namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>
    /// Opções de configuração do Lab Mode para o módulo AccessControl.
    /// Quando Enabled = false, todo o tracing tem custo zero (early return imediato).
    /// </summary>
    public class TurnstileLabOptions
    {
        /// <summary>
        /// Ativa ou desativa o Lab Mode.
        /// Default: false — sem impacto algum no fluxo de produção.
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Número máximo de eventos mantidos no buffer FIFO.
        /// Quando o buffer estiver cheio, os eventos mais antigos são descartados.
        /// </summary>
        public int MaxEvents { get; set; } = 500;
    }
}
