using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Describe process operations supplied by the service implementation.
public interface IProcessService
{
    // List readable running processes.
    IReadOnlyList<ProcessInfo> GetProcesses();
    // Find one process by PID, or return null when absent.
    ProcessInfo? GetProcess(int processId);
    // List threads belonging to a process.
    IReadOnlyList<ThreadInfo> GetThreads(int processId);
    // Attempt a safe termination and return a user-facing result message.
    bool TryKill(int processId, out string message);
}

