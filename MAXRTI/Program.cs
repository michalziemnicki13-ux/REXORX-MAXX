using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

namespace MAXRTI;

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
    private const string ManifestUrl = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json";
    private static readonly HttpClient Http = new();
    private readonly ListBox versions = new();
    private readonly ComboBox typeFilter = new();
    private readonly Label status = new();
    private readonly TextBox details = new();
    private List<VersionEntry> allVersions = new();

    public LauncherForm()
    {
        Text = "MAXRTI — Minecraft Java Launcher";
        MinimumSize = new Size(780, 520);
        Size = new Size(980, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(25, 27, 33);
        ForeColor = Color.White;

        var header = new Label {
            Text = "MAXRTI", Font = new Font("Segoe UI", 24, FontStyle.Bold),
            ForeColor = Color.White, AutoSize = true, Location = new Point(22, 16)
        };
        var subtitle = new Label {
            Text = "Minecraft Java Edition • oficjalna lista wersji Mojang",
            Font = new Font("Segoe UI", 10), ForeColor = Color.LightGray,
            AutoSize = true, Location = new Point(26, 62)
        };
        typeFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        typeFilter.Items.AddRange(new object[] { "Wszystkie", "Release", "Snapshot", "Old beta", "Old alpha" });
        typeFilter.SelectedIndex = 0;
        typeFilter.Location = new Point(25, 105);
        typeFilter.Width = 180;
        typeFilter.SelectedIndexChanged += (_, _) => ApplyFilter();

        versions.Location = new Point(25, 145);
        versions.Size = new Size(300, 390);
        versions.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
        versions.BackColor = Color.FromArgb(38, 41, 49);
        versions.ForeColor = Color.White;
        versions.Font = new Font("Segoe UI", 10);
        versions.SelectedIndexChanged += (_, _) => ShowSelected();

        details.Location = new Point(345, 145);
        details.Size = new Size(590, 390);
        details.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        details.Multiline = true;
        details.ReadOnly = true;
        details.ScrollBars = ScrollBars.Vertical;
        details.BackColor = Color.FromArgb(38, 41, 49);
        details.ForeColor = Color.White;
        details.Font = new Font("Consolas", 10);
        details.Text = "Wybierz wersję z listy, aby zobaczyć szczegóły.";

        var refresh = new Button {
            Text = "Odśwież listę", Location = new Point(25, 550), Width = 140, Height = 34,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
        refresh.Click += async (_, _) => await LoadVersions();
        status.Text = "Gotowy.";
        status.Location = new Point(185, 558);
        status.AutoSize = true;
        status.ForeColor = Color.Gainsboro;
        status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        Controls.AddRange(new Control[] { header, subtitle, typeFilter, versions, details, refresh, status });
        Shown += async (_, _) => await LoadVersions();
    }

    private async Task LoadVersions()
    {
        status.Text = "Pobieranie oficjalnej listy wersji...";
        try
        {
            using var response = await Http.GetAsync(ManifestUrl);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var json = await JsonDocument.ParseAsync(stream);
            allVersions = json.RootElement.GetProperty("versions").EnumerateArray()
                .Select(v => new VersionEntry(
                    v.GetProperty("id").GetString() ?? "",
                    v.GetProperty("type").GetString() ?? "",
                    v.GetProperty("url").GetString() ?? "",
                    DateTime.Parse(v.GetProperty("releaseTime").GetString() ?? DateTime.MinValue.ToString("O"))))
                .ToList();
            ApplyFilter();
            status.Text = $"Pobrano wersji: {allVersions.Count}";
        }
        catch (Exception ex)
        {
            status.Text = "Nie udało się pobrać listy. Sprawdź internet.";
            MessageBox.Show("Nie udało się pobrać oficjalnej listy wersji Minecrafta.\n\n" + ex.Message,
                "MAXRTI — błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ApplyFilter()
    {
        if (typeFilter.SelectedItem is null) return;
        string selected = typeFilter.SelectedItem.ToString()!;
        IEnumerable<VersionEntry> filtered = allVersions;
        if (selected != "Wszystkie")
        {
            string type = selected switch {
                "Release" => "release", "Snapshot" => "snapshot",
                "Old beta" => "old_beta", "Old alpha" => "old_alpha", _ => ""
            };
            filtered = filtered.Where(v => v.Type == type);
        }
        versions.BeginUpdate();
        versions.Items.Clear();
        foreach (var item in filtered) versions.Items.Add(item);
        versions.EndUpdate();
    }

    private async void ShowSelected()
    {
        if (versions.SelectedItem is not VersionEntry selected) return;
        details.Text = $"Wersja: {selected.Id}\r\nTyp: {selected.Type}\r\nData wydania: {selected.ReleaseTime:g}\r\n\r\nPobieranie szczegółów z oficjalnego manifestu...";
        try
        {
            using var response = await Http.GetAsync(selected.Url);
            response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = json.RootElement;
            string java = root.TryGetProperty("javaVersion", out var j) && j.TryGetProperty("majorVersion", out var m)
                ? m.GetInt32().ToString() : "informacja niedostępna";
            int libraries = root.TryGetProperty("libraries", out var libs) ? libs.GetArrayLength() : 0;
            details.Text = $"Wersja: {selected.Id}\r\nTyp: {selected.Type}\r\nData wydania: {selected.ReleaseTime:g}\r\nWymagana Java: {java}\r\nBiblioteki opisane w metadanych: {libraries}\r\n\r\nŹródło: oficjalne metadane Mojang\r\n{selected.Url}\r\n\r\nTo jest pierwsza wersja testowa MAXRTI. Instalowanie i uruchamianie gry oraz loaderów nie jest jeszcze zaimplementowane.";
        }
        catch (Exception ex)
        {
            details.Text += "\r\n\r\nNie udało się pobrać szczegółów: " + ex.Message;
        }
    }

    private sealed record VersionEntry(string Id, string Type, string Url, DateTime ReleaseTime)
    {
        public override string ToString() => $"{Id}  [{Type}]";
    }
}
