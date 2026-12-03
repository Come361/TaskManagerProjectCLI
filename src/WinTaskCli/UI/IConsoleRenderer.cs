using WinTaskCli.Models;

namespace WinTaskCli.UI;

// Define the output and prompt operations the command layer needs.
public interface IConsoleRenderer
{
    // Show command syntax.
    void ShowHelp();
    // Show a user-facing error.
    void ShowError(string message);
    // Show a plain status line.
    void WriteLine(string message);
    // Read the next command from the open CLI window.
    string? ReadCommand();
    // Ask for the required kill confirmation.
    bool ConfirmKill(int processId);
    // Show a process list.
    void ShowProcesses(IReadOnlyList<ProcessInfo> processes, IReadOnlyDictionary<int, double> processCpuPercent);
    // Show the interactive overview and its available commands.
    void ShowDashboard(CpuSnapshot cpu, MemorySnapshot memory, IReadOnlyList<ProcessInfo> processes,
        string sortLabel, bool refreshing);
    // Show total CPU and the busiest processes.
    void ShowCpu(CpuSnapshot snapshot);
    // Show RAM totals and the largest processes.
    void ShowMemory(MemorySnapshot snapshot);
    // Show one process summary.
    void ShowProcess(ProcessInfo process, double? cpuPercent);
    // Show the live single-process panel.
    void ShowWatch(ProcessInfo process, bool refreshing);
    // Show a process thread list.
    void ShowThreads(IReadOnlyList<ThreadInfo> threads);
    // Show the live Windows services panel.
    void ShowServices(IReadOnlyList<WindowsServiceInfo> services, DateTimeOffset updatedAt, bool refreshing, string? nameFilter);
    // Show details for one Windows service.
    void ShowServiceDetail(WindowsServiceInfo service);
}
