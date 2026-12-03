namespace WinTaskCli.Models;

// Share the process fields used by services and the CLI.
public sealed record ProcessInfo(
    int ProcessId,
    string Name,
    double CpuPercent,
    long MemoryBytes,
    int ThreadCount,
    DateTimeOffset? StartedAt = null,
    // Past peak working-set memory in bytes, or null if Windows denies it.
    long? PeakMemoryBytes = null);

