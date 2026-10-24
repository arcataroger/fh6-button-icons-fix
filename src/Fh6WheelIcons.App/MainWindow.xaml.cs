using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using Fh6WheelIcons.Core.Install;
using Fh6WheelIcons.Core.Profiles;
using Microsoft.Win32;

namespace Fh6WheelIcons.App;

/// <summary>The launcher window: a thin front end over Core. Every game-file operation runs on a background thread.</summary>
public partial class MainWindow : Window
{
    private const int StripCount = 8;

    // Window width from which the wheel card moves to a second column, as in the prototype.
    private const double WideLayoutWidth = 900;

    // Width of the action area from which two buttons fit side by side.
    private const double SideBySideActionsWidth = 440;
    private const string RepositoryUrl = "https://github.com/marinsgabriel1997/fh6-wheel-icons";

    private sealed record ProfileItem(ProfileLoadResult Result)
    {
        public string Display => Result.IsValid ? Result.Profile!.Name : Result.FolderName + " (invalid)";
    }

    private sealed record PreviewItem(BitmapImage Image, string Caption);

    private readonly AppStore _store;
    private readonly Installer _installer;
    private InstallStatus? _status;
    private string? _error;
    private string _progress = "";
    private bool _busy;
    private int _statusRequest;
    private bool _noProfiles;
    private int _iconCount;
    private bool _showAllIcons;
    private bool _wideLayout;

    public MainWindow()
    {
        InitializeComponent();
        DarkTitleBar.Apply(this);

        var dataDir = Environment.GetEnvironmentVariable("FH6WI_DATA_DIR");
        _store = new AppStore(string.IsNullOrWhiteSpace(dataDir) ? AppStore.DefaultRoot : dataDir);
        _installer = new Installer(_store, new GameProcess());

        var version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var plus = version.IndexOf('+');
        VersionText.Text = "Version " + (plus >= 0 ? version[..plus] : version);
        BackupPath.Text = _store.RootFolder;

        LoadProfiles();
        UpdateUi();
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
            DialogWindow.Notice(this, "Not a Forza Horizon 6 folder", "Pick the game's Content folder.");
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
        await RefreshStatusAsync();
    }

    // ---- Profiles ----

