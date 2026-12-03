namespace WinTaskCli.Models;

// Hold the fields for a Windows service row and optional detail view.
public sealed record WindowsServiceInfo(
    string Name,
    string DisplayName,
    string State,
    string? StartupType = null,
    string? Description = null,
    int? HostProcessId = null);