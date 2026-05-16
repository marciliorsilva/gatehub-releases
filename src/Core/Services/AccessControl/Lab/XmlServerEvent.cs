namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>
    /// Representa um evento de negócio gerado pelo monitoramento da pasta XML.
    ///
    /// Cada evento corresponde a um arquivo XML processado que continha uma
    /// leitura de comanda (ID_COMANDA + EVENTO) do sistema de caixa.
    /// </summary>
    public class XmlServerEvent
    {
        /// <summary>Identificador sequencial do evento (auto-incremento em memória).</summary>
        public int Id { get; init; }

        /// <summary>Data/hora UTC em que o arquivo foi detectado e processado.</summary>
        public DateTime Timestamp { get; init; }

        /// <summary>Nome do arquivo XML (sem caminho completo).</summary>
        public string FileName { get; init; } = string.Empty;

        /// <summary>Número da comanda extraído do atributo ID_COMANDA.</summary>
        public string ComandaId { get; init; } = string.Empty;

        /// <summary>Valor bruto do campo EVENTO ("C", "L" ou outro).</summary>
        public string Evento { get; init; } = string.Empty;

        /// <summary>Texto legível do evento ("bloqueada", "liberada", "desconhecido").</summary>
        public string EventoText { get; init; } = string.Empty;

        /// <summary>Mensagem de negócio para exibição ao usuário.</summary>
        public string Message { get; init; } = string.Empty;

        /// <summary>True se o arquivo foi processado e excluído com sucesso.</summary>
        public bool Success { get; init; }

        /// <summary>Mensagem de erro caso o processamento tenha falhado (null se sucesso).</summary>
        public string? ErrorMessage { get; init; }
    }
}