    private void LoadProfiles()
    {
        var results = ProfileLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "profiles"));
        _noProfiles = results.Count == 0;
        ProfileBox.ItemsSource = results.Select(r => new ProfileItem(r)).ToList();
        ProfileBox.SelectedIndex = results.Count > 0 ? 0 : -1;
    }

    private void OnProfileChanged(object sender, SelectionChangedEventArgs e)
    {
        var items = SelectedProfile?.Profile?.Buttons
            .Select(b => new PreviewItem(LoadIcon(b.IconPath), $"{b.Number}  {b.Label}"))
            .ToList() ?? [];
        PreviewAll.ItemsSource = items;
        PreviewStrip.ItemsSource = items.Take(StripCount).ToList();
        _iconCount = items.Count;
        _showAllIcons = false;
        UpdateUi();
    }

    private static BitmapImage LoadIcon(string path)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(path);
        image.DecodePixelWidth = 128; // the sources are large; the preview is drawn at 48 px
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
        _error = null;
        UpdateUi();
        if (install is null)
            return;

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
        _error = error;
        UpdateUi();
    }

    // ---- Operations ----

    private void OnPrimary(object sender, RoutedEventArgs e) => RunAction((PrimaryButton.Tag as StatusAction)?.Kind);

    private void OnSecondary(object sender, RoutedEventArgs e) => RunAction((SecondaryButton.Tag as StatusAction)?.Kind);

    private async void RunAction(ActionKind? kind)
    {
        switch (kind)
        {
            case ActionKind.Browse:
                OnBrowse(this, new RoutedEventArgs());
                break;
            case ActionKind.Install:
                await ApplyAsync();
                break;
            case ActionKind.Restore:
                await RestoreAsync();
                break;
            case ActionKind.Adopt:
                await AdoptAsync();
                break;
            case ActionKind.Retry:
                await RefreshStatusAsync();
                break;
        }
    }

    private async Task ApplyAsync()
    {
        var install = SelectedInstall;
        var profile = SelectedProfile?.Profile;
        if (install is null || profile is null || !ConfirmFaq())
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

    private async Task RestoreAsync()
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

    private async Task AdoptAsync()
    {
        var install = SelectedInstall;
        if (install is null || !ConfirmFaq())
            return;

        if (!DialogWindow.Confirm(this, "Use the current files as originals?",
                "Do this only after a game update or a file verification in the Xbox app or Steam. The current files will be backed up first.",
                "Use current files"))
            return;

        await RunOperationAsync(progress =>
        {
            _installer.Adopt(install, progress);
            return null;
        });
    }

    /// <summary>The first time the player changes game files, asks them to confirm the Forza FAQ warning; remembers the answer.</summary>
    private bool ConfirmFaq()
    {
        try
        {
            if (_store.FaqAcknowledgedOn is not null)
                return true;
            if (!DialogWindow.ConfirmFaq(this))
                return false;
            _store.FaqAcknowledgedOn = DateOnly.FromDateTime(DateTime.Now);
            return true;
        }
        catch (Exception ex)
        {
            ShowError(ex);
            return false;
        }
    }

    /// <summary>Runs a Core operation off the UI thread. The operation may return a notice to show afterwards.</summary>
    private async Task RunOperationAsync(Func<IProgress<string>, string?> operation)
    {
        var progress = new Progress<string>(message =>
        {
            _progress = message;
            UpdateUi();
        });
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
            DialogWindow.Notice(this, "Installed with a note", notice);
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
        DialogWindow.Notice(this, "Something went wrong", text);
    }

    // ---- UI state ----

    private void SetBusy(bool busy, string progress = "")
    {
        _busy = busy;
        _progress = progress;
        UpdateUi();
    }

    /// <summary>Redraws everything that depends on the current state: status card, wheel card and buttons.</summary>
    private void UpdateUi()
    {
        var profile = SelectedProfile;
        var presentation = StatusPresentation.From(new StatusPresentation.Input(
            SelectedInstall is not null, _busy, _progress, _error, _status,
            profile?.Profile?.Id, profile?.Profile?.Name, profile?.IsValid == true));

        StatusTitle.Text = presentation.Title;
        StatusBody.Text = presentation.Body;
        StatusBody.Visibility = presentation.Body.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        StatusDot.Fill = StatusStripe.Background = (Brush)FindResource(presentation.Tone switch
        {
            StatusTone.Installed => "SuccessBrush",
            StatusTone.Warning => "WarningBrush",
            StatusTone.Error => "ErrorBrush",
            StatusTone.Busy => "TextSecondaryBrush",
            _ => "AccentBrush",
        });
        Busy.Visibility = presentation.Tone == StatusTone.Busy ? Visibility.Visible : Visibility.Collapsed;
        ShowAction(PrimaryButton, presentation.Primary);
        ShowAction(SecondaryButton, presentation.Secondary);
        LayoutActions();

        var install = SelectedInstall;
        InstallBox.IsEnabled = install is not null && !_busy;
        ProfileBox.IsEnabled = BrowseButton.IsEnabled = !_busy;
        NoGameText.Visibility = install is null && !_busy ? Visibility.Visible : Visibility.Collapsed;
        var brush = (Brush)FindResource(install is null ? "WarningBrush" : "TextBrush");
        InstallStore.Foreground = InstallVersion.Foreground = brush;
        InstallStore.Text = install is null ? "—" : install.Store switch
        {
            GameStore.Xbox => "Xbox app",
            GameStore.Steam => "Steam (untested)",
            _ => "Folder picked by hand",
        };
        InstallVersion.Text = install?.Version ?? "—";
        OpenBackupButton.IsEnabled = Directory.Exists(_store.RootFolder);

        var errors = _noProfiles
            ? "No wheel profiles found next to the app."
            : profile is { IsValid: false } ? string.Join(Environment.NewLine, profile.Errors) : "";
        ProfileErrors.Text = errors;
        ProfileErrors.Visibility = errors.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        // The wide layout has room for every icon, so it always shows the full grid.
        var showAll = _wideLayout || _showAllIcons;
        SeeAllButton.Visibility = !_wideLayout && _iconCount > StripCount ? Visibility.Visible : Visibility.Collapsed;
        SeeAllButton.Content = _showAllIcons ? "Show fewer" : $"See all {_iconCount}";
        PreviewStrip.Visibility = showAll ? Visibility.Collapsed : Visibility.Visible;
        PreviewAllScroll.Visibility = showAll ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowAction(Button button, StatusAction? action)
    {
        button.Tag = action;
        button.Visibility = action is null ? Visibility.Collapsed : Visibility.Visible;
        button.Content = action?.Label;
        button.IsEnabled = action is { Enabled: true } && !_busy;
    }

    private void OnSeeAll(object sender, RoutedEventArgs e)
    {
        _showAllIcons = !_showAllIcons;
        UpdateUi();
    }

    // Two buttons sit side by side when there is room, otherwise one above the other.
    private void LayoutActions()
    {
        var primary = PrimaryButton.Visibility == Visibility.Visible;
        var secondary = SecondaryButton.Visibility == Visibility.Visible;
        Actions.Visibility = primary || secondary ? Visibility.Visible : Visibility.Collapsed;
        var sideBySide = primary && secondary && Actions.ActualWidth >= SideBySideActionsWidth;
        Actions.ColumnDefinitions[1].Width = sideBySide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetColumn(SecondaryButton, sideBySide ? 1 : 0);
        Grid.SetRow(SecondaryButton, sideBySide ? 0 : 1);
        SecondaryButton.Margin = !primary ? default : sideBySide ? new Thickness(10, 0, 0, 0) : new Thickness(0, 10, 0, 0);
    }

    private void OnActionsSizeChanged(object sender, SizeChangedEventArgs e) => LayoutActions();

    // One column on narrow windows. On wide ones the wheel card fills a second column and the
    // icon grid scrolls inside it; the window itself never scrolls.
    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var wide = e.NewSize.Width >= WideLayoutWidth;
        if (wide == _wideLayout)
            return;
        _wideLayout = wide;
        WideColumn.Width = wide ? new GridLength(1.1, GridUnitType.Star) : new GridLength(0);
        Grid.SetColumn(WheelCard, wide ? 1 : 0);
        Grid.SetRow(WheelCard, wide ? 1 : 3);
        Grid.SetRowSpan(WheelCard, wide ? 3 : 1);
        WheelCard.Margin = wide ? new Thickness(18, 0, 0, 0) : default;
        WheelCard.VerticalAlignment = wide ? VerticalAlignment.Stretch : VerticalAlignment.Top;
        UpdateUi();
    }

    private void OnOpenBackup(object sender, RoutedEventArgs e)
    {
        if (Directory.Exists(_store.RootFolder))
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_store.RootFolder}\"") { UseShellExecute = true });
    }

    private void OnHelp(object sender, RoutedEventArgs e) => OpenLink(RepositoryUrl + "#readme");

    private void OnGitHub(object sender, RoutedEventArgs e) => OpenLink(RepositoryUrl);

    private static void OpenLink(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    private void OnFaqNavigate(object sender, RequestNavigateEventArgs e)
    {
        OpenLink(e.Uri.AbsoluteUri);
        e.Handled = true;
    }

    private static bool SamePath(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(a), Path.TrimEndingDirectorySeparator(b), StringComparison.OrdinalIgnoreCase);
}
