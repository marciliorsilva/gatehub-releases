using System.Text.Json;
using System.Windows.Forms;
using comandasXml.IPC;

namespace comandasXml.IPC.Handlers.AppSettings
{
    /// <summary>
    /// Handler para abrir seletor de pasta
    /// </summary>
    public class SelectFolderHandler : IIPCHandler
    {
        public string ActionName => "select-folder";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[SelectFolderHandler] Abrindo seletor de pasta");

                string? selectedPath = null;
                string? currentPath = null;

                // Tentar obter pasta atual do payload
                try
                {
                    var dataJson = message.Data?.ToString() ?? "{}";
                    var request = JsonSerializer.Deserialize<SelectFolderRequest>(dataJson);
                    currentPath = request?.CurrentPath;
                }
                catch { }

                // Usar Thread STA para o FolderBrowserDialog
                var thread = new Thread(() =>
                {
                    using var dialog = new FolderBrowserDialog
                    {
                        Description = "Selecione a pasta para salvar os XMLs das comandas",
                        ShowNewFolderButton = true,
                        UseDescriptionForTitle = true
                    };

                    if (!string.IsNullOrWhiteSpace(currentPath) && Directory.Exists(currentPath))
                    {
                        dialog.SelectedPath = currentPath;
                    }

                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        selectedPath = dialog.SelectedPath;
                        Console.WriteLine($"[SelectFolderHandler] Pasta selecionada: {selectedPath}");
                    }
                    else
                    {
                        Console.WriteLine("[SelectFolderHandler] Seleção cancelada");
                    }
                });

                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                thread.Join();

                await Task.CompletedTask;

                if (string.IsNullOrWhiteSpace(selectedPath))
                {
                    return IPCResponse.CreateError("Seleção cancelada", message.RequestId);
                }

                return IPCResponse.CreateSuccess(new
                {
                    path = selectedPath
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SelectFolderHandler] Erro: {ex.Message}");

                return IPCResponse.CreateError($"Erro ao abrir seletor de pasta: {ex.Message}", message.RequestId);
            }
        }

        private class SelectFolderRequest
        {
            public string? CurrentPath { get; set; }
        }
    }
}

