using System.Drawing;
using System.Windows.Forms;

namespace comandasXml
{
    internal sealed class DependencyBootstrapForm : Form
    {
        private readonly Label _titleLabel;
        private readonly Label _messageLabel;
        private readonly ProgressBar _progressBar;

        public DependencyBootstrapForm()
        {
            Text = "MH Acesso - Preparando ambiente";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ControlBox = false;
            BackColor = Color.White;
            ClientSize = new Size(520, 220);

            _titleLabel = new Label
            {
                Text = "Preparando ambiente do sistema",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(24, 32),
                Size = new Size(472, 36)
            };

            _messageLabel = new Label
            {
                Text = "Verificando componentes...",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(24, 86),
                Size = new Size(472, 28)
            };

            _progressBar = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 35,
                Location = new Point(64, 136),
                Size = new Size(392, 18)
            };

            Controls.Add(_titleLabel);
            Controls.Add(_messageLabel);
            Controls.Add(_progressBar);
        }

        public void UpdateProgress(string message, int? percent)
        {
            if (InvokeRequired)
            {
                BeginInvoke(() => UpdateProgress(message, percent));
                return;
            }

            _messageLabel.Text = message;

            if (percent.HasValue)
            {
                _progressBar.Style = ProgressBarStyle.Continuous;
                _progressBar.MarqueeAnimationSpeed = 0;
                _progressBar.Value = Math.Clamp(percent.Value, _progressBar.Minimum, _progressBar.Maximum);
            }
            else
            {
                _progressBar.Style = ProgressBarStyle.Marquee;
                _progressBar.MarqueeAnimationSpeed = 35;
            }
        }
    }
}
