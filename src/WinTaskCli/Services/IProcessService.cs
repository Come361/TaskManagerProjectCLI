using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Describe process operations supplied by the service implementation.
public interface IProcessService
{
    // List readable running processes.
    IReadOnlyList<ProcessInfo> GetProcesses();
    // List readable running processes whose names contain the filter text.
    IReadOnlyList<ProcessInfo> GetProcesses(string? nameFilter);
    // Find one process by PID, or return null when absent.
    ProcessInfo? GetProcess(int processId);
    // List threads belonging to a process.
    IReadOnlyList<ThreadInfo> GetThreads(int processId);
    // Attempt a safe termination and return a user-facing result message.
    bool TryKill(int processId, out string message);
    // Start the chosen executable and return its PID or a user-facing error.
    bool TryStart(string executable, out int processId, out string message);
}

