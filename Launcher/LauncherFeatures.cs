using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.Auth.Microsoft.Sessions;
using CmlLib.Core.Installer.Forge;
using CmlLib.Core.Installer.NeoForge;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ModLoaders.QuiltMC;
using HtmlAgilityPack;

namespace RexorxMaxx;

internal sealed partial class LauncherForm
{
    private readonly ComboBox _accountPicker = new() { Width = 310, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button _addMicrosoftAccount = new() { Text = "Dodaj konto Microsoft", Width = 175, Height = 34 };
    private readonly Button _addLocalAccount = new() { Text = "Dodaj konto lokalne", Width = 165, Height = 34 };
    private readonly Label _accountStatus = new() { AutoSize = true, Text = "Wybierz konto do uruchomienia gry." };
    private readonly ComboBox _instancePicker = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _newInstanceName = new() { Width = 190, PlaceholderText = "Nazwa nowego profilu" };
    private readonly Button _createInstanceButton = new() { Text = "Utwórz profil", Width = 120, Height = 32 };
    private readonly ComboBox _installedProfilePicker = new() { Width = 310, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button _refreshProfilesButton = new() { Text = "Odśwież", Width = 90, Height = 30 };

    private readonly ComboBox _installerVersion = new() { Width = 170, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _loaderInstallerPicker = new() { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _optifinePicker = new() { Width = 500, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button _installLoaderButton = new() { Text = "Zainstaluj wybrany instalator", Width = 250, Height = 42 };
    private readonly Button _refreshOptifineButton = new() { Text = "Pobierz listę OptiFine", Width = 190, Height = 34 };
    private readonly Label _installerStatus = new() { AutoSize = true, Text = "Wybierz wersję Minecraft i typ instalatora." };
    private readonly ProgressBar _installerProgress = new() { Width = 420, Height = 16, Visible = false };

    private readonly ComboBox _installedKindPicker = new() { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ListBox _installedFilesList = new() { Width = 680, Height = 360 };
    private readonly Button _refreshInstalledFilesButton = new() { Text = "Odśwież", Width = 100, Height = 34 };
    private readonly Button _removeInstalledFileButton = new() { Text = "Usuń wybrany plik", Width = 180, Height = 34, Enabled = false };
    private readonly Label _installedFilesStatus = new() { AutoSize = true };

    private JELoginHandler? _microsoftLogin;
    private readonly List<AccountChoice> _accountChoices = new();
    private LauncherSettings _launcherSettings = new();
    private readonly List<OptifineChoice> _optifineChoices = new();
    private readonly List<InstalledFileChoice> _installedFileChoices = new();
    private bool _accountUiBusy;
    private bool _instanceUiBusy;

    private static string LauncherDataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "REXORX MAXX");

    private static string SettingsFilePath => Path.Combine(LauncherDataDirectory, "launcher-settings.json");

    private static string DefaultMinecraftDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");

    private static string InstancesDirectory => Path.Combine(LauncherDataDirectory, "Instances");

    private string CurrentGameDirectory =>
        _instancePicker.SelectedItem is GameInstanceChoice selected
            ? selected.DirectoryPath
            : DefaultMinecraftDirectory;

    private void BuildAccountControls(TabPage tab)
    {
        var accountLabel = MakeLabel("Aktywne konto — możesz przełączać konta", 36, 132);
        _accountPicker.Location = new Point(36, 158);
        _addMicrosoftAccount.Location = new Point(360, 157);
        _addLocalAccount.Location = new Point(545, 157);
        StylePurpleButton(_addMicrosoftAccount);
        StylePurpleButton(_addLocalAccount);
        _addMicrosoftAccount.Click += async (_, _) => await AddMicrosoftAccountAsync();
        _addLocalAccount.Click += (_, _) => AddLocalAccount();
        _accountStatus.Location = new Point(36, 198);
        _accountStatus.ForeColor = Color.FromArgb(180, 182, 198);

        var instanceLabel = MakeLabel("Profil gry (oddzielne mody i ustawienia)", 36, 228);
        _instancePicker.Location = new Point(36, 254);
        _newInstanceName.Location = new Point(320, 254);
        _createInstanceButton.Location = new Point(520, 253);
        StylePurpleButton(_createInstanceButton);
        _createInstanceButton.Click += (_, _) => CreateGameInstance();
        _instancePicker.SelectedIndexChanged += (_, _) =>
        {
            if (_instanceUiBusy) return;
            SaveSelectedInstance();
            RefreshInstalledProfilePicker();
            RefreshInstalledFiles();
        };

        var profileLabel = MakeLabel("Wersja do uruchomienia (Vanilla / loader / OptiFine)", 36, 294);
        _installedProfilePicker.Location = new Point(36, 320);
        _installedProfilePicker.SelectedIndexChanged += (_, _) => SaveSelectedLaunchProfile();
        _refreshProfilesButton.Location = new Point(360, 319);
        StylePurpleButton(_refreshProfilesButton);
        _refreshProfilesButton.Click += (_, _) => RefreshInstalledProfilePicker();

        tab.Controls.AddRange(new Control[]
        {
            accountLabel, _accountPicker, _addMicrosoftAccount, _addLocalAccount, _accountStatus,
            instanceLabel, _instancePicker, _newInstanceName, _createInstanceButton,
            profileLabel, _installedProfilePicker, _refreshProfilesButton
        });

        _username.Location = new Point(36, 400);
        var localNote = MakeLabel("Nazwa konta lokalnego (używana po wybraniu konta lokalnego)", 36, 375);
        tab.Controls.Add(localNote);

        LoadLauncherSettings();
        RefreshAccountChoices();
        RefreshInstancePicker();
        RefreshInstalledProfilePicker();
        _accountPicker.SelectedIndexChanged += (_, _) => SaveSelectedAccount();
        _ = EnsureMicrosoftLoginAsync(false);
    }

    private void BuildInstallerTab(TabPage tab)
    {
        var title = new Label
        {
            Text = "Instalatory Minecraft",
            Font = new Font("Segoe UI", 27, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(30, 28)
        };
        var subtitle = new Label
        {
            Text = "Zainstaluj wersję Vanilla, Fabric, Forge, NeoForge, Quilt albo OptiFine.",
            ForeColor = Color.FromArgb(165, 167, 185),
            AutoSize = true,
            Location = new Point(34, 78)
        };
        var versionLabel = MakeLabel("Wersja Minecraft", 36, 130);
        _installerVersion.Location = new Point(36, 156);
        _installerVersion.Items.Add("Ładowanie wersji…");
        _installerVersion.SelectedIndex = 0;
        var loaderLabel = MakeLabel("Rodzaj instalatora", 250, 130);
        _loaderInstallerPicker.Items.AddRange(new object[]
        {
            "Vanilla", "Fabric", "Forge", "NeoForge", "Quilt", "OptiFine"
        });
        _loaderInstallerPicker.SelectedIndex = 0;
        _loaderInstallerPicker.Location = new Point(250, 156);
        _loaderInstallerPicker.SelectedIndexChanged += (_, _) => UpdateInstallerControls();
        _refreshOptifineButton.Location = new Point(36, 220);
        StylePurpleButton(_refreshOptifineButton);
        _refreshOptifineButton.Click += async (_, _) => await LoadOptiFineVersionsAsync();
        _optifinePicker.Location = new Point(36, 264);
        _optifinePicker.Visible = false;
        _installLoaderButton.Location = new Point(36, 330);
        StylePurpleButton(_installLoaderButton);
        _installLoaderButton.Click += async (_, _) => await InstallSelectedLoaderAsync();
        _installerProgress.Location = new Point(36, 390);
        _installerProgress.Style = ProgressBarStyle.Marquee;
        _installerProgress.MarqueeAnimationSpeed = 25;
        _installerStatus.Location = new Point(36, 422);
        _installerStatus.ForeColor = Color.LightGray;
        var note = new Label
        {
            Text = "OptiFine pobieramy z oficjalnej strony. Otworzy się jego własny instalator Java — tam kliknij Install. Forge może otworzyć oficjalną stronę wspierającą jego twórców. Po instalacji odśwież listę profili na ekranie Minecraft.",
            Location = new Point(36, 468),
            AutoSize = true,
            MaximumSize = new Size(800, 0),
            ForeColor = Color.FromArgb(160, 162, 180)
        };
        tab.Controls.AddRange(new Control[]
        {
            title, subtitle, versionLabel, _installerVersion, loaderLabel, _loaderInstallerPicker,
            _refreshOptifineButton, _optifinePicker, _installLoaderButton,
            _installerProgress, _installerStatus, note
        });
        UpdateInstallerControls();
    }

    private void BuildInstalledFilesTab(TabPage tab)
    {
        var title = new Label
        {
            Text = "Zainstalowane dodatki",
            Font = new Font("Segoe UI", 27, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(30, 28)
        };
        var subtitle = new Label
        {
            Text = "Przeglądaj i usuwaj mody, paczki zasobów oraz shadery z wybranego profilu.",
            ForeColor = Color.FromArgb(165, 167, 185),
            AutoSize = true,
            Location = new Point(34, 78)
        };
        _installedKindPicker.Items.AddRange(new object[] { "Mody", "Paczki zasobów", "Shadery" });
        _installedKindPicker.SelectedIndex = 0;
        _installedKindPicker.Location = new Point(36, 128);
        _installedKindPicker.SelectedIndexChanged += (_, _) => RefreshInstalledFiles();
        _refreshInstalledFilesButton.Location = new Point(245, 126);
        StylePurpleButton(_refreshInstalledFilesButton);
        _refreshInstalledFilesButton.Click += (_, _) => RefreshInstalledFiles();
        _installedFilesList.Location = new Point(36, 180);
        _installedFilesList.BackColor = Color.FromArgb(23, 25, 38);
        _installedFilesList.ForeColor = Color.White;
        _installedFilesList.BorderStyle = BorderStyle.FixedSingle;
        _installedFilesList.SelectedIndexChanged += (_, _) =>
            _removeInstalledFileButton.Enabled = _installedFilesList.SelectedIndex >= 0;
        _removeInstalledFileButton.Location = new Point(36, 560);
        StylePurpleButton(_removeInstalledFileButton);
        _removeInstalledFileButton.Click += (_, _) => RemoveSelectedInstalledFile();
        _installedFilesStatus.Location = new Point(36, 610);
        _installedFilesStatus.ForeColor = Color.LightGray;
        tab.Controls.AddRange(new Control[]
        {
            title, subtitle, _installedKindPicker, _refreshInstalledFilesButton,
            _installedFilesList, _removeInstalledFileButton, _installedFilesStatus
        });
    }

    private static void StylePurpleButton(Button button)
    {
        button.BackColor = Color.FromArgb(111, 32, 190);
        button.ForeColor = Color.White;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    private void LoadLauncherSettings()
    {
        try
        {
            Directory.CreateDirectory(LauncherDataDirectory);
            if (File.Exists(SettingsFilePath))
            {
                _launcherSettings = JsonSerializer.Deserialize<LauncherSettings>(
                    File.ReadAllText(SettingsFilePath)) ?? new LauncherSettings();
            }
        }
        catch
        {
            _launcherSettings = new LauncherSettings();
        }
        _ram.Value = Math.Clamp(_launcherSettings.RamGb, (int)_ram.Minimum, (int)_ram.Maximum);
    }

    private void SaveLauncherSettings()
    {
        try
        {
            Directory.CreateDirectory(LauncherDataDirectory);
            var json = JsonSerializer.Serialize(_launcherSettings, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(SettingsFilePath, json);
        }
        catch (Exception ex)
        {
            _accountStatus.Text = "Nie udało się zapisać ustawień launchera: " + ex.Message;
        }
    }

    private Task EnsureMicrosoftLoginAsync(bool showError)
    {
        try
        {
            _microsoftLogin ??= JELoginHandlerBuilder.BuildDefault();
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            if (showError)
                MessageBox.Show(ex.Message, "Logowanie Microsoft", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return Task.FromException(ex);
        }
    }

    private void RefreshAccountChoices(string? preferMicrosoftIdentifier = null)
    {
        _accountChoices.Clear();
        _accountPicker.Items.Clear();

        foreach (var localName in _launcherSettings.LocalAccounts
                     .Where(IsValidMinecraftName)
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var choice = new AccountChoice
            {
                Key = "local:" + localName.ToLowerInvariant(),
                Display = "Lokalne • " + localName,
                IsMicrosoft = false,
                LocalName = localName
            };
            _accountChoices.Add(choice);
            _accountPicker.Items.Add(choice);
        }

        if (_microsoftLogin is not null)
        {
            foreach (var account in _microsoftLogin.AccountManager.GetAccounts().OfType<JEGameAccount>())
            {
                var playerName = account.Profile?.Username ?? account.Gamertag ?? "Konto Microsoft";
                var choice = new AccountChoice
                {
                    Key = "microsoft:" + (account.Identifier ?? playerName),
                    Display = "Microsoft • " + playerName,
                    IsMicrosoft = true,
                    MicrosoftAccount = account,
                    LocalName = playerName
                };
                _accountChoices.Add(choice);
                _accountPicker.Items.Add(choice);
            }
        }

        var desiredKey = preferMicrosoftIdentifier is not null
            ? "microsoft:" + preferMicrosoftIdentifier
            : _launcherSettings.ActiveAccountKey;
        var index = _accountChoices.FindIndex(x =>
            string.Equals(x.Key, desiredKey, StringComparison.OrdinalIgnoreCase));
        if (index < 0 && _accountChoices.Count > 0) index = 0;
        if (index >= 0) _accountPicker.SelectedIndex = index;

        _accountStatus.Text = _accountChoices.Count == 0
            ? "Brak zapisanych kont. Dodaj konto lokalne lub Microsoft."
            : "Konta zapisane: " + _accountChoices.Count + ". Zmień konto z listy.";
        SaveSelectedAccount();
    }

    private async Task AddMicrosoftAccountAsync()
    {
        if (_accountUiBusy) return;
        _accountUiBusy = true;
        _addMicrosoftAccount.Enabled = false;
        _accountStatus.Text = "Otwieram oficjalne logowanie Microsoft…";
        try
        {
            await EnsureMicrosoftLoginAsync(true);
            if (_microsoftLogin is null) throw new InvalidOperationException("Nie udało się uruchomić modułu logowania.");
            var session = await _microsoftLogin.AuthenticateInteractively();
            _microsoftLogin.AccountManager.SaveAccounts();
            RefreshAccountChoices(session.UUID);
            _accountStatus.Text = "Dodano konto Microsoft: " + (session.Username ?? "konto");
        }
        catch (Exception ex)
        {
            _accountStatus.Text = "Logowanie Microsoft nie powiodło się.";
            MessageBox.Show(
                "Nie udało się dodać konta Microsoft.\n\n" + ex.Message +
                "\n\nLogowanie odbywa się w oficjalnym oknie Microsoft. Nie wpisuj hasła w samym launcherze.",
                "REXORX MAXX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _addMicrosoftAccount.Enabled = true;
            _accountUiBusy = false;
        }
    }

    private void AddLocalAccount()
    {
        var name = _username.Text.Trim();
        if (!IsValidMinecraftName(name))
        {
            MessageBox.Show(
                "Wpisz poprawną nazwę Minecraft: 3–16 znaków, litery A–Z, cyfry i podkreślenie.",
                "Konto lokalne", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!_launcherSettings.LocalAccounts.Contains(name, StringComparer.OrdinalIgnoreCase))
            _launcherSettings.LocalAccounts.Add(name);
        _launcherSettings.ActiveAccountKey = "local:" + name.ToLowerInvariant();
        SaveLauncherSettings();
        RefreshAccountChoices();
        _accountStatus.Text = "Dodano konto lokalne: " + name;
    }

    private static bool IsValidMinecraftName(string? name) =>
        !string.IsNullOrWhiteSpace(name) &&
        Regex.IsMatch(name, @"^[A-Za-z0-9_]{3,16}$");

    private void SaveSelectedAccount()
    {
        if (_accountPicker.SelectedItem is AccountChoice choice)
        {
            _launcherSettings.ActiveAccountKey = choice.Key;
            if (!choice.IsMicrosoft) _username.Text = choice.LocalName;
            SaveLauncherSettings();
        }
    }

    private async Task<MSession> GetSelectedSessionAsync()
    {
        if (_accountPicker.SelectedItem is not AccountChoice choice)
        {
            var fallbackName = _username.Text.Trim();
            if (IsValidMinecraftName(fallbackName))
                return MSession.CreateOfflineSession(fallbackName);
            throw new InvalidOperationException("Najpierw dodaj i wybierz konto lokalne albo Microsoft.");
        }

        if (!choice.IsMicrosoft)
            return MSession.CreateOfflineSession(choice.LocalName);

        if (choice.MicrosoftAccount is null)
            throw new InvalidOperationException("Nie znaleziono wybranego konta Microsoft. Odśwież listę kont.");

        await EnsureMicrosoftLoginAsync(true);
        if (_microsoftLogin is null)
            throw new InvalidOperationException("Moduł logowania Microsoft nie jest dostępny.");

        _accountStatus.Text = "Sprawdzam konto Microsoft…";
        var session = await _microsoftLogin.Authenticate(choice.MicrosoftAccount);
        _microsoftLogin.AccountManager.SaveAccounts();
        _accountStatus.Text = "Aktywne konto Microsoft: " + (session.Username ?? choice.LocalName);
        return session;
    }

    private void RefreshInstancePicker()
    {
        _instanceUiBusy = true;
        try
        {
            var previous = _launcherSettings.ActiveInstanceKey;
            _instancePicker.Items.Clear();
            _instancePicker.Items.Add(new GameInstanceChoice
            {
                Key = "default",
                Name = "Domyślny Minecraft",
                DirectoryPath = DefaultMinecraftDirectory
            });

            Directory.CreateDirectory(InstancesDirectory);
            foreach (var directory in Directory.GetDirectories(InstancesDirectory))
            {
                var name = Path.GetFileName(directory);
                _instancePicker.Items.Add(new GameInstanceChoice
                {
                    Key = "instance:" + name,
                    Name = name,
                    DirectoryPath = directory
                });
            }

            var target = _instancePicker.Items.Cast<GameInstanceChoice>()
                .ToList().FindIndex(x => x.Key == previous);
            _instancePicker.SelectedIndex = target >= 0 ? target : 0;
        }
        finally
        {
            _instanceUiBusy = false;
        }
    }

    private void SaveSelectedInstance()
    {
        if (_instancePicker.SelectedItem is GameInstanceChoice instance)
        {
            _launcherSettings.ActiveInstanceKey = instance.Key;
            SaveLauncherSettings();
        }
    }

    private void CreateGameInstance()
    {
        var name = Regex.Replace(_newInstanceName.Text.Trim(), @"[^A-Za-z0-9 _-]", "");
        name = Regex.Replace(name, @"\s+", " ").Trim();
        if (name.Length is < 2 or > 32)
        {
            MessageBox.Show("Nazwa profilu musi mieć od 2 do 32 znaków.", "Nowy profil",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var safeName = name.Replace(' ', '-');
        var directory = Path.Combine(InstancesDirectory, safeName);
        if (Directory.Exists(directory))
        {
            MessageBox.Show("Profil o takiej nazwie już istnieje.", "Nowy profil",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Directory.CreateDirectory(directory);
        RefreshInstancePicker();
        for (var i = 0; i < _instancePicker.Items.Count; i++)
        {
            if (_instancePicker.Items[i] is GameInstanceChoice choice &&
                string.Equals(choice.DirectoryPath, directory, StringComparison.OrdinalIgnoreCase))
            {
                _instancePicker.SelectedIndex = i;
                break;
            }
        }

        _newInstanceName.Clear();
        _accountStatus.Text = "Utworzono oddzielny profil: " + name;
    }

    private void RefreshInstalledProfilePicker()
    {
        if (_installedProfilePicker.IsDisposed) return;
        var directory = CurrentGameDirectory;
        var previous = _launcherSettings.ActiveLaunchProfiles.TryGetValue(directory, out var saved)
            ? saved
            : null;

        _installedProfilePicker.Items.Clear();
        var versionsDirectory = Path.Combine(directory, "versions");
        if (Directory.Exists(versionsDirectory))
        {
            foreach (var versionDirectory in Directory.GetDirectories(versionsDirectory)
                         .OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                var id = Path.GetFileName(versionDirectory);
                if (File.Exists(Path.Combine(versionDirectory, id + ".json")))
                    _installedProfilePicker.Items.Add(id);
            }
        }

        if (_installedProfilePicker.Items.Count > 0)
        {
            var selected = previous is null ? -1 : _installedProfilePicker.Items.IndexOf(previous);
            _installedProfilePicker.SelectedIndex = selected >= 0 ? selected : 0;
        }
    }

    private void SaveSelectedLaunchProfile()
    {
        if (_installedProfilePicker.SelectedItem is string version &&
            _instancePicker.SelectedItem is GameInstanceChoice instance)
        {
            _launcherSettings.ActiveLaunchProfiles[instance.DirectoryPath] = version;
            SaveLauncherSettings();
        }
    }

    private void UpdateInstallerControls()
    {
        var isOptifine = _loaderInstallerPicker.SelectedItem?.ToString() == "OptiFine";
        _optifinePicker.Visible = isOptifine;
        _refreshOptifineButton.Visible = isOptifine;
        _installLoaderButton.Text = isOptifine
            ? "Pobierz i otwórz instalator OptiFine"
            : "Zainstaluj wybrany instalator";
    }

    private async Task InstallSelectedLoaderAsync()
    {
        if (_busy) return;
        var gameVersion = _installerVersion.SelectedItem?.ToString();
        if (string.IsNullOrWhiteSpace(gameVersion))
        {
            _installerStatus.Text = "Najpierw pobierz listę wersji Minecraft.";
            return;
        }

        var loader = _loaderInstallerPicker.SelectedItem?.ToString() ?? "Vanilla";
        _busy = true;
        _installLoaderButton.Enabled = false;
        _installerProgress.Visible = true;
        _installerStatus.Text = "Przygotowuję instalację " + loader + "…";
        try
        {
            if (loader == "OptiFine")
            {
                await InstallSelectedOptiFineAsync();
                return;
            }

            var minecraftPath = new MinecraftPath(CurrentGameDirectory);
            var launcher = new MinecraftLauncher(minecraftPath);
            string launchVersion;

            switch (loader)
            {
                case "Vanilla":
                    launchVersion = gameVersion;
                    break;

                case "Fabric":
                    var fabric = new FabricInstaller(Http);
                    launchVersion = await fabric.Install(gameVersion, minecraftPath);
                    break;

                case "Quilt":
                    var quilt = new QuiltInstaller(Http);
                    launchVersion = await quilt.Install(gameVersion, minecraftPath);
                    break;

                case "Forge":
                    var forge = new ForgeInstaller(launcher);
                    launchVersion = await forge.Install(gameVersion, new ForgeInstallOptions());
                    break;

                case "NeoForge":
                    var neoForge = new NeoForgeInstaller(launcher);
                    launchVersion = await neoForge.Install(gameVersion, new ForgeInstallOptions());
                    break;

                default:
                    throw new InvalidOperationException("Nieznany typ instalatora: " + loader);
            }

            _installerStatus.Text = "Pobieram pliki gry i zależności profilu " + launchVersion + "…";
            await launcher.InstallAsync(launchVersion);
            RefreshInstalledProfilePicker();
            SelectInstalledProfile(launchVersion);
            _installerStatus.Text = "Zainstalowano " + launchVersion + ". Profil jest gotowy do wyboru na ekranie Minecraft.";
            MessageBox.Show(
                "Zainstalowano profil:\n" + launchVersion +
                "\n\nWybierz go na ekranie Minecraft i uruchom grę.",
                "REXORX MAXX", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            _installerStatus.Text = "Instalacja " + loader + " nie powiodła się.";
            MessageBox.Show(
                "Nie udało się zainstalować " + loader + " dla Minecraft " + gameVersion +
                ".\n\n" + ex.Message,
                "REXORX MAXX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _installerProgress.Visible = false;
            _installLoaderButton.Enabled = true;
            _busy = false;
        }
    }

    private void SelectInstalledProfile(string launchVersion)
    {
        var index = _installedProfilePicker.Items.IndexOf(launchVersion);
        if (index >= 0) _installedProfilePicker.SelectedIndex = index;
    }

    private async Task LoadOptiFineVersionsAsync()
    {
        _refreshOptifineButton.Enabled = false;
        _installerStatus.Text = "Pobieram oficjalną listę OptiFine…";
        try
        {
            using var response = await Http.GetAsync("https://optifine.net/downloads");
            response.EnsureSuccessStatusCode();
            var html = await response.Content.ReadAsStringAsync();
            var document = new HtmlAgilityPack.HtmlDocument();
            document.LoadHtml(html);

            var content = document.DocumentNode.SelectSingleNode("//td[contains(@class,'content')]");
            var downloads = content?.SelectSingleNode(".//span[contains(@class,'downloads')]");
            var rows = downloads?.SelectNodes(".//tr[contains(@class,'downloadLine')]");
            var headings = downloads?.SelectNodes(".//h2");
            if (rows is null || headings is null)
                throw new InvalidDataException("Oficjalna strona OptiFine zmieniła układ — nie można odczytać listy.");

            _optifineChoices.Clear();
            _optifinePicker.Items.Clear();
            foreach (var row in rows)
            {
                var heading = headings.Where(h => h.StreamPosition < row.StreamPosition)
                    .OrderByDescending(h => h.StreamPosition).FirstOrDefault();
                var minecraftVersion = HtmlEntity.DeEntitize(heading?.InnerText ?? "")
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
                var fileCell = row.SelectSingleNode(".//td[contains(@class,'colFile')]");
                var editionText = HtmlEntity.DeEntitize(fileCell?.InnerText ?? "").Trim();
                if (string.IsNullOrWhiteSpace(minecraftVersion) ||
                    !Regex.IsMatch(minecraftVersion, @"^[0-9]+(\.[0-9]+){1,2}$") ||
                    !editionText.StartsWith("OptiFine", StringComparison.OrdinalIgnoreCase))
                    continue;

                var parts = editionText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                var edition = string.Join("_", parts.Skip(1));
                var isPreview = (row.GetAttributeValue("class", "") ?? "")
                    .Contains("downloadLinePreview", StringComparison.OrdinalIgnoreCase);
                var filename = (isPreview ? "preview_" : "") + "OptiFine_" +
                    minecraftVersion + "_" + edition + ".jar";
                var date = row.SelectSingleNode(".//td[contains(@class,'colDate')]")?.InnerText.Trim() ?? "";
                var choice = new OptifineChoice
                {
                    MinecraftVersion = minecraftVersion,
                    Display = minecraftVersion + " • " + editionText + (isPreview ? " (preview)" : "") +
                        (date.Length > 0 ? " • " + date : ""),
                    FileName = filename
                };
                _optifineChoices.Add(choice);
                _optifinePicker.Items.Add(choice);
            }

            if (_optifinePicker.Items.Count > 0) _optifinePicker.SelectedIndex = 0;
            _installerStatus.Text = "Znaleziono wersje OptiFine: " + _optifinePicker.Items.Count;
        }
        catch (Exception ex)
        {
            _installerStatus.Text = "Nie udało się pobrać listy OptiFine.";
            MessageBox.Show(ex.Message, "OptiFine", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _refreshOptifineButton.Enabled = true;
        }
    }

    private async Task InstallSelectedOptiFineAsync()
    {
        if (_optifinePicker.SelectedItem is not OptifineChoice choice)
        {
            await LoadOptiFineVersionsAsync();
            if (_optifinePicker.SelectedItem is not OptifineChoice loaded)
                throw new InvalidOperationException("Nie znaleziono wersji OptiFine.");
            choice = loaded;
        }

        var interstitialUrl = "https://optifine.net/adloadx?f=" + Uri.EscapeDataString(choice.FileName);
        using var pageResponse = await Http.GetAsync(interstitialUrl);
        pageResponse.EnsureSuccessStatusCode();
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        var document = new HtmlAgilityPack.HtmlDocument();
        document.LoadHtml(pageHtml);
        var downloadNode = document.DocumentNode.SelectSingleNode("//a[@onclick='onDownload()']");
        var href = downloadNode?.GetAttributeValue("href", null);
        if (string.IsNullOrWhiteSpace(href))
            throw new InvalidDataException("Oficjalna strona OptiFine nie zwróciła bezpośredniego linku do pliku.");

        var downloadUri = new Uri(new Uri("https://optifine.net/"), href);
        if (downloadUri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(downloadUri.Host, "optifine.net", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Adres pobierania OptiFine nie przeszedł kontroli bezpieczeństwa.");

        var downloadDirectory = Path.Combine(LauncherDataDirectory, "Downloads");
        Directory.CreateDirectory(downloadDirectory);
        var jarPath = Path.Combine(downloadDirectory, choice.FileName);
        _installerStatus.Text = "Pobieram oficjalny instalator " + choice.Display + "…";
        using (var response = await Http.GetAsync(downloadUri.AbsoluteUri, HttpCompletionOption.ResponseHeadersRead))
        {
            response.EnsureSuccessStatusCode();
            var finalUri = response.RequestMessage?.RequestUri;
            if (finalUri is null || finalUri.Scheme != Uri.UriSchemeHttps ||
                !string.Equals(finalUri.Host, "optifine.net", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Pobieranie OptiFine zostało przekierowane na nieoczekiwany adres.");

            var tempPath = jarPath + ".download";
            try
            {
                await using (var input = await response.Content.ReadAsStreamAsync())
                await using (var output = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    await input.CopyToAsync(output);

                using (ZipFile.OpenRead(tempPath)) { }
                File.Move(tempPath, jarPath, true);
            }
            finally
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }

        var java = FindJavaExecutable();
        if (java is null)
        {
            Process.Start(new ProcessStartInfo { FileName = jarPath, UseShellExecute = true });
        }
        else
        {
            var start = new ProcessStartInfo { FileName = java, UseShellExecute = false };
            start.ArgumentList.Add("-jar");
            start.ArgumentList.Add(jarPath);
            Process.Start(start);
        }

        _installerStatus.Text = "Otworzono oficjalny instalator OptiFine. Zatwierdź instalację w jego oknie, a potem odśwież profile Minecraft.";
    }

    private static string? FindJavaExecutable()
    {
        var candidates = new List<string>();
        var javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
        if (!string.IsNullOrWhiteSpace(javaHome))
        {
            candidates.Add(Path.Combine(javaHome, "bin", "javaw.exe"));
            candidates.Add(Path.Combine(javaHome, "bin", "java.exe"));
        }

        var minecraftRuntime = Path.Combine(DefaultMinecraftDirectory, "runtime");
        if (Directory.Exists(minecraftRuntime))
        {
            try
            {
                candidates.AddRange(Directory.EnumerateFiles(minecraftRuntime, "javaw.exe", SearchOption.AllDirectories)
                    .Take(10));
                candidates.AddRange(Directory.EnumerateFiles(minecraftRuntime, "java.exe", SearchOption.AllDirectories)
                    .Take(10));
            }
            catch { }
        }

        foreach (var entry in (Environment.GetEnvironmentVariable("PATH") ?? "")
                     .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            candidates.Add(Path.Combine(entry.Trim('"'), "javaw.exe"));
            candidates.Add(Path.Combine(entry.Trim('"'), "java.exe"));
        }

        return candidates.FirstOrDefault(File.Exists);
    }

    private void RefreshInstalledFiles()
    {
        if (_installedKindPicker.SelectedIndex < 0) return;
        var folderName = _installedKindPicker.SelectedIndex switch
        {
            1 => "resourcepacks",
            2 => "shaderpacks",
            _ => "mods"
        };
        var directory = Path.Combine(CurrentGameDirectory, folderName);
        Directory.CreateDirectory(directory);
        _installedFileChoices.Clear();
        _installedFilesList.Items.Clear();

        foreach (var path in Directory.EnumerateFiles(directory)
                     .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
        {
            var choice = new InstalledFileChoice
            {
                Path = path,
                Display = Path.GetFileName(path)
            };
            _installedFileChoices.Add(choice);
            _installedFilesList.Items.Add(choice);
        }

        _installedFilesStatus.Text = "Pliki w profilu: " + _installedFileChoices.Count +
            " • " + directory;
        _removeInstalledFileButton.Enabled = false;
    }

    private void RemoveSelectedInstalledFile()
    {
        var index = _installedFilesList.SelectedIndex;
        if (index < 0 || index >= _installedFileChoices.Count) return;
        var choice = _installedFileChoices[index];
        var answer = MessageBox.Show(
            "Czy na pewno usunąć plik?\n" + choice.Display,
            "Usuń dodatek", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        try
        {
            var fullPath = Path.GetFullPath(choice.Path);
            var allowedRoot = Path.GetFullPath(CurrentGameDirectory) + Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Plik leży poza folderem wybranego profilu.");

            File.Delete(fullPath);
            RefreshInstalledFiles();
            _installedFilesStatus.Text = "Usunięto: " + choice.Display;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Nie udało się usunąć pliku",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private sealed class AccountChoice
    {
        public string Key { get; init; } = "";
        public string Display { get; init; } = "";
        public bool IsMicrosoft { get; init; }
        public string LocalName { get; init; } = "";
        public JEGameAccount? MicrosoftAccount { get; init; }
        public override string ToString() => Display;
    }

    private sealed class GameInstanceChoice
    {
        public string Key { get; init; } = "";
        public string Name { get; init; } = "";
        public string DirectoryPath { get; init; } = "";
        public override string ToString() => Name;
    }

    private sealed class OptifineChoice
    {
        public string MinecraftVersion { get; init; } = "";
        public string FileName { get; init; } = "";
        public string Display { get; init; } = "";
        public override string ToString() => Display;
    }

    private sealed class InstalledFileChoice
    {
        public string Path { get; init; } = "";
        public string Display { get; init; } = "";
        public override string ToString() => Display;
    }

    private sealed class LauncherSettings
    {
        public List<string> LocalAccounts { get; set; } = new();
        public string? ActiveAccountKey { get; set; }
        public string ActiveInstanceKey { get; set; } = "default";
        public int RamGb { get; set; } = 4;
        public Dictionary<string, string> ActiveLaunchProfiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
