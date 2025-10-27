using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MailKit.Net.Smtp;
using MimeKit;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ZoneWatcher
{
    public class ConfigData
    {
        public int Tolerance { get; set; } = 10;
        public int IntervalMs { get; set; } = 1000;
        public System.Drawing.Rectangle? Zone { get; set; } = null;
        public string OutputDirectory { get; set; } = "";
        public bool ZoneVisible { get; set; } = true;
        public string EmailRecipient { get; set; } = "example@gmail.com";
        public bool SendEmail { get; set; } = true;
        public string EmailSubject { get; set; } = "ZoneWatcher - Capture détectée";
        public string SmtpUser { get; set; }
        public string SmtpPass { get; set; }
        public string SmtpHost { get; set; }
        public int SmtpPort { get; set; } = 587;
        public string SmtpFrom { get; set; }
    }
    
    public partial class MainWindow : Window
    {
        private ConfigData config = new();
        private string configPath;
        private bool _isLoading = true;
        private CancellationTokenSource? cts;
        private Process? caffeinateProc;

        public MainWindow()
        {
            InitializeComponent();

            var cfgDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZoneWatcher");
            Directory.CreateDirectory(cfgDir);
            configPath = Path.Combine(cfgDir, "config.json");

            LoadConfig();

            // wire events safely
            SliderTolerance.PropertyChanged += (_, __) => { if (!_isLoading) OnToleranceChanged(); };
            SliderInterval.PropertyChanged += (_, __) => { if (!_isLoading) OnIntervalChanged(); };

            ChkSendEmail.Checked += (_, __) => { if (!_isLoading) SaveConfig(); };
            ChkSendEmail.Unchecked += (_, __) => { if (!_isLoading) SaveConfig(); };

            TxtEmail.GetObservable(TextBox.TextProperty).Subscribe(_ => { if (!_isLoading) SaveConfig(); });
            TxtSubject.GetObservable(TextBox.TextProperty).Subscribe(_ => { if (!_isLoading) SaveConfig(); });

            ApplyConfigToUI();
            _isLoading = false;
        }

        private void LoadConfig()
        {
            try
            {
                if (File.Exists(configPath))
                {
                    var json = File.ReadAllText(configPath);
                    var loaded = JsonSerializer.Deserialize<ConfigData>(json);
                    if (loaded != null) config = loaded;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("LoadConfig error: " + ex.Message);
            }
        }

        private void SaveConfig()
        {
            try
            {
                // update from UI
                config.Tolerance = (int)SliderTolerance.Value;
                config.IntervalMs = (int)SliderInterval.Value;
                config.OutputDirectory = TxtOutput.Text;
                config.SendEmail = ChkSendEmail.IsChecked ?? false;
                config.EmailRecipient = TxtEmail.Text;
                config.EmailSubject = TxtSubject.Text;

                var dir = Path.GetDirectoryName(configPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(configPath, JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
                Console.WriteLine("Config saved");
            }
            catch (Exception ex)
            {
                Console.WriteLine("SaveConfig error: " + ex.Message);
            }
        }

        private void ApplyConfigToUI()
        {
            _isLoading = true;
            SliderTolerance.Value = config.Tolerance;
            SliderInterval.Value = config.IntervalMs;
            TxtOutput.Text = string.IsNullOrWhiteSpace(config.OutputDirectory) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ZoneWatcher") : config.OutputDirectory;
            ChkZoneVisible.IsChecked = config.ZoneVisible;
            ChkSendEmail.IsChecked = config.SendEmail;
            TxtEmail.Text = config.EmailRecipient;
            TxtSubject.Text = config.EmailSubject;
            TxtTolerance.Text = ((int)SliderTolerance.Value).ToString();
            TxtInterval.Text = ((int)SliderInterval.Value).ToString();
            _isLoading = false;
        }

        private void OnToleranceChanged()
        {
            TxtTolerance.Text = ((int)SliderTolerance.Value).ToString();
            SaveConfig();
        }

        private void OnIntervalChanged()
        {
            TxtInterval.Text = ((int)SliderInterval.Value).ToString();
            SaveConfig();
        }

        private async void OnSelect(object? sender, RoutedEventArgs e)
        {
            // open selection overlay
            var sel = new SelectionWindow();
            var res = await sel.ShowDialog<PixelRect?>(this);
            if (res != null)
            {
                config.Zone = new SixLabors.ImageSharp.Rectangle(res.Value.X, res.Value.Y, res.Value.Width, res.Value.Height);
                SaveConfig();
                if (ChkZoneVisible.IsChecked == true)
                {
                    // TODO: show overlay persistent marker if desired
                }
            }
        }

        private async void OnRecToggle(object? sender, RoutedEventArgs e)
        {
            if (BtnRec.IsChecked == true)
            {
                if (config.Zone == null)
                {
                    await MessageBox("Sélectionnez d'abord une zone.");
                    BtnRec.IsChecked = false;
                    return;
                }

                BtnRec.Content = "Stop";
                RecIndicator.Fill = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.Red);
                RecIndicator.IsVisible = true;

                cts = new CancellationTokenSource();
                StartPreventSleep();
                _ = StartLoop(cts.Token);
            }
            else
            {
                BtnRec.Content = "Rec";
                RecIndicator.IsVisible = false;
                StopRecording();
            }
        }

        private void StartPreventSleep()
        {
            // macOS: use caffeinate to prevent sleep while recording
            try
            {
                caffeinateProc = new Process();
                caffeinateProc.StartInfo.FileName = "caffeinate";
                caffeinateProc.StartInfo.Arguments = "-dims"; // prevent display and idle sleep
                caffeinateProc.StartInfo.UseShellExecute = false;
                caffeinateProc.Start();
            }
            catch (Exception ex) { Console.WriteLine("caffeinate failed: " + ex.Message); }
        }

        private void StopPreventSleep()
        {
            try
            {
                if (caffeinateProc != null && !caffeinateProc.HasExited)
                {
                    caffeinateProc.Kill();
                    caffeinateProc.Dispose();
                    caffeinateProc = null;
                }
            }
            catch { }
        }

        private void StopRecording()
        {
            cts?.Cancel();
            cts = null;
            StopPreventSleep();
        }

        private async Task StartLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (config.Zone == null) break;
                    var rect = config.Zone.Value;
                    var file = Path.Combine(Path.GetTempPath(), $"zw_{DateTime.Now:yyyyMMdd_HHmmssfff}.png");

                    // use built-in macOS screencapture tool
                    var args = $"-R{rect.X},{rect.Y},{rect.Width},{rect.Height} \"{file}\"";
                    var p = Process.Start(new ProcessStartInfo("screencapture", args) { UseShellExecute = false });
                    await p.WaitForExitAsync();

                    // load and compare to previous
                    await SaveDetectedAsync(file);
                }
                catch (Exception ex)
                {
                    TxtStatus.Text = "Erreur: " + ex.Message;
                }

                await Task.Delay(config.IntervalMs, token).ContinueWith(t => { });
            }
        }

        private string? lastSaved;
        private async Task SaveDetectedAsync(string file)
        {
            // compute diff simple
            using var img = Image.Load<Rgba32>(file);
            bool changed = true;
            if (lastSaved != null && File.Exists(lastSaved))
            {
                using var prev = Image.Load<Rgba32>(lastSaved);
                var diff = ComputeMeanDiff(prev, img);
                changed = diff > config.Tolerance;
            }

            if (changed)
            {
                var outDir = string.IsNullOrWhiteSpace(config.OutputDirectory) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ZoneWatcher") : config.OutputDirectory;
                Directory.CreateDirectory(outDir);
                var dest = Path.Combine(outDir, Path.GetFileName(file));
                File.Move(file, dest);
                lastSaved = dest;
                TxtLast.Text = $"Dernière détection : {DateTime.Now:HH:mm:ss}";
                if (config.SendEmail) await SendEmailAsync(dest);
            }
            else
            {
                // delete temp
                try { File.Delete(file); } catch { }
            }
        }

        private double ComputeMeanDiff(Image<Rgba32> a, Image<Rgba32> b)
        {
            if (a.Width != b.Width || a.Height != b.Height) return double.MaxValue;
            double sum = 0;
            for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
            {
                var p1 = a[x, y];
                var p2 = b[x, y];
                sum += Math.Abs(p1.R - p2.R);
                sum += Math.Abs(p1.G - p2.G);
                sum += Math.Abs(p1.B - p2.B);
            }

            double mean = sum / (a.Width * a.Height * 3.0);
            return mean; // 0..255
        }

        private async Task SendEmailAsync(string filePath)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse(string.IsNullOrWhiteSpace(config.SmtpFrom) ? config.SmtpUser : config.SmtpFrom));
                message.To.Add(MailboxAddress.Parse(config.EmailRecipient));
                message.Subject = config.EmailSubject ?? "ZoneWatcher - Capture";
                var body = new BodyBuilder { TextBody = $"Capture détectée {DateTime.Now}" };
                body.Attachments.Add(filePath);
                message.Body = body.ToMessageBody();

                using var client = new MailKit.Net.Smtp.SmtpClient();
                await client.ConnectAsync(config.SmtpHost, config.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(config.SmtpUser, config.SmtpPass);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                TxtStatus.Text = $"Email envoyé à {config.EmailRecipient}";
            }
            catch (Exception ex)
            {
                TxtStatus.Text = $"Erreur SMTP: {ex.Message}";
                Console.WriteLine("SMTP error: " + ex);
            }
        }

        private Task MessageBox(string text) => MessageBoxImpl(text);

        private async Task MessageBoxImpl(string text)
        {
            var d = new Window
            {
                Title = "Info",
                Width = 360,
                Height = 120,
                Content = new StackPanel
                {
                    Margin = new Thickness(12),
                    Children =
                    {
                        new TextBlock { Text = text },
                        new Button { Content = "OK", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, [!Button.CommandProperty] = null }
                    }
                }
            };
            await d.ShowDialog(this);
        }

        private void OnBrowse(object? sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog();
            var res = dlg.ShowAsync(this);
            res.ContinueWith(t =>
            {
                if (t.Result != null)
                {
                    Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        TxtOutput.Text = t.Result;
                        SaveConfig();
                    });
                }
            });
        }

        private void OnSettings(object? sender, RoutedEventArgs e)
        {
            var win = new SettingsWindow(config, configPath) { Owner = this };
            win.ShowDialog(this);
            // after settings closed, reload config in case changed
            LoadConfig();
            ApplyConfigToUI();
        }

        private void OnCredits(object? sender, RoutedEventArgs e)
        {
            MessageBox($"ZoneWatcher\nDéveloppé par Franck Rebato\n\nLicence MIT");
        }
    }
}
