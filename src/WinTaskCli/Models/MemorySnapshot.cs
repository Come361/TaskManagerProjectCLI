namespace WinTaskCli.Models;

// Store physical RAM totals in bytes with the top processes.
public sealed record MemorySnapshot(
    DateTimeOffset CapturedAt,
    ulong TotalBytes,
    ulong AvailableBytes,
    IReadOnlyList<ProcessInfo> TopProcesses)
{
    // Derive used RAM from the total and available values.
    public ulong UsedBytes => TotalBytes - AvailableBytes;
}

