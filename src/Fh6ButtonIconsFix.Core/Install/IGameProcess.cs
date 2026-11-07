using System.Diagnostics;

namespace Fh6ButtonIconsFix.Core.Install;

/// <summary>Tells whether the game is running; abstracted so tests do not depend on real processes.</summary>
public interface IGameProcess
{
    bool IsRunning();
}

public sealed class GameProcess : IGameProcess
{
    public bool IsRunning()
    {
        var processes = Process.GetProcessesByName(GameFiles.ProcessName);
        foreach (var process in processes)
            process.Dispose();
        return processes.Length > 0;
    }
}
