using Avalonia.Controls;
using Avalonia.Interactivity;
using System.IO;
using System.Text.Json;

namespace ZoneWatcher
{
    public partial class SettingsWindow : Window
    {
        private readonly ConfigData config;
        private readonly string configPath;

        public SettingsWindow(ConfigData currentConfig, string path)
        {
            InitializeComponent();
            config = currentConfig;
            configPath = path;

            TxtHost.Text = config.SmtpHost ?? "smtp.infomaniak.com";
            TxtPort.Text = config.SmtpPort.ToString();
            TxtUser.Text = config.SmtpUser ?? "noreply@vamigo.fr";
            TxtPass.Text = config.SmtpPass ?? "";
            TxtFrom.Text = config.SmtpFrom ?? "noreply@vamigo.fr";
        }

        private void BtnSave_Click(object? sender, RoutedEventArgs e)
        {
            config.SmtpHost = TxtHost.Text;
            config.SmtpPort = int.TryParse(TxtPort.Text, out var p) ? p : 587;
            config.SmtpUser = TxtUser.Text;
            config.SmtpPass = TxtPass.Text;
            config.SmtpFrom = TxtFrom.Text;

            File.WriteAllText(configPath, JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
            Close();
        }

        private void BtnCancel_Click(object? sender, RoutedEventArgs e) => Close();
    }
}
