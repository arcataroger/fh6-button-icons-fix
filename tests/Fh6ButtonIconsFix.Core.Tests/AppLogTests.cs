using System.Text.RegularExpressions;

namespace Fh6ButtonIconsFix.Core.Tests;

// AppLog is static, so these tests must not run beside each other or beside other users of it.
[CollectionDefinition("AppLog", DisableParallelization = true)]
public sealed class AppLogCollection;

[Collection("AppLog")]
public sealed class AppLogTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "fh6bif-log-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        AppLog.Close();
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private string LogPath => Path.Combine(_folder, "app.log");

    private string[] ReadLines()
    {
        AppLog.Close();
        return File.ReadAllLines(LogPath);
    }

    [Fact]
    public void Lines_have_timestamp_padded_level_area_and_message()
    {
        AppLog.Open(_folder);
        AppLog.Info("area", "hello");
        AppLog.Warn("area", "careful");
        AppLog.Error("area", "broken");

        var lines = ReadLines();
        Assert.Equal(3, lines.Length);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} INFO  \[area\] hello$", lines[0]);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} WARN  \[area\] careful$", lines[1]);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} ERROR \[area\] broken$", lines[2]);
    }

    [Fact]
    public void Exception_text_follows_the_line()
    {
        AppLog.Open(_folder);
        AppLog.Error("area", "failed", new InvalidOperationException("boom"));

        var text = string.Join("\n", ReadLines());
        Assert.Contains("ERROR [area] failed", text);
        Assert.Contains("System.InvalidOperationException: boom", text);
    }

    [Fact]
    public void File_is_utf8_without_bom_and_flushed_before_close()
    {
        AppLog.Open(_folder);
        AppLog.Info("area", "olá");

        using var stream = new FileStream(LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.Contains("olá", System.Text.Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public void Open_appends_to_an_existing_log()
    {
        AppLog.Open(_folder);
        AppLog.Info("area", "first");
        AppLog.Open(_folder);
        AppLog.Info("area", "second");

        var lines = ReadLines();
        Assert.Equal(2, lines.Length);
        Assert.EndsWith("first", lines[0]);
        Assert.EndsWith("second", lines[1]);
    }

    [Fact]
    public void Open_moves_a_log_over_5_MB_to_app_1_log_replacing_the_older_one()
    {
        Directory.CreateDirectory(_folder);
        using (var big = File.Create(LogPath))
            big.SetLength(AppLog.MaxBytes + 1);
        File.WriteAllText(Path.Combine(_folder, "app.1.log"), "older");

        AppLog.Open(_folder);
        AppLog.Info("area", "fresh");
        var lines = ReadLines();

        Assert.Single(lines);
        Assert.EndsWith("fresh", lines[0]);
        Assert.Equal(AppLog.MaxBytes + 1, new FileInfo(Path.Combine(_folder, "app.1.log")).Length);
    }

    [Fact]
    public void Open_keeps_a_log_of_5_MB_or_less()
    {
        Directory.CreateDirectory(_folder);
        using (var file = File.Create(LogPath))
            file.SetLength(AppLog.MaxBytes);

        AppLog.Open(_folder);
        AppLog.Close();

        Assert.False(File.Exists(Path.Combine(_folder, "app.1.log")));
    }

    [Fact]
    public void Calls_before_Open_do_nothing()
    {
        AppLog.Info("area", "ignored");
        AppLog.Warn("area", "ignored", new Exception("x"));
        AppLog.Error("area", "ignored");

        Assert.False(Directory.Exists(_folder));
        Assert.False(AppLog.IsOpen);
    }

    [Fact]
    public void Calls_after_Close_do_nothing()
    {
        AppLog.Open(_folder);
        AppLog.Info("area", "kept");
        AppLog.Close();
        AppLog.Info("area", "dropped");

        Assert.Single(File.ReadAllLines(LogPath));
    }

    [Fact]
    public void Concurrent_writes_produce_whole_lines()
    {
        AppLog.Open(_folder);
        const int threads = 8;
        const int perThread = 200;
        Parallel.For(0, threads, t =>
        {
            for (var i = 0; i < perThread; i++)
                AppLog.Info("t" + t, $"message {i} " + new string('x', 50));
        });

        var lines = ReadLines();
        Assert.Equal(threads * perThread, lines.Length);
        var pattern = new Regex(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} INFO  \[t\d\] message \d+ x{50}$");
        Assert.All(lines, line => Assert.Matches(pattern, line));
    }
}
