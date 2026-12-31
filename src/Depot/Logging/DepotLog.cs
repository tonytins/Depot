using NLog;
using NLog.Config;
using NLog.Targets;

namespace Depot.Logging;

/// <summary>
/// A window's log, through NLog, which the Log tab shows: what depot-render says on standard error, and what Hudini
/// left out or couldn't find in each picture. It's kept in memory only, for as long as the window is open.
/// </summary>
/// <remarks>
/// Each window has its own <see cref="LogFactory"/>, rather than NLog's global one, so windows, and tests, don't
/// share lines. Adapted from Roundhouse's log (Unlicense).
/// </remarks>
public sealed class DepotLog : IDisposable
{
    /// <summary>What every line looks like: the time, the level, who said it, and the message.</summary>
    public const string Layout = "${date:format=HH\\:mm\\:ss} ${level:uppercase=true:padding=-5} ${logger}: ${message}";

    private readonly LogFactory factory = new();

    public DepotLog()
    {
        LoggingConfiguration configuration = new(factory);
        configuration.AddRule(LogLevel.Info, LogLevel.Fatal, Buffer);
        factory.Configuration = configuration;
        Renderer = factory.GetLogger("depot-render");
        Hudini = factory.GetLogger("Hudini");
        Depot = factory.GetLogger("Depot");
        Player = factory.GetLogger("depot-player");
    }

    /// <summary>The lines the Log tab shows, the newest last.</summary>
    public LogBuffer Buffer { get; } = new() { Layout = Layout };

    /// <summary>What depot-render says on standard error.</summary>
    public Logger Renderer { get; }

    /// <summary>What Hudini left out of a picture, or couldn't find for it.</summary>
    public Logger Hudini { get; }

    /// <summary>What Depot couldn't do that gets in no one's way.</summary>
    public Logger Depot { get; }

    /// <summary>What a game's scripts print, and what goes wrong as it's played.</summary>
    public Logger Player { get; }

    public void Dispose() => factory.Dispose();
}

/// <summary>
/// The log's newest lines, at most <see cref="Capacity"/>, for the Log tab. NLog writes to it from whichever thread
/// logs, such as the one reading depot-render's standard error, so it keeps its lines under a lock, and
/// <see cref="Added"/> comes on that thread too.
/// </summary>
public sealed class LogBuffer : TargetWithLayout
{
    /// <summary>How many lines are kept; older ones go first.</summary>
    public const int Capacity = 2000;

    private readonly Queue<string> lines = new();
    private readonly Lock gate = new();

    public LogBuffer() => Name = "buffer";

    /// <summary>A line was logged, on the thread that logged it.</summary>
    public event Action<string>? Added;

    /// <summary>The lines kept, oldest first.</summary>
    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (gate)
                return [.. lines];
        }
    }

    protected override void Write(LogEventInfo logEvent)
    {
        var line = RenderLogEvent(Layout, logEvent);
        lock (gate)
        {
            lines.Enqueue(line);
            while (lines.Count > Capacity)
                lines.Dequeue();
        }

        Added?.Invoke(line);
    }
}
