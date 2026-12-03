using System.ComponentModel;
using System.Diagnostics;
using WinTaskCli.Models;
using WinTaskCli.Services;
using WinTaskCli.UI;

namespace WinTaskCli.Commands;

// Coordinates parsed commands, services, and console output.
public sealed class CliApplication
{
    private const int DefaultTopProcessCount = 5;
    private readonly IConsoleRenderer _renderer;
    private readonly IProcessService _processService;
    private readonly ICpuMonitor _cpuMonitor;
    private readonly IMemoryMonitor _memoryMonitor;
    private readonly IWindowsService _windowsServiceMonitor;

    // Receive the output and service dependencies from Program.cs.
    public CliApplication(
        IConsoleRenderer renderer,
        IProcessService processService,
        ICpuMonitor cpuMonitor,
        IMemoryMonitor memoryMonitor,
        IWindowsService windowsServiceMonitor)
    {
        _renderer = renderer;
        _processService = processService;
        _cpuMonitor = cpuMonitor;
        _memoryMonitor = memoryMonitor;
        _windowsServiceMonitor = windowsServiceMonitor;
    }

    // Keep one CLI session open until the user types exit or closes input.
    public int RunInteractive()
    {
        ShowDashboardSnapshot(refreshing: false, DashboardSort.Ram);
        while (true)
        {
            var line = _renderer.ReadCommand();
            if (line is null)
                return 0;

            var input = line.Trim();
            if (input.Length == 0)
                continue;
            if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                return 0;

            if (!CommandParser.TryTokenize(input, out var commandArgs, out var error))
            {
                _renderer.ShowError(error!);
                continue;
            }

            Run(commandArgs);
        }
    }

    // Parse one CLI request and return an exit code for its result.
    public int Run(string[] args)
    {
        if (!CommandParser.TryParse(args, out var command, out var error))
        {
            _renderer.ShowError(error!);
            _renderer.WriteLine("Run 'wintask help' to see available commands.");
            return 1;
        }

        switch (command!.Kind)
        {
            case CliCommandKind.Help:
                _renderer.ShowHelp();
                return 0;
            case CliCommandKind.Version:
                _renderer.WriteLine("WinTask CLI 0.1.0");
                return 0;
            case CliCommandKind.Processes:
                return ShowProcesses(command.Count, command.NameFilter);
            case CliCommandKind.Process:
                return ShowProcess(command.ProcessId!.Value);
            case CliCommandKind.Start:
                return StartProcess(command.Executable!);
            case CliCommandKind.Kill:
                return Kill(command.ProcessId!.Value, command.Force);
            case CliCommandKind.Cpu:
                return ShowCpu(command.Count, command.SampleMilliseconds);
            case CliCommandKind.Memory:
                return ShowMemory(command.Count);
            case CliCommandKind.Dashboard:
                return RunDashboard(command.Sort, command.Reverse);
            case CliCommandKind.Services:
                return RunServicesPanel(command.NameFilter);
            case CliCommandKind.Service:
                return ShowServiceDetails(command.ServiceName!);
            case CliCommandKind.Watch:
                return RunWatchPanel(command.ProcessId!.Value);
        }

        return 2;
    }

    // Keep showing one process until the user leaves or that process exits.
    private int RunWatchPanel(int pid)
    {
        Process tracked;
        try
        {
            tracked = Process.GetProcessById(pid);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
            or UnauthorizedAccessException or Win32Exception)
        {
            _renderer.ShowError($"Process {pid} was not found or could not be read.");
            return 1;
        }

        using (tracked)
        {
            if (Console.IsInputRedirected || Console.IsOutputRedirected)
                return ShowWatchSnapshot(pid, tracked, refreshing: false);

            using var stop = new ManualResetEventSlim(false);
            var previousControlCMode = Console.TreatControlCAsInput;
            Console.TreatControlCAsInput = true;
            ConsoleCancelEventHandler onCancel = (_, eventArgs) =>
            {
                eventArgs.Cancel = true;
                stop.Set();
            };
            Console.CancelKeyPress += onCancel;
            try
            {
                do
                {
                    var elapsed = Stopwatch.StartNew();
                    var result = ShowWatchSnapshot(pid, tracked, refreshing: true);
                    if (result != 0)
                        return result;

                    while (!stop.IsSet && elapsed.Elapsed < TimeSpan.FromSeconds(2))
                    {
                        if (Console.KeyAvailable)
                        {
                            var key = Console.ReadKey(intercept: true);
                            if (key.Key is ConsoleKey.Q or ConsoleKey.Escape || key.KeyChar == '\u0003')
                                stop.Set();
                        }
                        stop.Wait(TimeSpan.FromMilliseconds(100));
                    }
                }
                while (!stop.IsSet);
            }
            finally
            {
                Console.CancelKeyPress -= onCancel;
                Console.TreatControlCAsInput = previousControlCMode;
            }
        }

        _renderer.WriteLine("Watch panel closed.");
        return 0;
    }

