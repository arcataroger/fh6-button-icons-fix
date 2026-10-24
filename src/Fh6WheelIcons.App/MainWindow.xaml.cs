using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using Fh6WheelIcons.Core.Install;
using Fh6WheelIcons.Core.Profiles;
using Microsoft.Win32;

namespace Fh6WheelIcons.App;

/// <summary>The launcher window: a thin front end over Core. Every game-file operation runs on a background thread.</summary>
public partial class MainWindow : Window
{
    private sealed record ProfileItem(ProfileLoadResult Result)
    {
        public string Display => Result.IsValid ? Result.Profile!.Name : Result.FolderName + " (invalid)";
    }

    private sealed record PreviewItem(BitmapImage Image, string Caption);

    private readonly AppStore _store;
    private readonly Installer _installer;
    private InstallStatus? _status;
    private bool _busy;
    private int _statusRequest;

    public MainWindow()
    {
        InitializeComponent();

        var dataDir = Environment.GetEnvironmentVariable("FH6WI_DATA_DIR");
        _store = new AppStore(string.IsNullOrWhiteSpace(dataDir) ? AppStore.DefaultRoot : dataDir);
        _installer = new Installer(_store, new GameProcess());

        var version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var plus = version.IndexOf('+');
        Title = "fh6-wheel-icons " + (plus >= 0 ? version[..plus] : version);

        LoadProfiles();
        UpdateButtons();
        Loaded += async (_, _) => await DetectInstallsAsync();
    }

    private GameInstall? SelectedInstall => InstallBox.SelectedItem as GameInstall;
    private ProfileLoadResult? SelectedProfile => (ProfileBox.SelectedItem as ProfileItem)?.Result;

    // ---- Game folder ----

    private async Task DetectInstallsAsync()
    {
        SetBusy(true, "Looking for Forza Horizon 6");
        var installs = new List<GameInstall>();
        try
        {
            var (detected, last) = await Task.Run(() =>
            {
                string? lastFolder = null;
                try
                {
                    lastFolder = _store.LastGameFolder;
                }
                catch (InstallException)
                {
                    // A damaged state file is reported when the status is computed.
                }

                var list = GameLocator.Detect().ToList();
                var lastInstall = lastFolder is null ? null : GameLocator.FromFolder(lastFolder, GameStore.Manual);
                return (list, lastInstall);
            });
            installs.AddRange(detected);
            if (last is not null && !installs.Any(i => SamePath(i.ContentPath, last.ContentPath)))
                installs.Add(last);

            InstallBox.ItemsSource = installs;
            InstallBox.SelectedItem = last is null
                ? installs.FirstOrDefault()
                : installs.First(i => SamePath(i.ContentPath, last.ContentPath));
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
        finally
        {
            SetBusy(false);
        }

        if (installs.Count == 0)
            InstallInfo.Text = "Forza Horizon 6 was not found. Use Browse to pick the game's Content folder.";
        await RefreshStatusAsync();
    }

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Pick the Forza Horizon 6 Content folder" };
        if (dialog.ShowDialog(this) != true)
            return;

        var install = GameLocator.FromFolder(dialog.FolderName, GameStore.Manual);
        if (install is null)
        {
            MessageBox.Show(this, "This folder is not a Forza Horizon 6 install. Pick the game's Content folder.",
                Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var installs = (InstallBox.ItemsSource as IEnumerable<GameInstall>)?.ToList() ?? [];
        var existing = installs.FirstOrDefault(i => SamePath(i.ContentPath, install.ContentPath));
        if (existing is null)
        {
            installs.Add(install);
            InstallBox.ItemsSource = installs;
            existing = install;
        }

        InstallBox.SelectedItem = existing;
    }

    private async void OnInstallChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SelectedInstall is { } install)
        {
            InstallInfo.Text = install.Store switch
            {
                GameStore.Xbox => $"Store: Xbox app · Version {install.Version}",
                GameStore.Steam => $"Store: Steam (untested) · Version {install.Version}",
                _ => $"Store: Folder picked by hand · Version {install.Version}",
            };
        }

        await RefreshStatusAsync();
    }

    // ---- Profiles ----

