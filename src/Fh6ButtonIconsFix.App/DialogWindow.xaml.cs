using System.Diagnostics;
using System.Windows;
using Fh6ButtonIconsFix.Core;
using System.Windows.Navigation;

namespace Fh6ButtonIconsFix.App;

/// <summary>The themed replacement for MessageBox: a heading, a message and one or two buttons.</summary>
public partial class DialogWindow : Window
{
    private DialogWindow(string heading, string message, string okLabel, string? cancelLabel, bool showFaqLink)
    {
        InitializeComponent();
        DarkTitleBar.Apply(this);
        HeadingText.Text = heading;
        MessageText.Text = message;
        OkButton.Content = okLabel;
        CancelButton.Content = cancelLabel;
        CancelButton.Visibility = cancelLabel is null ? Visibility.Collapsed : Visibility.Visible;
        FaqText.Visibility = showFaqLink ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Shows a message with a single OK button.</summary>
    public static void Notice(Window owner, string heading, string message)
    {
        AppLog.Info("dialog", $"Shown \"{heading}\": {Flatten(message)}");
        new DialogWindow(heading, message, "OK", null, false) { Owner = owner }.ShowDialog();
    }

    /// <summary>Asks a yes/no question; returns true when the player confirms.</summary>
    public static bool Confirm(Window owner, string heading, string message, string confirmLabel)
    {
        AppLog.Info("dialog", $"Shown \"{heading}\": {Flatten(message)}");
        var answer = new DialogWindow(heading, message, confirmLabel, "Cancel", false) { Owner = owner }.ShowDialog() == true;
        AppLog.Info("dialog", $"Answer to \"{heading}\": {(answer ? confirmLabel : "Cancel")}");
        return answer;
    }

    /// <summary>The first-run warning about modifying game files, with a link to the Forza Support FAQ.</summary>
    public static bool ConfirmFaq(Window owner)
    {
        AppLog.Info("dialog", "Shown \"Before you install\" (FAQ warning)");
        var answer = ShowFaq(owner);
        AppLog.Info("dialog", $"Answer to the FAQ warning: {(answer ? "I understand" : "Cancel")}");
        return answer;
    }

    private static string Flatten(string message) => message.Replace(Environment.NewLine, " ");

    private static bool ShowFaq(Window owner) =>
        new DialogWindow("Before you install",
            "FH6 Button Icons Fix changes Forza Horizon 6 UI files on your computer. The Forza Support FAQ says modifying game files is not allowed, so use it at your own risk. You can restore the original game files at any time from this window.",
            "I understand", "Cancel", true) { Owner = owner }.ShowDialog() == true;

    private void OnOk(object sender, RoutedEventArgs e) => DialogResult = true;

    private void OnNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }
}
