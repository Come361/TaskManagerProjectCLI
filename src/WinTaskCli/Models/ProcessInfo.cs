namespace WinTaskCli.Models;

// Share the process fields used by services and the CLI.
public sealed record ProcessInfo(
    int ProcessId,
    string Name,
    double CpuPercent,
    long MemoryBytes,
    int ThreadCount);

