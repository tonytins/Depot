using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Depot.Playing;

/// <summary>One game being played by depot-player, in a window of its own.</summary>
/// <remarks>
/// depot-player ends the game when its standard input does, saving what the game remembers. That's how it's stopped, and
/// it's what happens if Depot is gone.
/// </remarks>
public sealed class GamePlayer
{
    /// <summary>How long it has to end by itself before it's ended.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    private const string Prefix = "depot-player: ";

    private readonly Process process;

    private GamePlayer(Process process) => this.process = process;

    /// <summary>A script printed a line. It comes on another thread, as the others do.</summary>
    public event Action<string>? Printed;

    /// <summary>Something went wrong, or was left out.</summary>
    public event Action<string>? Reported;

    /// <summary>The game ended, after everything it said, with its exit status.</summary>
    public event Action<int>? Ended;

    /// <summary>Gets ready to play the game in <paramref name="folder"/> with the depot-player at <paramref name="executable"/>.</summary>
    public static GamePlayer For(string executable, string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(executable);
        ArgumentException.ThrowIfNullOrEmpty(folder);
        ProcessStartInfo start = new(executable, [folder, "--until-input-ends"])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
        };
        return new GamePlayer(new Process { StartInfo = start });
    }

    /// <summary>Starts the game.</summary>
    /// <exception cref="Win32Exception">depot-player couldn't be started.</exception>
    public void Start()
    {
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                Printed?.Invoke(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
                Reported?.Invoke(e.Data.StartsWith(Prefix, StringComparison.Ordinal) ? e.Data[Prefix.Length..] : e.Data);
        };
        try
        {
            process.Start();
        }
        catch
        {
            process.Dispose();
            throw;
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        _ = Task.Run(async () =>
        {
            // This waits for the last of what it says, too.
            await process.WaitForExitAsync();
            var status = process.ExitCode;
            process.Dispose();
            Ended?.Invoke(status);
        });
    }

    /// <summary>Ends the game without waiting for it, by force if it doesn't end by itself. One that's over is left alone.</summary>
    public void Stop()
    {
        try
        {
            process.StandardInput.Close();
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            await Task.Delay(Patience);
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or AggregateException)
            {
                // It ended by itself.
            }
        });
    }
}
