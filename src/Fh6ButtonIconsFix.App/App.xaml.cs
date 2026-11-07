using System.Configuration;
using System.Data;
using System.IO;
using System.Reflection;
using System.Windows;
using Fh6ButtonIconsFix.Core;
using Fh6ButtonIconsFix.Core.Install;

namespace Fh6ButtonIconsFix.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    /// <summary>The data folder of this run, resolved before the window so the log can open first.</summary>
    internal static AppStore Store { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        var dataDir = Environment.GetEnvironmentVariable("FH6BIF_DATA_DIR");
        var customDir = !string.IsNullOrWhiteSpace(dataDir);
        var migration = "not needed (custom data folder)";
        string root;
        if (customDir)
        {
            root = dataDir!;
        }
        else
        {
            root = ResolveDefaultRoot(out migration);
        }

        Store = new AppStore(root);
        AppLog.Open(Path.Combine(root, "logs"));

        DispatcherUnhandledException += (_, args) => AppLog.Error("app", "Unhandled exception on the UI thread", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                AppLog.Error("app", $"Unhandled exception (terminating: {args.IsTerminating})", ex);
            else
                AppLog.Error("app", $"Unhandled non-exception object (terminating: {args.IsTerminating}): {args.ExceptionObject}");
        };
        TaskScheduler.UnobservedTaskException += (_, args) => AppLog.Error("app", "Unobserved task exception", args.Exception);

        var version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
        AppLog.Info("app", $"Session start: version {version}, {Environment.OSVersion}, .NET {Environment.Version}");
        AppLog.Info("app", $"Data folder {root}, exe folder {AppContext.BaseDirectory}, FH6BIF_DATA_DIR {(customDir ? "set" : "not set")}, legacy data folder migration: {migration}");

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppLog.Info("app", $"Session end (exit code {e.ApplicationExitCode})");
        AppLog.Close();
        base.OnExit(e);
    }

    // Moves the pre-0.3.0 data folder to the new name. If the move fails, keep using the old folder so the backups stay reachable.
    private static string ResolveDefaultRoot(out string migration)
    {
        try
        {
            var legacyExists = Directory.Exists(AppStore.LegacyDefaultRoot);
            AppStore.MigrateLegacyRoot(AppStore.LegacyDefaultRoot, AppStore.DefaultRoot);
            migration = legacyExists && !Directory.Exists(AppStore.LegacyDefaultRoot)
                ? "moved the old folder to the new name"
                : "not needed";
            return AppStore.DefaultRoot;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            migration = $"failed, using the old folder ({ex.GetType().Name}: {ex.Message})";
            return AppStore.LegacyDefaultRoot;
        }
    }
}
