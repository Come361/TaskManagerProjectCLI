namespace WinTaskCli.Models;

// Store one CPU sample, its busiest processes, and all readable process CPU values.
public sealed record CpuSnapshot(
    DateTimeOffset CapturedAt,
    double TotalUsagePercent,
    IReadOnlyList<ProcessInfo> TopProcesses,
    IReadOnlyDictionary<int, double> ProcessCpuPercent);

