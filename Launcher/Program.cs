using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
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

internal sealed partial class LauncherForm : Form
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };
    private const string Api = "https://api.modrinth.com/v2";
    private readonly TextBox _username = new() { PlaceholderText = "Nazwa gracza (konto offline)", Width = 220 };
    private readonly ComboBox _version = new() { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _ram = new() { Minimum = 2, Maximum = 16, Value = 4, Width = 70 };
    private readonly Button _play = new() { Text = "▶  URUCHOM MINECRAFT", Width = 230, Height = 43 };
    private readonly Label _launchStatus = new() { AutoSize = true, Text = "Wybierz wersję i uruchom grę." };
    private readonly ProgressBar _launchProgress = new() { Width = 400, Height = 16, Visible = false };
    private readonly TextBox _search = new() { Width = 300, PlaceholderText = "Wpisz nazwę moda lub paczki..." };
    private readonly ComboBox _type = new() { Width = 155, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _loader = new() { Width = 125, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DataGridView _results = new();
    private readonly Label _catalogStatus = new() { AutoSize = true, Text = "Wyszukaj projekt w katalogu Modrinth." };
    private readonly Button _searchButton = new() { Text = "Szukaj", Width = 90, Height = 32 };
    private readonly Button _installButton = new() { Text = "Pobierz i zainstaluj wybrany projekt", Width = 280, Height = 38, Enabled = false };
    private readonly ProgressBar _installProgress = new() { Width = 280, Height = 15, Visible = false };
    private readonly List<ProjectItem> _items = new();
    private bool _busy;

    public LauncherForm()
    {
        Text = "REXORX MAXX";
        Width = 1240;
        Height = 820;
        MinimumSize = new Size(980, 650);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        BackColor = Color.FromArgb(9, 10, 16);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var sidebar = new Panel { Dock = DockStyle.Left, Width = 224, BackColor = Color.FromArgb(17, 19, 29), Padding = new Padding(14, 18, 14, 14) };
        var brand = new Label { Text = "R  REXORX\n    MAXX", Dock = DockStyle.Top, Height = 92, ForeColor = Color.FromArgb(177, 75, 255), Font = new Font("Segoe UI", 22, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
        var tagline = new Label { Text = "PLAY. MOD. ENJOY.", Dock = DockStyle.Top, Height = 30, ForeColor = Color.FromArgb(155, 157, 177), Font = new Font("Segoe UI", 8, FontStyle.Bold), TextAlign = ContentAlignment.TopCenter };
        var navPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 330, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent, Padding = new Padding(0, 20, 0, 0) };
        var tabs = new TabControl { Dock = DockStyle.Fill, DrawMode = TabDrawMode.OwnerDrawFixed, ItemSize = new Size(1, 1), SizeMode = TabSizeMode.Fixed };
        var catalogTab = new TabPage("Katalog") { BackColor = Color.FromArgb(9, 10, 16), ForeColor = Color.White };
        var playTab = new TabPage("Minecraft Java") { BackColor = Color.FromArgb(9, 10, 16), ForeColor = Color.White };
        var horizonTab = new TabPage("Minecraft Horizon (Rust)") { BackColor = Color.FromArgb(9, 10, 16), ForeColor = Color.White };
        var accountsTab = new TabPage("Konta i profile") { BackColor = Color.FromArgb(9, 10, 16), ForeColor = Color.White };
        var installersTab = new TabPage("Instalatory") { BackColor = Color.FromArgb(9, 10, 16), ForeColor = Color.White };
        var installedFilesTab = new TabPage("Zainstalowane dodatki") { BackColor = Color.FromArgb(9, 10, 16), ForeColor = Color.White };
        tabs.TabPages.Add(catalogTab);
        tabs.TabPages.Add(playTab);
        tabs.TabPages.Add(horizonTab);
        tabs.TabPages.Add(accountsTab);
        tabs.TabPages.Add(installersTab);
        tabs.TabPages.Add(installedFilesTab);
        Button MakeNav(string caption, int index, bool selected = false)
        {
            var button = new Button { Text = caption, Width = 190, Height = 48, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(15, 0, 0, 0), FlatStyle = FlatStyle.Flat, BackColor = selected ? Color.FromArgb(77, 24, 132) : Color.FromArgb(17, 19, 29), ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 5, 0, 5), Cursor = Cursors.Hand };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (_, _) => { tabs.SelectedIndex = index; foreach (Control c in navPanel.Controls) if (c is Button b) b.BackColor = Color.FromArgb(17, 19, 29); button.BackColor = Color.FromArgb(77, 24, 132); };
            return button;
        }
        Button MakeCatalogNav(string caption, int typeIndex)
        {
            var button = new Button { Text = caption, Width = 190, Height = 46, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(15, 0, 0, 0), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(17, 19, 29), ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 4, 0, 4), Cursor = Cursors.Hand };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (_, _) => { tabs.SelectedIndex = 0; _type.SelectedIndex = typeIndex; foreach (Control c in navPanel.Controls) if (c is Button b) b.BackColor = Color.FromArgb(17, 19, 29); button.BackColor = Color.FromArgb(77, 24, 132); };
            return button;
        }
        navPanel.Controls.Add(MakeCatalogNav("✣   Mody", 0));
        navPanel.Controls.Add(MakeCatalogNav("◈   Resource Packi", 1));
        navPanel.Controls.Add(MakeCatalogNav("✧   Shadery", 2));
        navPanel.Controls.Add(MakeNav("▶   Minecraft Java", 1));
        navPanel.Controls.Add(MakeNav("✦   Horizon (Rust)", 2));
        navPanel.Controls.Add(MakeNav("◉   Konta i profile", 3));
        navPanel.Controls.Add(MakeNav("⚙   Instalatory", 4));
        navPanel.Controls.Add(MakeNav("▣   Zainstalowane", 5));
        var versionLabel = new Label { Text = "REXORX MAXX  •  v0.1", Dock = DockStyle.Bottom, Height = 34, ForeColor = Color.FromArgb(125, 127, 147), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8) };
        sidebar.Controls.Add(navPanel);
        sidebar.Controls.Add(tagline);
        sidebar.Controls.Add(brand);
        sidebar.Controls.Add(versionLabel);
        Controls.Add(tabs);
        Controls.Add(sidebar);
        BuildCatalogTab(catalogTab);
        BuildPlayTab(playTab);
        BuildHorizonTab(horizonTab);
        BuildAccountControls(accountsTab);
        BuildInstallerTab(installersTab);
        BuildInstalledFilesTab(installedFilesTab);
        InitializeDesktopShell();
    }

    private void BuildCatalogTab(TabPage tab)
    {
        var title = new Label { Text = "Odkrywaj modyfikacje", Font = new Font("Segoe UI", 25, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(28, 24) };
        var subtitle = new Label { Text = "Znajdź mody, paczki zasobów i shadery z katalogu Modrinth.", ForeColor = Color.FromArgb(165, 167, 185), AutoSize = true, Location = new Point(31, 69) };
        _search.Location = new Point(25, 105);
        _type.Items.AddRange(new object[] { "Mody", "Paczki zasobów", "Shadery" });
        _type.SelectedIndex = 0;
        _type.Location = new Point(340, 105);
        _loader.Items.AddRange(new object[] { "Fabric", "Forge", "NeoForge", "Quilt" });
        _loader.SelectedIndex = 0;
        _loader.Location = new Point(505, 105);
        _searchButton.Location = new Point(640, 104);
        _searchButton.BackColor = Color.FromArgb(111, 32, 190);
        _searchButton.ForeColor = Color.White;
        _searchButton.FlatStyle = FlatStyle.Flat;
        _searchButton.FlatAppearance.BorderSize = 0;
        _searchButton.Click += async (_, _) => await SearchAsync();
        _search.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SearchAsync(); } };

        _results.Location = new Point(25, 155);
        _results.Size = new Size(920, 390);
        _results.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _results.BackgroundColor = Color.FromArgb(23, 25, 38);
        _results.ForeColor = Color.White;
        _results.GridColor = Color.FromArgb(48, 50, 67);
        _results.BorderStyle = BorderStyle.None;
        _results.EnableHeadersVisualStyles = false;
        _results.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(45, 28, 67);
        _results.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _results.DefaultCellStyle.BackColor = Color.FromArgb(21, 23, 34);
        _results.DefaultCellStyle.ForeColor = Color.White;
        _results.DefaultCellStyle.SelectionBackColor = Color.FromArgb(85, 35, 130);
        _results.DefaultCellStyle.SelectionForeColor = Color.White;
        _results.RowHeadersVisible = false;
        _results.AllowUserToAddRows = false;
        _results.ReadOnly = true;
        _results.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _results.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _results.Columns.Add("title", "Projekt");
        _results.Columns.Add("description", "Opis");
        _results.Columns.Add("downloads", "Pobrania");
        _results.Columns[0].FillWeight = 24;
        _results.Columns[1].FillWeight = 58;
        _results.Columns[2].FillWeight = 14;
        _results.SelectionChanged += (_, _) => _installButton.Enabled = _results.SelectedRows.Count > 0 && !_busy;

        _installButton.Location = new Point(25, 565);
        _installButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _installButton.BackColor = Color.FromArgb(111, 32, 190);
        _installButton.ForeColor = Color.White;
        _installButton.FlatStyle = FlatStyle.Flat;
        _installButton.FlatAppearance.BorderSize = 0;
        _installButton.Click += async (_, _) => await InstallSelectedAsync();
        _installProgress.Location = new Point(325, 577);
        _installProgress.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _catalogStatus.Location = new Point(25, 615);
        _catalogStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _catalogStatus.ForeColor = Color.LightGray;
        tab.Controls.AddRange(new Control[] { title, subtitle, _search, _type, _loader, _searchButton, _results, _installButton, _installProgress, _catalogStatus });
        _loader.Visible = true;
        _type.SelectedIndexChanged += (_, _) => _loader.Visible = _type.SelectedIndex == 0;
    }

    private void BuildPlayTab(TabPage tab)
    {
        var title = new Label { Text = "Twój Minecraft", Font = new Font("Segoe UI", 27, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(30, 30) };
        var subtitle = new Label { Text = "Wybierz wersję, ustaw pamięć i uruchom grę.", ForeColor = Color.FromArgb(165, 167, 185), AutoSize = true, Location = new Point(34, 82) };
        var accountNote = MakeLabel("Aktywne konto i przełączanie kont znajdziesz w zakładce „Konta i profile”.", 36, 140);
        _version.Items.Add("Ładowanie wersji...");
        _version.SelectedIndex = 0;
        _ = LoadMinecraftVersionsAsync();
        var versionLabel = MakeLabel("Wersja Minecrafta", 36, 220);
        _version.Location = new Point(36, 248);
        var ramLabel = MakeLabel("RAM (GB)", 220, 220);
        _ram.Location = new Point(220, 248);
        _play.Location = new Point(36, 310);
        _play.BackColor = Color.FromArgb(111, 32, 190);
        _play.ForeColor = Color.White;
        _play.FlatStyle = FlatStyle.Flat;
        _play.FlatAppearance.BorderSize = 0;
        _play.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        _play.Click += async (_, _) => await LaunchAsync();
        _launchProgress.Location = new Point(36, 375);
        _launchProgress.Style = ProgressBarStyle.Marquee;
        _launchProgress.MarqueeAnimationSpeed = 25;
        _launchStatus.Location = new Point(36, 405);
        _launchStatus.ForeColor = Color.LightGray;
        var note = new Label { Text = "Wybierz zapisane konto i profil gry w zakładce „Konta i profile”. Instalatory Fabric, Forge, NeoForge, Quilt i OptiFine są dostępne w zakładce „Instalatory”.", ForeColor = Color.FromArgb(170, 170, 190), MaximumSize = new Size(750, 0), AutoSize = true, Location = new Point(36, 455) };
        tab.Controls.AddRange(new Control[] { title, subtitle, accountNote, versionLabel, _version, ramLabel, _ram, _play, _launchProgress, _launchStatus, note });
    }

    private Label? _horizonStatusLabel;

    private void BuildHorizonTab(TabPage tab)
    {
        var title = new Label
        {
            Text = "Minecraft Horizon",
            Font = new Font("Segoe UI", 29, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(32, 30)
        };
        var subtitle = new Label
        {
            Text = "Osobny tryb Minecrafta uruchamiany przez oficjalny launcher Horizon.",
            Font = new Font("Segoe UI", 11),
            ForeColor = Color.FromArgb(165, 167, 185),
            AutoSize = true,
            Location = new Point(36, 82)
        };
        var panel = new Panel
        {
            Location = new Point(32, 135),
            Size = new Size(800, 250),
            BackColor = Color.FromArgb(23, 25, 38),
            BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        var panelTitle = new Label
        {
            Text = "HORIZON  •  MINECRAFT W RUST",
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            ForeColor = Color.FromArgb(184, 91, 255),
            AutoSize = true,
            Location = new Point(24, 22)
        };
        var description = new Label
        {
            Text = "Horizon to osobny klient Minecraft Java 26.3 napisany w języku Rust.\nREXORX MAXX otworzy jego własny launcher, w którym instalujesz wersję,\nprzygotowujesz pliki gry i naciskasz Play.",
            Font = new Font("Segoe UI", 11),
            ForeColor = Color.FromArgb(220, 220, 232),
            AutoSize = true,
            Location = new Point(26, 68)
        };
        var download = new Button
        {
            Text = "Pobierz oficjalny Horizon",
            Location = new Point(26, 160),
            Size = new Size(235, 42),
            BackColor = Color.FromArgb(75, 28, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        download.FlatAppearance.BorderSize = 0;
        download.Click += (_, _) => OpenHorizonDownloadPage();

        var launch = new Button
        {
            Text = "Uruchom Horizon",
            Location = new Point(275, 160),
            Size = new Size(210, 42),
            BackColor = Color.FromArgb(111, 32, 190),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        launch.FlatAppearance.BorderSize = 0;
        launch.Click += (_, _) => LaunchHorizonLauncher();

        _horizonStatusLabel = new Label
        {
            Text = "Horizon nie jest częścią standardowej instalacji REXORX MAXX.",
            ForeColor = Color.FromArgb(190, 190, 205),
            AutoSize = true,
            Location = new Point(36, 410),
            MaximumSize = new Size(850, 0)
        };
        var requirements = new Label
        {
            Text = "Wymagania i ograniczenia: Horizon obsługuje Minecraft Java 26.3. Potrzebuje własnego przygotowania gry i logowania w launcherze Horizon na konto Microsoft posiadające Minecraft Java. Mody Java z Fabric / Forge / NeoForge oraz OptiFine nie działają w Horizon — to osobny system.",
            ForeColor = Color.FromArgb(150, 153, 172),
            AutoSize = true,
            MaximumSize = new Size(850, 0),
            Location = new Point(36, 455)
        };
        panel.Controls.AddRange(new Control[] { panelTitle, description, download, launch });
        tab.Controls.AddRange(new Control[] { title, subtitle, panel, _horizonStatusLabel, requirements });
    }

    private void OpenHorizonDownloadPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://playhorizon.dev/download",
                UseShellExecute = true
            });
            if (_horizonStatusLabel is not null)
                _horizonStatusLabel.Text = "Otwarto oficjalną stronę pobierania Horizon.";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Nie udało się otworzyć strony Horizon:\\n" + ex.Message,
                "REXORX MAXX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LaunchHorizonLauncher()
    {
        var launcherPath = FindHorizonLauncher();
        if (launcherPath is null)
        {
            if (_horizonStatusLabel is not null)
                _horizonStatusLabel.Text = "Nie znaleziono launchera Horizon. Najpierw pobierz i zainstaluj go.";
            var result = MessageBox.Show(
                "Nie znaleziono zainstalowanego launchera Horizon. Czy otworzyć jego oficjalną stronę pobierania?",
                "REXORX MAXX", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (result == DialogResult.Yes) OpenHorizonDownloadPage();
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo { FileName = launcherPath, UseShellExecute = true });
            if (_horizonStatusLabel is not null)
                _horizonStatusLabel.Text = "Uruchomiono launcher Horizon. W nim wybierz wersję, przygotuj grę i kliknij Play.";
        }
        catch (Exception ex)
        {
            if (_horizonStatusLabel is not null)
                _horizonStatusLabel.Text = "Nie udało się uruchomić Horizon: " + ex.Message;
        }
    }

    private static string? FindHorizonLauncher()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var candidates = new[]
        {
            Path.Combine(local, "Programs", "Horizon", "horizon-launcher.exe"),
            Path.Combine(local, "Programs", "Horizon Launcher", "horizon-launcher.exe"),
            Path.Combine(local, "Horizon", "horizon-launcher.exe"),
            Path.Combine(local, "Programs", "horizon-launcher.exe")
        };

        foreach (var candidate in candidates)
            if (File.Exists(candidate)) return candidate;

        var pathEntries = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var entry in pathEntries)
        {
            try
            {
                var candidate = Path.Combine(entry.Trim('"'), "horizon-launcher.exe");
                if (File.Exists(candidate)) return candidate;
            }
            catch { }
        }

        var shortcutRoots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)
        };
        foreach (var root in shortcutRoots)
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) continue;
            try
            {
                var shortcut = Directory.EnumerateFiles(root, "*.lnk", SearchOption.AllDirectories)
                    .FirstOrDefault(path => Path.GetFileNameWithoutExtension(path)
                        .Contains("horizon", StringComparison.OrdinalIgnoreCase));
                if (shortcut is not null) return shortcut;
            }
            catch { }
        }

        return null;
    }

    private async Task LoadMinecraftVersionsAsync()
    {
        try
        {
            _version.Enabled = false;
            using var response = await Http.GetAsync("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json");
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            var versions = doc.RootElement.GetProperty("versions")
                .EnumerateArray()
                .Where(v => v.GetProperty("type").GetString() is "release" or "snapshot" or "old_beta" or "old_alpha")
                .Select(v => v.GetProperty("id").GetString())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToList();

            _version.Items.Clear();
            foreach (var version in versions)
                _version.Items.Add(version);

            _installerVersion.Items.Clear();
            foreach (var version in versions)
                _installerVersion.Items.Add(version);

            if (_version.Items.Count > 0)
                _version.SelectedIndex = 0;
            if (_installerVersion.Items.Count > 0)
                _installerVersion.SelectedIndex = 0;
            else
                _launchStatus.Text = "Nie znaleziono wersji Minecrafta.";
        }
        catch (Exception ex)
        {
            _version.Items.Clear();
            _version.Items.AddRange(new object[] { "1.21.11", "1.21.10", "1.21.8", "1.21.4", "1.20.1" });
            _version.SelectedIndex = 0;
            _installerVersion.Items.Clear();
            _installerVersion.Items.AddRange(new object[] { "1.21.11", "1.21.10", "1.21.8", "1.21.4", "1.20.1" });
            _installerVersion.SelectedIndex = 0;
            _launchStatus.Text = "Nie udało się pobrać listy wersji. Używam listy awaryjnej: " + ex.Message;
        }
        finally
        {
            _version.Enabled = true;
        }
    }

    private static Label MakeLabel(string text, int x, int y) =>
        new() { Text = text, AutoSize = true, ForeColor = Color.FromArgb(190, 190, 205), Location = new Point(x, y) };

    private async Task SearchAsync()
    {
        var query = _search.Text.Trim();
        if (query.Length < 2) { _catalogStatus.Text = "Wpisz przynajmniej 2 znaki."; return; }
        _searchButton.Enabled = false;
        _catalogStatus.Text = "Szukam projektów na Modrinth…";
        _results.Rows.Clear();
        _items.Clear();
        _installButton.Enabled = false;
        try
        {
            var type = _type.SelectedIndex switch { 1 => "resourcepack", 2 => "shader", 3 => "modpack", _ => "mod" };
            var facets = new List<string[]> { new[] { "project_type:" + type } };
            if (type == "mod") facets.Add(new[] { "categories:" + _loader.Text.ToLowerInvariant() });
            var url = Api + "/search?query=" + Uri.EscapeDataString(query) +
                      "&facets=" + Uri.EscapeDataString(JsonSerializer.Serialize(facets)) +
                      "&limit=30&index=relevance";
            using var response = await Http.GetAsync(url);
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            foreach (var hit in doc.RootElement.GetProperty("hits").EnumerateArray())
            {
                var item = new ProjectItem(
                    hit.GetProperty("project_id").GetString() ?? "",
                    hit.GetProperty("title").GetString() ?? "Bez nazwy",
                    hit.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "",
                    hit.TryGetProperty("downloads", out var dl) ? dl.GetInt32() : 0);
                _items.Add(item);
                _results.Rows.Add(item.Title, item.Description, item.Downloads.ToString("N0"));
            }
            _catalogStatus.Text = _items.Count == 0 ? "Nie znaleziono projektów. Zmień wyszukiwanie." : $"Znaleziono: {_items.Count}. Zaznacz projekt i kliknij „Pobierz i zainstaluj”.";
        }
        catch (Exception ex) { _catalogStatus.Text = "Błąd katalogu Modrinth: " + ex.Message; }
        finally { _searchButton.Enabled = true; }
    }

    private async Task InstallSelectedAsync()
    {
        if (_results.SelectedRows.Count == 0) return;
        var index = _results.SelectedRows[0].Index;
        if (index < 0 || index >= _items.Count) return;
        var project = _items[index];
        _installButton.Enabled = false;
        _installProgress.Visible = true;
        _installProgress.Style = ProgressBarStyle.Marquee;
        _catalogStatus.Text = "Sprawdzam zgodne wersje projektu…";
        try
        {
            var gameVersion = _version.SelectedItem?.ToString() ?? "1.21.11";
            var type = _type.SelectedIndex switch { 1 => "resourcepack", 2 => "shader", _ => "mod" };
            var loader = _loader.Text.ToLowerInvariant();
            var targetFolder = type switch
            {
                "resourcepack" => Path.Combine(CurrentGameDirectory, "resourcepacks"),
                "shader" => Path.Combine(CurrentGameDirectory, "shaderpacks"),
                _ => Path.Combine(CurrentGameDirectory, "mods")
            };
            Directory.CreateDirectory(targetFolder);

            var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await InstallProjectFilesAsync(project.Id, type, gameVersion, loader, targetFolder, installed);
            _catalogStatus.Text = $"Zainstalowano {installed.Count} plik(ów) w: {targetFolder}";
            MessageBox.Show($"Pobrano {installed.Count} plik(ów) do folderu:\n{targetFolder}\n\nMody wymagają pasującego loadera. Wybierz profil z takim loaderem na ekranie Minecraft.",
                "REXORX MAXX", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            _catalogStatus.Text = "Nie udało się zainstalować projektu.";
            MessageBox.Show(ex.Message, "REXORX MAXX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _installProgress.Visible = false;
            _installButton.Enabled = _results.SelectedRows.Count > 0;
        }
    }

    private async Task InstallProjectFilesAsync(string projectId, string projectType, string gameVersion,
        string loader, string targetFolder, HashSet<string> installed)
    {
        if (installed.Contains(projectId)) return;
        if (installed.Count >= 30) throw new InvalidOperationException("Projekt ma zbyt wiele zależności (limit bezpieczeństwa: 30).");

        var versionsUrl = Api + "/project/" + Uri.EscapeDataString(projectId) + "/version?game_versions=" +
            Uri.EscapeDataString(JsonSerializer.Serialize(new[] { gameVersion }));
        if (projectType == "mod")
            versionsUrl += "&loaders=" + Uri.EscapeDataString(JsonSerializer.Serialize(new[] { loader }));

        using var versionsResponse = await Http.GetAsync(versionsUrl);
        versionsResponse.EnsureSuccessStatusCode();
        using var versionsDoc = JsonDocument.Parse(await versionsResponse.Content.ReadAsStringAsync());
        var versions = versionsDoc.RootElement.EnumerateArray().ToList();
        if (versions.Count == 0)
            throw new InvalidOperationException($"Brak wersji zgodnej z Minecraft {gameVersion}" +
                (projectType == "mod" ? $" i loaderem {loader}." : "."));

        var selectedVersion = versions[0];
        installed.Add(projectId); // Prevent dependency cycles from causing infinite recursion.
        var dependencies = new List<string>();
        if (projectType == "mod" && selectedVersion.TryGetProperty("dependencies", out var deps))
        {
            foreach (var dep in deps.EnumerateArray())
            {
                var required = dep.TryGetProperty("dependency_type", out var dt) && dt.GetString() == "required";
                if (required && dep.TryGetProperty("project_id", out var pid) && pid.ValueKind == JsonValueKind.String)
                    dependencies.Add(pid.GetString()!);
            }
        }

        foreach (var dependencyId in dependencies)
        {
            _catalogStatus.Text = "Instaluję wymaganą zależność: " + dependencyId;
            await InstallProjectFilesAsync(dependencyId, "mod", gameVersion, loader, targetFolder, installed);
        }

        var files = selectedVersion.GetProperty("files").EnumerateArray().ToList();
        var file = files.FirstOrDefault(f => f.TryGetProperty("primary", out var primary) && primary.GetBoolean());
        if (file.ValueKind == JsonValueKind.Undefined) file = files.FirstOrDefault();
        if (file.ValueKind == JsonValueKind.Undefined) throw new InvalidOperationException("Projekt nie ma pliku do pobrania.");

        var fileName = Path.GetFileName(file.GetProperty("filename").GetString() ?? "mod-download");
        if (string.IsNullOrWhiteSpace(fileName) || fileName == "." || fileName == "..")
            throw new InvalidOperationException("Nieprawidłowa nazwa pliku z katalogu.");
        var downloadUrl = file.GetProperty("url").GetString() ?? throw new InvalidOperationException("Brak adresu pliku.");
        if (!Uri.TryCreate(downloadUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Katalog zwrócił nieprawidłowy adres pobierania.");

        var targetPath = Path.Combine(targetFolder, fileName);
        _catalogStatus.Text = "Pobieram " + fileName + "…";
        using var download = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
        download.EnsureSuccessStatusCode();
        var temporaryPath = targetPath + ".download";
        try
        {
            await using (var source = await download.Content.ReadAsStreamAsync())
            await using (var destination = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
                await source.CopyToAsync(destination);
            File.Move(temporaryPath, targetPath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    private async Task LaunchAsync()
    {
        if (_busy) return;
        _busy = true;
        _play.Enabled = false;
        _launchProgress.Visible = true;
        try
        {
            _launchStatus.Text = "Sprawdzam wybrane konto…";
            var session = await GetSelectedSessionAsync();
            var gamePath = new MinecraftPath(CurrentGameDirectory);
            var launcher = new MinecraftLauncher(gamePath);
            launcher.FileProgressChanged += (_, e) =>
            {
                if (IsDisposed) return;
                BeginInvoke(new Action(() => _launchStatus.Text =
                    $"Pobieranie: {e.Name} ({e.ProgressedTasks}/{e.TotalTasks})"));
            };

            var selectedProfile = _installedProfilePicker.SelectedItem?.ToString();
            var version = !string.IsNullOrWhiteSpace(selectedProfile)
                ? selectedProfile
                : _version.SelectedItem?.ToString();

            if (string.IsNullOrWhiteSpace(version) || version == "Ładowanie wersji…")
                throw new InvalidOperationException("Wybierz wersję Minecraft albo zainstalowany profil.");

            _launchStatus.Text = "Sprawdzam pliki gry…";
            await launcher.InstallAsync(version);
            _launchStatus.Text = "Uruchamiam " + version + "…";
            var options = new MLaunchOption
            {
                Session = session,
                MaximumRamMb = (int)_ram.Value * 1024
            };
            var process = await launcher.BuildProcessAsync(version, options);
            process.Start();
            _launchStatus.Text = "Uruchomiono Minecraft: " + version;
        }
        catch (Exception ex)
        {
            _launchStatus.Text = "Nie udało się uruchomić Minecrafta.";
            MessageBox.Show("Problem podczas uruchamiania:\n" + ex.Message,
                "REXORX MAXX", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _launchProgress.Visible = false;
            _play.Enabled = true;
            _busy = false;
        }
    }

    private sealed record ProjectItem(string Id, string Title, string Description, int Downloads);
}