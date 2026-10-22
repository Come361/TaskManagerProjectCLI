namespace WinTaskCli.Models;

// Share the thread fields used by services and the CLI.
public sealed record ThreadInfo(
    int ThreadId,
    string State,
    DateTimeOffset? StartTime,
    TimeSpan TotalProcessorTime);