    // Read the original process handle so a reused PID cannot switch the panel.
    private int ShowWatchSnapshot(int pid, Process tracked, bool refreshing)
    {
        try
        {
            if (tracked.HasExited)
            {
                _renderer.ShowError($"Process {pid} has exited.");
                return 1;
            }

            var process = _cpuMonitor.CaptureSingleProcess(pid, TimeSpan.FromSeconds(1), _processService);
            if (tracked.HasExited || process is null)
            {
                _renderer.ShowError($"Process {pid} exited or could not be read.");
                return 1;
            }

            // The CPU monitor preserves live readings; the process service supplies past peak memory.
            var details = _processService.GetProcess(pid);
            if (tracked.HasExited || details is null)
            {
                _renderer.ShowError($"Process {pid} exited or could not be read.");
                return 1;
            }
            process = process with { PeakMemoryBytes = details.PeakMemoryBytes };
            _renderer.ShowWatch(process, refreshing);
            return 0;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
            or UnauthorizedAccessException or Win32Exception or NotSupportedException)
        {
            _renderer.ShowError(exception.Message);
            return 2;
        }
    }

    // Refresh the services panel every two seconds until Ctrl+C returns to the prompt.
    private int RunServicesPanel(string? nameFilter)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            return ShowServicesSnapshot(refreshing: false, nameFilter);

