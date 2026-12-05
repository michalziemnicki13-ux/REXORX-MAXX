using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace RexorxMaxx;

internal sealed partial class LauncherForm
{
    private WebView2? _desktopView;

    private void InitializeDesktopShell()
    {
        FormBorderStyle = FormBorderStyle.None;
        _desktopView = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(9, 10, 16) };
        Controls.Add(_desktopView);
        _desktopView.BringToFront();
        Shown += async (_, _) => await LoadDesktopShellAsync();
    }

    private async Task LoadDesktopShellAsync()
    {
        try
        {
            var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "REXORX MAXX", "WebView2");
            Directory.CreateDirectory(data);
            var env = await CoreWebView2Environment.CreateAsync(null, data);
            await _desktopView!.EnsureCoreWebView2Async(env);
            var core = _desktopView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.WebMessageReceived += async (_, e) =>
            {
                try { await HandleDesktopMessageAsync(e.WebMessageAsJson); }
                catch (Exception ex) { await SendDesktopStatusAsync("Błąd: " + ex.Message, true); }
            };
            core.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                OpenExternalUrl(e.Uri);
            };
            var assetsFolder = Path.Combine(AppContext.BaseDirectory, "wwwroot");
            var page = Path.Combine(assetsFolder, "index.html");
            if (!File.Exists(page)) throw new FileNotFoundException("Brakuje plików interfejsu wwwroot.", page);
            core.SetVirtualHostNameToFolderMapping("rexorx.local", assetsFolder, CoreWebView2HostResourceAccessKind.Allow);
            core.Navigate("https://rexorx.local/index.html");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Nie udało się uruchomić interfejsu REXORX MAXX.\n\n" + ex.Message +
                "\n\nAplikacja wymaga Microsoft Edge WebView2 Runtime.", "REXORX MAXX",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            try { Process.Start(new ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute = true }); } catch { }
            Close();
        }
    }

    private async Task HandleDesktopMessageAsync(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        string S(string key) => root.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
        int N(string key, int fallback = 0) => root.TryGetProperty(key, out var v) && v.TryGetInt32(out var n) ? n : fallback;

        switch (S("action"))
        {
            case "getState":
            case "refreshState":
                await SendDesktopStateAsync();
                break;
            case "refreshInstalled":
                RefreshInstalledFiles();
                await SendDesktopStatusAsync(_installedFilesStatus.Text);
                break;
            case "launch":
                await SendDesktopStatusAsync("Uruchamiam Minecraft…");
                await LaunchAsync();
                await SendDesktopStatusAsync(_launchStatus.Text, !_launchStatus.Text.StartsWith("Uruchomiono", StringComparison.OrdinalIgnoreCase));
                break;
            case "installProject":
                await InstallWebProjectAsync(root);
                break;
            case "installLoader":
                SetSelection(_installerVersion, S("version"));
                SetSelection(_loaderInstallerPicker, S("loader"));
                await SendDesktopStatusAsync("Instaluję " + S("loader") + "…");
                await InstallSelectedLoaderAsync();
                await SendDesktopStatusAsync(_installerStatus.Text);
                await SendDesktopStateAsync();
                break;
            case "addMicrosoftAccount":
                await SendDesktopStatusAsync("Otwieram logowanie Microsoft…");
                await AddMicrosoftAccountAsync();
                await SendDesktopStateAsync();
                await SendDesktopStatusAsync(_accountStatus.Text);
                break;
            case "addLocalAccount":
                AddLocalAccount();
                await SendDesktopStateAsync();
                await SendDesktopStatusAsync(_accountStatus.Text);
                break;
            case "createInstance":
                _newInstanceName.Text = S("name");
                CreateGameInstance();
                await SendDesktopStateAsync();
                await SendDesktopStatusAsync(_accountStatus.Text);
                break;
            case "selectInstance":
                SetSelectionByText(_instancePicker, S("name"));
                await SendDesktopStateAsync();
                break;
            case "selectAccount":
                SetSelectionByText(_accountPicker, S("name"));
                await SendDesktopStateAsync();
                break;
            case "selectProfile":
                SetSelection(_installedProfilePicker, S("name"));
                await SendDesktopStateAsync();
                break;
            case "setRam":
                _ram.Value = Math.Clamp(N("ram", 4), (int)_ram.Minimum, (int)_ram.Maximum);
                _launcherSettings.RamGb = (int)_ram.Value;
                SaveLauncherSettings();
                await SendDesktopStatusAsync("Ustawiono RAM: " + _ram.Value + " GB.");
                break;
            case "launchHorizon":
                LaunchHorizonLauncher();
                await SendDesktopStatusAsync(_horizonStatusLabel?.Text ?? "Horizon");
                break;
            case "downloadHorizon":
                OpenHorizonDownloadPage();
                await SendDesktopStatusAsync("Otworzono stronę Horizon.");
                break;
            case "window":
                if (S("command") == "close") Close();
                else if (S("command") == "minimize") WindowState = FormWindowState.Minimized;
                else if (S("command") == "maximize") WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                break;
            case "dragWindow":
                ReleaseCapture();
                SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
                break;
            case "openExternal":
                OpenExternalUrl(S("url"));
                break;
        }
    }

    private async Task InstallWebProjectAsync(JsonElement root)
    {
        string Read(string key) => root.TryGetProperty(key, out var v) ? v.GetString() ?? "" : "";
        var id = Read("id");
        var type = Read("projectType");
        if (string.IsNullOrWhiteSpace(id)) throw new InvalidOperationException("Brak identyfikatora projektu.");
        if (type == "modpack")
        {
            await SendDesktopStatusAsync("Instalowanie modpacków .mrpack do profili nie jest jeszcze gotowe. Nie pobrałem tego projektu.", true);
            return;
        }
        if (type is not ("mod" or "resourcepack" or "shader")) throw new InvalidOperationException("Nieobsługiwany typ projektu.");

        SetSelection(_version, Read("version"));
        _type.SelectedIndex = type == "resourcepack" ? 1 : type == "shader" ? 2 : 0;
        if (type == "mod") SetSelectionByText(_loader, Read("loader"));
        _items.Clear();
        _results.Rows.Clear();
        var item = new ProjectItem(id, Read("title") is { Length: > 0 } title ? title : id, Read("description"), root.TryGetProperty("downloads", out var d) && d.TryGetInt32(out var count) ? count : 0);
        _items.Add(item);
        var row = _results.Rows.Add(item.Title, item.Description, item.Downloads.ToString("N0"));
        _results.ClearSelection();
        _results.Rows[row].Selected = true;
        _results.CurrentCell = _results.Rows[row].Cells[0];
        await SendDesktopStatusAsync("Pobieram " + item.Title + " i wymagane zależności…");
        await InstallSelectedAsync();
        await SendDesktopStatusAsync(_catalogStatus.Text, _catalogStatus.Text.Contains("Nie udało się", StringComparison.OrdinalIgnoreCase));
    }

    private async Task SendDesktopStateAsync()
    {
        await SendDesktopMessageAsync(new
        {
            type = "state",
            accounts = _accountPicker.Items.Cast<object>().Select(x => x.ToString()).ToArray(),
            activeAccount = _accountPicker.SelectedItem?.ToString() ?? "",
            instances = _instancePicker.Items.Cast<object>().Select(x => x.ToString()).ToArray(),
            activeInstance = _instancePicker.SelectedItem?.ToString() ?? "",
            profiles = _installedProfilePicker.Items.Cast<object>().Select(x => x.ToString()).ToArray(),
            activeProfile = _installedProfilePicker.SelectedItem?.ToString() ?? "",
            versions = _version.Items.Cast<object>().Select(x => x.ToString()).ToArray(),
            installerVersions = _installerVersion.Items.Cast<object>().Select(x => x.ToString()).ToArray(),
            ram = (int)_ram.Value,
            gameVersion = _version.SelectedItem?.ToString() ?? ""
        });
    }

    private async Task SendDesktopStatusAsync(string message, bool isError = false) =>
        await SendDesktopMessageAsync(new { type = "status", message, isError });

    private async Task SendDesktopMessageAsync(object message)
    {
        if (_desktopView?.CoreWebView2 is null) return;
        var json = JsonSerializer.Serialize(message);
        await _desktopView.CoreWebView2.ExecuteScriptAsync("window.rexorxReceive && window.rexorxReceive(" + json + ");");
    }

    private static void SetSelection(ComboBox combo, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var i = combo.Items.IndexOf(value);
        if (i >= 0) combo.SelectedIndex = i;
    }

    private static void SetSelectionByText(ComboBox combo, string value)
    {
        for (var i = 0; i < combo.Items.Count; i++)
            if (string.Equals(combo.Items[i]?.ToString(), value, StringComparison.OrdinalIgnoreCase))
            { combo.SelectedIndex = i; return; }
    }

    private static void OpenExternalUrl(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")) return;
        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    protected override void WndProc(ref Message message)
    {
        base.WndProc(ref message);
        if (message.Msg != 0x0084 || (int)message.Result != 1 || WindowState == FormWindowState.Maximized)
            return;

        var point = PointToClient(Cursor.Position);
        const int edge = 8;
        var left = point.X <= edge;
        var right = point.X >= ClientSize.Width - edge;
        var top = point.Y <= edge;
        var bottom = point.Y >= ClientSize.Height - edge;

        if (top && left) message.Result = (IntPtr)13;
        else if (top && right) message.Result = (IntPtr)14;
        else if (bottom && left) message.Result = (IntPtr)16;
        else if (bottom && right) message.Result = (IntPtr)17;
        else if (left) message.Result = (IntPtr)10;
        else if (right) message.Result = (IntPtr)11;
        else if (top) message.Result = (IntPtr)12;
        else if (bottom) message.Result = (IntPtr)15;
    }
}
