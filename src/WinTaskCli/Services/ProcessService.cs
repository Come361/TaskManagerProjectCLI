using System.ComponentModel;
using System.Diagnostics;
using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Read process details and safely stop allowed processes.
public sealed class ProcessService : IProcessService
{
    // Return readable process rows and skip processes that exit or deny access.
    public IReadOnlyList<ProcessInfo> GetProcesses()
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

    // Read the shared process fields or skip a process that cannot be inspected.
    private static ProcessInfo? TryGetProcessInfo(Process process)
    {
        try
        {
            return new ProcessInfo(
                process.Id,
                process.ProcessName,
                0,
                process.WorkingSet64,
                process.Threads.Count);
        }
        catch (Exception exception) when (IsExpectedProcessException(exception))
        {
            return null;
        }
    }

    // Identify expected process races and permission or platform failures.
    private static bool IsExpectedProcessException(Exception exception) =>
        exception is ArgumentException
            or InvalidOperationException
            or NotSupportedException
            or UnauthorizedAccessException
            or Win32Exception;
}