    private void LoadProfiles()
    {
        var results = ProfileLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "profiles"));
        ProfileBox.ItemsSource = results.Select(r => new ProfileItem(r)).ToList();
        ProfileBox.SelectedIndex = results.Count > 0 ? 0 : -1;
        ProfileInfo.Text = results.Count == 0 ? "No profiles found in the profiles folder next to the app." : "";
    }

    private void OnProfileChanged(object sender, SelectionChangedEventArgs e)
    {
        var result = SelectedProfile;
        ProfileErrors.Text = result is { IsValid: false } ? string.Join(Environment.NewLine, result.Errors) : "";
        PreviewList.ItemsSource = result?.Profile?.Buttons
            .Select(b => new PreviewItem(LoadIcon(b.IconPath), $"{b.Number}  {b.Label}"))
            .ToList();
        UpdateButtons();
    }

    private static BitmapImage LoadIcon(string path)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(path);
        image.DecodePixelWidth = 128; // the sources are large; the preview is drawn at 64 px
        image.EndInit();
        image.Freeze();
        return image;
    }

    // ---- Status ----

    private async Task RefreshStatusAsync()
    {
        var install = SelectedInstall;
        var request = ++_statusRequest;
        _status = null;
        if (install is null)
        {
            StatusText.Text = "";
            UpdateButtons();
            return;
        }

        StatusText.Text = "Status: checking…";
        UpdateButtons();
        InstallStatus? status = null;
        string? error = null;
        try
        {
            status = await Task.Run(() => _installer.GetStatus(install));
        }
        catch (Exception ex)
        {
            error = ex is InstallException ? ex.Message : $"Unexpected error: {ex.Message}";
        }

        if (request != _statusRequest)
            return; // a newer selection superseded this check

        _status = status;
        StatusText.Text = "Status: " + (status?.Message ?? error);
        UpdateButtons();
    }

    // ---- Operations ----

    private async void OnApply(object sender, RoutedEventArgs e)
    {
        var install = SelectedInstall;
        var profile = SelectedProfile?.Profile;
        if (install is null || profile is null)
            return;

        await RunOperationAsync(progress =>
        {
            var result = _installer.Apply(install, profile, progress);
            return result.SkippedLanguages.Count == 0
                ? null
                : "The Settings list was not patched for these languages:" + Environment.NewLine
                    + string.Join(", ", result.SkippedLanguages);
        });
    }

    private async void OnRestore(object sender, RoutedEventArgs e)
    {
        var install = SelectedInstall;
        if (install is null)
            return;

        await RunOperationAsync(progress =>
        {
            _installer.Restore(install, progress);
            return null;
        });
    }

    private async void OnAdopt(object sender, RoutedEventArgs e)
    {
        var install = SelectedInstall;
        if (install is null)
            return;

        var answer = MessageBox.Show(this,
            "Use the current game files as the new originals? Do this only after a game update or a file verification in the Xbox app or Steam. The current files will be backed up first.",
            Title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
            return;

        await RunOperationAsync(progress =>
        {
            _installer.Adopt(install, progress);
            return null;
        });
    }

    /// <summary>Runs a Core operation off the UI thread. The operation may return a notice to show afterwards.</summary>
    private async Task RunOperationAsync(Func<IProgress<string>, string?> operation)
    {
        var progress = new Progress<string>(message => ProgressText.Text = message);
        SetBusy(true);
        string? notice = null;
        try
        {
            notice = await Task.Run(() => operation(progress));
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
        finally
        {
            SetBusy(false);
        }

        if (notice is not null)
            MessageBox.Show(this, notice, Title, MessageBoxButton.OK, MessageBoxImage.Information);
        await RefreshStatusAsync();
    }

    private void ShowError(Exception ex)
    {
        var text = ex switch
        {
            InstallException { AccessDenied: true } => ex.Message + " Try running fh6-wheel-icons as administrator.",
            InstallException => ex.Message,
            _ => $"Unexpected error: {ex.Message}",
        };
        MessageBox.Show(this, text, Title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    // ---- UI state ----

    private void SetBusy(bool busy, string progress = "")
    {
        _busy = busy;
        ProgressText.Text = progress;
        Busy.Visibility = busy ? Visibility.Visible : Visibility.Hidden;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        InstallBox.IsEnabled = ProfileBox.IsEnabled = BrowseButton.IsEnabled = !_busy;
        var status = _status;
        ApplyButton.IsEnabled = !_busy && SelectedInstall is not null && SelectedProfile?.IsValid == true && status?.CanApply == true;
        RestoreButton.IsEnabled = !_busy && status?.CanRestore == true;
        AdoptButton.IsEnabled = !_busy;
        AdoptButton.Visibility = status?.CanAdopt == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnFaqNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }

    private static bool SamePath(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(a), Path.TrimEndingDirectorySeparator(b), StringComparison.OrdinalIgnoreCase);
}
