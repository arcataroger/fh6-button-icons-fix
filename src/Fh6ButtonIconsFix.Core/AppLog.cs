using System.Text;

namespace Fh6ButtonIconsFix.Core;

/// <summary>
/// Local diagnostic log, one line per event. Every call does nothing until <see cref="Open"/> is called,
/// and a failing write never reaches the caller.
/// </summary>
public static class AppLog
{
    public const string FileName = "app.log";
    public const string PreviousFileName = "app.1.log";
    public const long MaxBytes = 5L * 1024 * 1024;

    private static readonly object Gate = new();
    private static StreamWriter? _writer;
    private static string? _path;

    /// <summary>Folder of the open log, or null when closed.</summary>
    public static string? LogsFolder { get; private set; }

    public static bool IsOpen
    {
        get
        {
            lock (Gate)
                return _writer is not null;
        }
    }

    /// <summary>Opens the log in <paramref name="logsFolder"/>, rotating a file larger than 5 MB to app.1.log.</summary>
    public static void Open(string logsFolder)
    {
        lock (Gate)
        {
            CloseLocked();
            try
            {
                Directory.CreateDirectory(logsFolder);
                var path = Path.Combine(logsFolder, FileName);
                var info = new FileInfo(path);
                if (info.Exists && info.Length > MaxBytes)
                    File.Move(path, Path.Combine(logsFolder, PreviousFileName), overwrite: true);

                var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
                _path = path;
                LogsFolder = logsFolder;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _writer = null;
            }
        }
    }

    public static void Close()
    {
        lock (Gate)
            CloseLocked();
    }

    public static void Info(string area, string message) => Write("INFO ", area, message, null);

    public static void Warn(string area, string message, Exception? ex = null) => Write("WARN ", area, message, ex);

    public static void Error(string area, string message, Exception? ex = null) => Write("ERROR", area, message, ex);

    private static void CloseLocked()
    {
        try
        {
            _writer?.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Nothing to do when the log cannot be closed cleanly.
        }
        _writer = null;
        _path = null;
        LogsFolder = null;
    }

    private static void Write(string level, string area, string message, Exception? ex)
    {
        lock (Gate)
        {
            if (_writer is null)
                return;
            try
            {
                var text = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} [{area}] {message}";
                if (ex is not null)
                    text += Environment.NewLine + ex;
                _writer.WriteLine(text);
            }
            catch (Exception io) when (io is IOException or UnauthorizedAccessException or ObjectDisposedException)
            {
                // A failing log must never break the app.
            }
        }
    }
}
