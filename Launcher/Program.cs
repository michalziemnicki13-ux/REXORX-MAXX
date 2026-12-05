using System.Diagnostics;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.ProcessBuilder;

namespace RexorxMaxx;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LauncherForm());
    }
}

internal sealed class LauncherForm : Form
{
    private readonly TextBox _username = new() { PlaceholderText = "Nazwa gracza (tryb offline)", Width = 260 };
    private readonly ComboBox _version = new() { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _ram = new() { Minimum = 2, Maximum = 16, Value = 4, Width = 80 };
    private readonly Button _play = new() { Text = "▶  URUCHOM MINECRAFT", Width = 260, Height = 48 };
    private readonly Label _status = new() { AutoSize = true, Text = "Gotowy. Wybierz wersję Minecrafta." };
    private readonly ProgressBar _progress = new() { Width = 420, Height = 16 };
    private bool _busy;

    public LauncherForm()
    {
        Text = "REXORX MAXX";
        Width = 560;
        Height = 420;
        MinimumSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(13, 14, 23);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        var title = new Label
        {
            Text = "REXORX MAXX",
            Font = new Font("Segoe UI", 25, FontStyle.Bold),
            ForeColor = Color.FromArgb(177, 80, 255),
            AutoSize = true,
            Location = new Point(32, 24)
        };
        var subtitle = new Label
        {
            Text = "Twój launcher Minecrafta",
            ForeColor = Color.Gainsboro,
            AutoSize = true,
            Location = new Point(36, 70)
        };
        var nameLabel = MakeLabel("Nazwa gracza", 36, 120);
        _username.Location = new Point(36, 148);
        _version.Items.AddRange(new object[] { "1.21.11", "1.21.10", "1.21.8", "1.21.4", "1.20.1" });
        _version.SelectedIndex = 0;
        var versionLabel = MakeLabel("Wersja Minecrafta", 36, 195);
        _version.Location = new Point(36, 222);
        var ramLabel = MakeLabel("RAM (GB)", 225, 195);
        _ram.Location = new Point(225, 222);
        _play.Location = new Point(36, 275);
        _play.BackColor = Color.FromArgb(111, 32, 190);
        _play.ForeColor = Color.White;
        _play.FlatStyle = FlatStyle.Flat;
        _play.FlatAppearance.BorderSize = 0;
        _play.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        _play.Click += async (_, _) => await LaunchAsync();
        _progress.Location = new Point(36, 340);
        _progress.Style = ProgressBarStyle.Marquee;
        _progress.MarqueeAnimationSpeed = 25;
        _progress.Visible = false;
        _status.Location = new Point(36, 365);
        _status.ForeColor = Color.LightGray;

        Controls.AddRange(new Control[] { title, subtitle, nameLabel, _username, versionLabel, _version, ramLabel, _ram, _play, _progress, _status });
    }

    private static Label MakeLabel(string text, int x, int y) =>
        new() { Text = text, AutoSize = true, ForeColor = Color.FromArgb(190, 190, 205), Location = new Point(x, y) };

    private async Task LaunchAsync()
    {
        if (_busy) return;
        var username = _username.Text.Trim();
        if (username.Length is < 3 or > 16 || username.Any(c => !char.IsLetterOrDigit(c) && c != '_'))
        {
            MessageBox.Show("Wpisz nazwę składającą się z 3–16 liter, cyfr lub znaku _. ", "REXORX MAXX", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _busy = true;
        _play.Enabled = false;
        _progress.Visible = true;
        try
        {
            _status.Text = "Przygotowywanie Minecrafta…";
            var gamePath = new MinecraftPath();
            var launcher = new MinecraftLauncher(gamePath);
            launcher.FileProgressChanged += (_, e) =>
            {
                if (IsDisposed) return;
                BeginInvoke(new Action(() => _status.Text = $"Pobieranie: {e.Name} ({e.ProgressedTasks}/{e.TotalTasks})"));
            };

            var version = _version.SelectedItem?.ToString() ?? "1.21.11";
            await launcher.InstallAsync(version);
            _status.Text = "Uruchamianie gry…";

            var options = new MLaunchOption
            {
                Session = MSession.CreateOfflineSession(username),
                MaximumRamMb = (int)_ram.Value * 1024
            };
            var process = await launcher.BuildProcessAsync(version, options);
            process.Start();
            _status.Text = "Minecraft został uruchomiony.";
        }
        catch (Exception ex)
        {
            _status.Text = "Nie udało się uruchomić Minecrafta.";
            MessageBox.Show("Wystąpił problem podczas uruchamiania:\n" + ex.Message, "REXORX MAXX", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _progress.Visible = false;
            _play.Enabled = true;
            _busy = false;
        }
    }
}