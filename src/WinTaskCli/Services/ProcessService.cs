using System.ComponentModel;
using System.Diagnostics;
using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Read process details and safely stop allowed processes.
public sealed class ProcessService : IProcessService
{
    // Return readable process rows and skip processes that exit or deny access.
    public IReadOnlyList<ProcessInfo> GetProcesses() => GetProcessesInternal();

    // Return readable process rows whose names contain the chosen text, ignoring case.
    public IReadOnlyList<ProcessInfo> GetProcesses(string? nameFilter)
    {
        var processes = GetProcessesInternal();
        if (string.IsNullOrWhiteSpace(nameFilter))
            return processes;

        var trimmedFilter = nameFilter.Trim();
        return processes
            .Where(process => process.Name.Contains(trimmedFilter, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    // Return one readable process, or null when its PID is invalid or unavailable.
    public ProcessInfo? GetProcess(int processId)
    {
        if (processId <= 0)
            return null;

        try
        {
            using var process = Process.GetProcessById(processId);
            return TryGetProcessInfo(process);
        }
        catch (Exception exception) when (IsExpectedProcessException(exception))
        {
            return null;
        }
    }

    // Return readable thread details while skipping threads that exit or deny access.
    public IReadOnlyList<ThreadInfo> GetThreads(int processId)
    {
        if (processId <= 0)
            return Array.Empty<ThreadInfo>();

        try
        {
            using var process = Process.GetProcessById(processId);
            var result = new List<ThreadInfo>();

            foreach (ProcessThread thread in process.Threads)
            {
                try
                {
                    DateTimeOffset? startTime = null;
                    if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
                    {
                        try
                        {
                            startTime = new DateTimeOffset(thread.StartTime);
                        }
                        catch (Exception exception) when (IsExpectedProcessException(exception))
                        {
                            // Keep the thread when its start time is unavailable.
                        }
                    }

                    result.Add(new ThreadInfo(
                        thread.Id,
                        thread.ThreadState.ToString(),
                        startTime,
                        thread.TotalProcessorTime));
                }
                catch (Exception exception) when (IsExpectedProcessException(exception))
                {
                    // A thread can exit or become inaccessible during enumeration.
                }
            }

            return result;
        }
        catch (Exception exception) when (IsExpectedProcessException(exception))
        {
            return Array.Empty<ThreadInfo>();
        }
    }

    // Refuse protected PIDs and report whether an allowed process could be stopped.
    public bool TryKill(int processId, out string message)
    {
        if (processId == 0 || processId == 4 || processId == Environment.ProcessId)
        {
            message = $"Process {processId} is protected and cannot be stopped.";
            return false;
        }

        if (processId < 0)
        {
            message = "PID must be greater than zero.";
            return false;
        }

        try
        {
            using var process = Process.GetProcessById(processId);
            process.Kill();
            message = $"Termination requested for process {processId}.";
            return true;
        }
        catch (ArgumentException)
        {
            message = $"Process {processId} was not found.";
            return false;
        }
        catch (InvalidOperationException)
        {
            message = $"Process {processId} is no longer running.";
            return false;
        }
        catch (Win32Exception exception)
        {
            message = $"Could not stop process {processId}: {exception.Message}";
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            message = $"Access denied while stopping process {processId}: {exception.Message}";
            return false;
        }
        catch (NotSupportedException exception)
        {
            message = $"Could not stop process {processId}: {exception.Message}";
            return false;
        }
    }

    // Start only the supplied executable without passing it through a shell.
    public bool TryStart(string executable, out int processId, out string message)
    {
        processId = 0;
        if (string.IsNullOrWhiteSpace(executable))
        {
            message = "Enter an executable name or path.";
            return false;
        }

        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                UseShellExecute = false
            });

            if (process is null)
            {
                message = $"Could not start '{executable}'.";
                return false;
            }

            processId = process.Id;
            if (process.WaitForExit(500))
            {
                message = $"Started '{executable}' with PID {processId}, but it exited immediately with code {process.ExitCode}.";
                return true;
            }

            message = $"Started '{executable}' with PID {processId}.";
            return true;
        }
        catch (Win32Exception exception)
        {
            message = $"Could not start '{executable}': {exception.Message}";
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            message = $"Access denied while starting '{executable}': {exception.Message}";
            return false;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            message = $"Could not start '{executable}': {exception.Message}";
            return false;
        }
    }

    // Read the shared process fields or skip a process that cannot be inspected.
    private static ProcessInfo? TryGetProcessInfo(Process process)
    {
        try
        {
            int pid = process.Id;
            string name = process.ProcessName;
            // Read current working set before peak memory so an exit during the peak call won't drop it.
            long workingSet = Math.Max(0L, process.WorkingSet64);
            int threadCount = process.Threads.Count;

            DateTimeOffset? startedAt = null;
            try
            {
                startedAt = new DateTimeOffset(process.StartTime);
            }
            catch (Exception exception) when (IsExpectedProcessException(exception))
            {
                // Windows may refuse a start time for a process that exits during inspection.
            }

            // Ask Person 3's memory helper for the past peak working set.
            long? peakMemoryBytes = MemoryMonitor.TryGetPeakWorkingSetBytes(process);

            return new ProcessInfo(
                pid,
                name,
                0,
                workingSet,
                threadCount,
                startedAt,
                peakMemoryBytes);
        }
        catch (Exception exception) when (IsExpectedProcessException(exception))
        {
            return null;
        }
    }

    // Reuse the base process list so the filtered overload extends the original behavior.
    private static IReadOnlyList<ProcessInfo> GetProcessesInternal()
    {
        Process[] processes;
        try
        {
            processes = Process.GetProcesses();
        }
        catch (Exception exception) when (IsExpectedProcessException(exception))
        {
            return Array.Empty<ProcessInfo>();
        }

        var result = new List<ProcessInfo>();
        foreach (var process in processes)
        {
            using (process)
            {
                var processInfo = TryGetProcessInfo(process);
                if (processInfo is not null)
                    result.Add(processInfo);
            }
        }

        return result;
    }

    // Identify expected process races and permission or platform failures.
    private static bool IsExpectedProcessException(Exception exception) =>
        exception is ArgumentException
            or InvalidOperationException
            or NotSupportedException
            or UnauthorizedAccessException
            or Win32Exception;
}