        using var stop = new ManualResetEventSlim(false);
        var previousControlCMode = Console.TreatControlCAsInput;
        Console.TreatControlCAsInput = true;
        ConsoleCancelEventHandler onCancel = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            stop.Set();
        };
        Console.CancelKeyPress += onCancel;
        try
        {
            do
            {
                var elapsed = Stopwatch.StartNew();
                var result = ShowServicesSnapshot(refreshing: true, nameFilter);
                if (result != 0)
                    return result;

                while (!stop.IsSet && elapsed.Elapsed < TimeSpan.FromSeconds(2))
                {
                    if (Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(intercept: true);
                        if (key.Key is ConsoleKey.Q or ConsoleKey.Escape || key.KeyChar == '\u0003')
                            stop.Set();
                    }
                    stop.Wait(TimeSpan.FromMilliseconds(100));
                }
            }
            while (!stop.IsSet);
        }
        finally
        {
            Console.CancelKeyPress -= onCancel;
            Console.TreatControlCAsInput = previousControlCMode;
        }

        _renderer.WriteLine("Services panel closed.");
        return 0;
    }

    // Fetch live services and send them to the renderer.
    private int ShowServicesSnapshot(bool refreshing, string? nameFilter)
    {
        try
        {
            var services = _windowsServiceMonitor.GetServices(nameFilter);
            _renderer.ShowServices(services, DateTimeOffset.UtcNow, refreshing, nameFilter);
            return 0;
        }
        catch (Exception exception) when (exception is NotSupportedException or Win32Exception)
        {
            _renderer.ShowError(exception.Message);
            return 2;
        }
    }

    // Show one Windows service with any details the system allows us to read.
    private int ShowServiceDetails(string name)
    {
        try
        {
            var service = _windowsServiceMonitor.GetServiceDetails(name);
            if (service is null)
            {
                _renderer.ShowError($"Service '{name}' was not found or could not be read.");
                return 1;
            }

            _renderer.ShowServiceDetail(service);
            return 0;
        }
        catch (Exception exception) when (exception is NotSupportedException or Win32Exception)
        {
            _renderer.ShowError(exception.Message);
            return 2;
        }
    }

    // Start the requested executable and display its PID or a useful error.
    private int StartProcess(string executable)
    {
        if (_processService.TryStart(executable, out _, out var message))
        {
            _renderer.WriteLine(message);
            return 0;
        }

        _renderer.ShowError(message);
        return 1;
    }

    // Refresh the dashboard every two seconds until Ctrl+C returns to the prompt.
    private int RunDashboard(DashboardSort sort, bool reverse)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            return ShowDashboardSnapshot(refreshing: false, sort, reverse);

        using var stop = new ManualResetEventSlim(false);
        var previousControlCMode = Console.TreatControlCAsInput;
        Console.TreatControlCAsInput = true;
        ConsoleCancelEventHandler onCancel = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            stop.Set();
        };
        Console.CancelKeyPress += onCancel;
        try
        {
            do
            {
                var elapsed = Stopwatch.StartNew();
                var result = ShowDashboardSnapshot(refreshing: true, sort, reverse);
                if (result != 0)
                    return result;

                while (!stop.IsSet && elapsed.Elapsed < TimeSpan.FromSeconds(2))
                {
                    if (Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(intercept: true);
                        if (key.Key is ConsoleKey.Q or ConsoleKey.Escape || key.KeyChar == '\u0003')
                            stop.Set();
                    }
                    stop.Wait(TimeSpan.FromMilliseconds(100));
                }
            }
            while (!stop.IsSet);
        }
        finally
        {
            Console.CancelKeyPress -= onCancel;
            Console.TreatControlCAsInput = previousControlCMode;
        }

        _renderer.WriteLine("Dashboard closed.");
        return 0;
    }

    // Draw system totals alongside processes in the requested order.
    private int ShowDashboardSnapshot(bool refreshing, DashboardSort sort, bool reverse = false)
    {
        try
        {
            var cpu = _cpuMonitor.Capture(TimeSpan.FromSeconds(1));
            var memory = _memoryMonitor.Capture();
            var processes = SortDashboardProcesses(_processService.GetProcesses(), cpu.ProcessCpuPercent, sort, reverse)
                .Take(10)
                .ToList();
            var sortLabel = sort.ToString().ToUpperInvariant() + (reverse ? " (REVERSED)" : "");
            _renderer.ShowDashboard(cpu, memory, processes, sortLabel, refreshing);
            return 0;
        }
        catch (Exception exception) when (exception is NotSupportedException or Win32Exception)
        {
            _renderer.ShowError(exception.Message);
            return 2;
        }
    }

    // Sort by the chosen column, leaving missing CPU readings last in either direction.
    private static IOrderedEnumerable<ProcessInfo> SortDashboardProcesses(
        IReadOnlyList<ProcessInfo> processes,
        IReadOnlyDictionary<int, double> processCpuPercent,
        DashboardSort sort,
        bool reverse) => sort switch
        {
            DashboardSort.Cpu => processes
                .OrderBy(process => !processCpuPercent.ContainsKey(process.ProcessId))
                .ThenBy(process => (reverse ? 1d : -1d) *
                    (processCpuPercent.TryGetValue(process.ProcessId, out var value) ? value : 0d))
                .ThenBy(process => process.ProcessId),
            DashboardSort.Threads => reverse
                ? processes.OrderBy(process => process.ThreadCount).ThenBy(process => process.ProcessId)
                : processes.OrderByDescending(process => process.ThreadCount).ThenBy(process => process.ProcessId),
            DashboardSort.Name => reverse
                ? processes.OrderByDescending(process => process.Name, StringComparer.OrdinalIgnoreCase).ThenBy(process => process.ProcessId)
                : processes.OrderBy(process => process.Name, StringComparer.OrdinalIgnoreCase).ThenBy(process => process.ProcessId),
            DashboardSort.Pid => reverse
                ? processes.OrderByDescending(process => process.ProcessId)
                : processes.OrderBy(process => process.ProcessId),
            _ => reverse
                ? processes.OrderBy(process => process.MemoryBytes).ThenBy(process => process.ProcessId)
                : processes.OrderByDescending(process => process.MemoryBytes).ThenBy(process => process.ProcessId)
        };

    // Capture CPU and expand the ranked list when more than five rows are requested.
    private int ShowCpu(int? count, int? sampleMilliseconds)
    {
        try
        {
            var snapshot = _cpuMonitor.Capture(TimeSpan.FromMilliseconds(sampleMilliseconds ?? 1000));
            if (count > DefaultTopProcessCount)
            {
                var additional = _processService.GetProcesses()
                    .Where(process => snapshot.ProcessCpuPercent.ContainsKey(process.ProcessId))
                    .Select(process => process with
                    {
                        CpuPercent = snapshot.ProcessCpuPercent[process.ProcessId]
                    });
                var ranked = snapshot.TopProcesses.Concat(additional)
                    .DistinctBy(process => process.ProcessId)
                    .OrderByDescending(process => process.CpuPercent)
                    .ThenBy(process => process.ProcessId)
                    .Take(count.Value)
                    .ToList();
                snapshot = snapshot with { TopProcesses = ranked };
            }
            else if (count.HasValue)
                snapshot = snapshot with { TopProcesses = snapshot.TopProcesses.Take(count.Value).ToList() };
            _renderer.ShowCpu(snapshot);
            return 0;
        }
        catch (Exception exception) when (exception is NotSupportedException or Win32Exception)
        {
            _renderer.ShowError(exception.Message);
            return 2;
        }
    }

    // Capture memory and expand the ranked list when more than five rows are requested.
    private int ShowMemory(int? count)
    {
        try
        {
            var snapshot = _memoryMonitor.Capture();
            if (count > DefaultTopProcessCount)
            {
                var ranked = snapshot.TopProcesses.Concat(_processService.GetProcesses())
                    .DistinctBy(process => process.ProcessId)
                    .OrderByDescending(process => process.MemoryBytes)
                    .ThenBy(process => process.ProcessId)
                    .Take(count.Value)
                    .ToList();
                snapshot = snapshot with { TopProcesses = ranked };
            }
            else if (count.HasValue)
                snapshot = snapshot with { TopProcesses = snapshot.TopProcesses.Take(count.Value).ToList() };
            _renderer.ShowMemory(snapshot);
            return 0;
        }
        catch (Exception exception) when (exception is NotSupportedException or Win32Exception)
        {
            _renderer.ShowError(exception.Message);
            return 2;
        }
    }

    // Sample CPU, then fetch and sort the requested number of process rows.
    private int ShowProcesses(int? count, string? nameFilter)
    {
        try
        {
            var cpu = _cpuMonitor.Capture(TimeSpan.FromSeconds(1));
            var processes = _processService.GetProcesses(nameFilter)
                .OrderBy(process => process.ProcessId)
                .Take(count ?? int.MaxValue)
                .ToList();
            _renderer.ShowProcesses(processes, cpu.ProcessCpuPercent);
            return 0;
        }
        catch (Exception exception) when (exception is NotSupportedException or Win32Exception)
        {
            _renderer.ShowError(exception.Message);
            return 2;
        }
    }

    // Show one process and its threads, or explain why it is unavailable.
    private int ShowProcess(int pid)
    {
        try
        {
            var process = _processService.GetProcess(pid);
            if (process is null)
            {
                _renderer.ShowError($"Process {pid} was not found or could not be read.");
                return 1;
            }

            var cpu = _cpuMonitor.Capture(TimeSpan.FromSeconds(1));
            _renderer.ShowProcess(process,
                cpu.ProcessCpuPercent.TryGetValue(pid, out var value) ? value : null);
            _renderer.ShowThreads(_processService.GetThreads(pid));
            return 0;
        }
        catch (Exception exception) when (exception is NotSupportedException or Win32Exception)
        {
            _renderer.ShowError(exception.Message);
            return 2;
        }
    }

    // Require confirmation before asking the service to stop a process.
    private int Kill(int pid, bool force)
    {
        if (pid == 4 || pid == Environment.ProcessId)
        {
            _renderer.ShowError("This process cannot be stopped.");
            return 1;
        }

        if (!force && !_renderer.ConfirmKill(pid))
        {
            _renderer.WriteLine("Canceled. No process was stopped.");
            return 0;
        }

        try
        {
            if (_processService.TryKill(pid, out var message))
            {
                _renderer.WriteLine(message);
                return 0;
            }

            _renderer.ShowError(message);
            return 1;
        }
        catch (NotSupportedException exception)
        {
            _renderer.ShowError(exception.Message);
            return 2;
        }
    }
}
