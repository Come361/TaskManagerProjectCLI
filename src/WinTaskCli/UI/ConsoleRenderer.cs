using WinTaskCli.Models;

namespace WinTaskCli.UI;

// Owns all text shown to CLI users.
public sealed class ConsoleRenderer : IConsoleRenderer
{
    private const int DashboardWidth = 72;

    // Group commands so the help screen is easy to scan.
    public void ShowHelp()
    {
        WriteSection("WINTASK CLI", "Windows task manager");
        WriteLine("  A small command-line view of processes and system usage.");
        WriteLine("");
        WriteColoredLine("  PROCESS COMMANDS", ConsoleColor.Cyan);
        ShowCommand("processes [count]", "List processes (default: all)");
        ShowCommand("process <pid>", "Show a process and its threads");
        ShowCommand("kill <pid>", "Confirm before stopping a process");
        ShowCommand("kill <pid> --force", "Stop without confirmation");
        WriteLine("");
        WriteColoredLine("  SYSTEM COMMANDS", ConsoleColor.Cyan);
        ShowCommand("cpu [count]", "Show CPU usage (default: top 5)");
        ShowCommand("memory [count]", "Show memory usage (default: top 5)");
        ShowCommand("dashboard [sort] [r]", "Sort: cpu, ram, threads, name, pid; r reverses");
        WriteLine("");
        WriteColoredLine("  OTHER", ConsoleColor.Cyan);
        ShowCommand("help", "Show this help");
        ShowCommand("version", "Show the version");
        WriteLine("");
        WriteMuted("  In interactive mode, type commands without wintask.cmd; type exit to quit.");
        WriteMuted("  CPU and RAM are live; inaccessible process CPU is shown as --.");
    }

    // Send a readable error to stderr without coloring redirected output.
    public void ShowError(string message)
    {
        if (Console.IsErrorRedirected)
        {
            Console.Error.WriteLine($"Error: {message}");
            return;
        }

        var originalColor = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine($"Error: {message}");
        }
        finally
        {
            Console.ForegroundColor = originalColor;
        }
    }

    // Write a plain status line to stdout.
    public void WriteLine(string message) => Console.WriteLine(message);

    // Show a short colored prompt and read the next command.
    public string? ReadCommand()
    {
        WriteColored("wintask", ConsoleColor.Cyan);
        Console.Write("> ");
        var command = Console.ReadLine();
        if (Console.IsInputRedirected)
            Console.WriteLine();
        return command;
    }

    // Accept only an explicit y before a kill request can continue.
    public bool ConfirmKill(int processId)
    {
        WriteColored("! ", ConsoleColor.Yellow);
        Console.Write($"Stop process {processId}? [y/N] ");
        var answer = Console.ReadLine();
        if (Console.IsInputRedirected)
            Console.WriteLine();
        return string.Equals(answer?.Trim(), "y", StringComparison.OrdinalIgnoreCase);
    }

    // Choose table columns based on terminal width.
    public void ShowProcesses(IReadOnlyList<ProcessInfo> processes, IReadOnlyDictionary<int, double> processCpuPercent)
    {
        WriteSection("PROCESSES", $"{processes.Count} shown");
        if (processes.Count == 0)
        {
            WriteMuted("  No processes to show.");
            return;
        }

        var width = GetConsoleWidth();
        if (width < 48)
        {
            var nameWidth = Math.Max(8, Math.Min(24, width - 8));
            WriteTableHeader($"{"PID",6}  {"Name".PadRight(nameWidth)}");
            foreach (var process in processes)
                WriteLine($"{process.ProcessId,6}  {Shorten(process.Name, nameWidth).PadRight(nameWidth)}");
        }
        else if (width < 70)
        {
            var nameWidth = Math.Min(24, width - 28);
            WriteTableHeader($"{"PID",6}  {"Name".PadRight(nameWidth)}  {"CPU %",6}  {"Memory",10}");
            foreach (var process in processes)
                WriteLine($"{process.ProcessId,6}  {Shorten(process.Name, nameWidth).PadRight(nameWidth)}  {FormatProcessCpu(process.ProcessId, processCpuPercent),6}  {FormatBytes(process.MemoryBytes),10}");
        }
        else
        {
            WriteTableHeader($"{"PID",6}  {"Name",-24}  {"CPU %",6}  {"Memory",10}  {"Threads",7}");
            foreach (var process in processes)
                WriteLine($"{process.ProcessId,6}  {Shorten(process.Name, 24),-24}  {FormatProcessCpu(process.ProcessId, processCpuPercent),6}  {FormatBytes(process.MemoryBytes),10}  {process.ThreadCount,7}");
        }
    }

    // Show system totals and the largest live processes in one overview.
    public void ShowDashboard(CpuSnapshot cpu, MemorySnapshot memory, IReadOnlyList<ProcessInfo> processes,
        string sortLabel, bool refreshing)
    {
        ClearForDashboard();
        var memoryPercent = memory.TotalBytes == 0 ? 0 : memory.UsedBytes * 100d / memory.TotalBytes;

        if (GetConsoleWidth() < DashboardWidth)
        {
            WriteSection("WINTASK", "System overview");
            WriteLine($"  CPU  {FormatPercent(cpu.TotalUsagePercent)}%  {UsageBar(cpu.TotalUsagePercent)}");
            WriteLine($"  Memory  {FormatBytes(memory.UsedBytes)} / {FormatBytes(memory.TotalBytes)}  {UsageBar(memoryPercent)}");
            WriteLine("");
            WriteMuted($"  Processes sorted by {sortLabel} (live)");
            ShowProcesses(processes, cpu.ProcessCpuPercent);
            WriteLine("");
            WriteColoredLine("  COMMANDS", ConsoleColor.Cyan);
            WriteLine("  processes [count], process <pid>, kill <pid>");
            WriteLine("  cpu [count], memory [count], dashboard [sort] [r]");
            WriteLine("  help, exit");
            WriteMuted("  Add r to reverse; sort: cpu, ram, threads, name, pid");
            if (refreshing)
                WriteMuted("  Refreshing every 2 seconds. Press Q or Ctrl+C to return.");
            return;
        }

        WritePanelBorder('┌', '┐');
        WritePanelRow($"WINTASK  |  System overview  {DateTime.Now:HH:mm:ss}");
        WritePanelBorder('├', '┤');
        WritePanelRow($"{"CPU",-16} {FormatPercent(cpu.TotalUsagePercent),5}%  {UsageBar(cpu.TotalUsagePercent, 20)}");
        WritePanelRow($"{"Memory",-16} {FormatBytes(memory.UsedBytes)} / {FormatBytes(memory.TotalBytes)}  {UsageBar(memoryPercent, 20)}");
        WritePanelBorder('├', '┤');
        WritePanelRow($"PROCESSES SORTED BY {sortLabel}  |  LIVE");
        WritePanelRow($"{"PID",6}  {"NAME",-20}  {"CPU %",6}  {"MEMORY",10}  {"THREADS",7}");
        if (processes.Count == 0)
            WritePanelRow("No processes to show.");
        foreach (var process in processes)
            WritePanelRow($"{process.ProcessId,6}  {Shorten(process.Name, 20),-20}  {FormatProcessCpu(process.ProcessId, cpu.ProcessCpuPercent),6}  {FormatBytes(process.MemoryBytes),10}  {process.ThreadCount,7}");
        WritePanelBorder('├', '┤');
        WritePanelRow("COMMANDS");
        WritePanelRow("processes [count], process <pid>, kill <pid>, help");
        WritePanelRow("cpu [count], memory [count], dashboard [sort] [r]");
        WritePanelRow("version, exit  |  sort: cpu, ram, threads, name, pid; r reverses");
        if (refreshing)
            WritePanelRow("Refreshing every 2 seconds. Press Q or Ctrl+C to return.");
        WritePanelBorder('└', '┘');
    }

    // Show one CPU snapshot and its busiest processes.
    public void ShowCpu(CpuSnapshot snapshot)
    {
        WriteSection("CPU USAGE", snapshot.CapturedAt.ToLocalTime().ToString("T"));
        WriteLine($"  Total  {FormatPercent(snapshot.TotalUsagePercent)}%  {UsageBar(snapshot.TotalUsagePercent, 20)}");
        WriteLine("");
        WriteTableHeader($"{"PID",6}  {"Name",-24}  {"CPU %",6}");
        foreach (var process in snapshot.TopProcesses)
            WriteLine($"{process.ProcessId,6}  {Shorten(process.Name, 24),-24}  {FormatPercent(process.CpuPercent),6}");
    }

    // Show one memory snapshot and its largest processes.
    public void ShowMemory(MemorySnapshot snapshot)
    {
        WriteSection("MEMORY USAGE", snapshot.CapturedAt.ToLocalTime().ToString("T"));
        var percent = snapshot.TotalBytes == 0 ? 0 : snapshot.UsedBytes * 100d / snapshot.TotalBytes;
        WriteLine($"  Used       {FormatBytes(snapshot.UsedBytes)} / {FormatBytes(snapshot.TotalBytes)}  {UsageBar(percent, 20)}");
        WriteLine($"  Available  {FormatBytes(snapshot.AvailableBytes)}");
        WriteLine("");
        WriteTableHeader($"{"PID",6}  {"Name",-24}  {"Memory",10}");
        foreach (var process in snapshot.TopProcesses)
            WriteLine($"{process.ProcessId,6}  {Shorten(process.Name, 24),-24}  {FormatBytes(process.MemoryBytes),10}");
    }

    // Show a short summary for one process.
    public void ShowProcess(ProcessInfo process, double? cpuPercent)
    {
        WriteSection($"PROCESS {process.ProcessId}", process.Name);
        WriteLine(cpuPercent.HasValue
            ? $"  CPU      {FormatPercent(cpuPercent.Value),5}%  {UsageBar(cpuPercent.Value)}"
            : "  CPU      --  process CPU unavailable during sampling");
        WriteLine($"  Memory   {FormatBytes(process.MemoryBytes)}");
        WriteLine($"  Threads  {process.ThreadCount}");
    }

    // Show thread details, dropping columns in narrow terminals.
    public void ShowThreads(IReadOnlyList<ThreadInfo> threads)
    {
        WriteLine("");
        WriteSection("THREADS", $"{threads.Count} shown");
        if (threads.Count == 0)
        {
            WriteMuted("  No thread details available.");
            return;
        }

        if (GetConsoleWidth() < 70)
        {
            WriteTableHeader($"{"TID",6}  {"State",-16}");
            foreach (var thread in threads)
                WriteLine($"{thread.ThreadId,6}  {Shorten(thread.State, 16),-16}");
        }
        else
        {
            WriteTableHeader($"{"TID",6}  {"State",-16}  {"CPU time",12}  {"Started",18}");
            foreach (var thread in threads)
            {
                var started = thread.StartTime?.ToLocalTime().ToString("g") ?? "-";
                WriteLine($"{thread.ThreadId,6}  {Shorten(thread.State, 16),-16}  {thread.TotalProcessorTime.ToString("c"),12}  {started,18}");
            }
        }
    }

    // Clear only a real console so dashboard redraws do not pile up.
    private static void ClearForDashboard()
    {
        if (Console.IsOutputRedirected)
            return;

        try
        {
            Console.Clear();
        }
        catch (IOException)
        {
            // Some terminals cannot clear their screen; printing still works.
        }
    }

    // Draw one side-to-side line of the dashboard panel.
    private static void WritePanelBorder(char left, char right) =>
        WriteColoredLine(left + new string('─', DashboardWidth - 2) + right, ConsoleColor.Cyan);

    // Pad panel text so the right border lines up with the left border.
    private static void WritePanelRow(string content)
    {
        var safe = Shorten(content, DashboardWidth - 4).PadRight(DashboardWidth - 4);
        Console.WriteLine($"│ {safe} │");
    }

    // Put a simple heading above each screen or section.
    private static void WriteSection(string title, string detail)
    {
        WriteColored($"  {title}", ConsoleColor.Cyan);
        Console.WriteLine($"  |  {detail}");
        Console.WriteLine();
    }

    // Align help descriptions while keeping long commands readable.
    private static void ShowCommand(string command, string description) =>
        Console.WriteLine($"    {command,-21} {description}");

    // Add a light divider under table headings.
    private static void WriteTableHeader(string heading)
    {
        WriteColoredLine(heading, ConsoleColor.Cyan);
        WriteMuted(new string('-', heading.Length));
    }

    // Use a quieter color for secondary text in a terminal.
    private static void WriteMuted(string message) => WriteColoredLine(message, ConsoleColor.DarkGray);

    // Write one colored line, leaving redirected output as plain text.
    private static void WriteColoredLine(string message, ConsoleColor color)
    {
        WriteColored(message, color);
        Console.WriteLine();
    }

    // Restore the original console color after writing a fragment.
    private static void WriteColored(string message, ConsoleColor color)
    {
        if (Console.IsOutputRedirected)
        {
            Console.Write(message);
            return;
        }

        var originalColor = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = color;
            Console.Write(message);
        }
        finally
        {
            Console.ForegroundColor = originalColor;
        }
    }

    // Keep displayed percentages in the expected zero-to-one-hundred range.
    private static string FormatPercent(double value) =>
        (double.IsFinite(value) ? Math.Clamp(value, 0, 100) : 0).ToString("0.0");

    // Match a sampled CPU value to a process row, or mark it unavailable.
    private static string FormatProcessCpu(int processId, IReadOnlyDictionary<int, double> processCpuPercent) =>
        processCpuPercent.TryGetValue(processId, out var value) ? FormatPercent(value) : "--";

    // Convert service byte values to readable units for the UI.
    private static string FormatBytes(long bytes) => FormatBytes((ulong)Math.Max(0, bytes));

    // Format the unsigned system totals without narrowing them to long.
    private static string FormatBytes(ulong bytes)
    {
        var value = bytes;
        if (value >= 1024L * 1024 * 1024)
            return $"{value / (1024d * 1024 * 1024):0.0} GB";
        if (value >= 1024L * 1024)
            return $"{value / (1024d * 1024):0.0} MB";
        if (value >= 1024)
            return $"{value / 1024d:0.0} KB";
        return $"{value} B";
    }

    // Build an ASCII bar from a percentage.
    private static string UsageBar(double percent, int length = 10)
    {
        var safe = double.IsFinite(percent) ? Math.Clamp(percent, 0, 100) : 0;
        var filled = (int)Math.Round(safe * length / 100);
        return "[" + new string('#', filled) + new string('.', length - filled) + "]";
    }

    // Fit long process or thread names into a table column.
    private static string Shorten(string text, int width) =>
        text.Length <= width ? text : text[..(width - 1)] + "~";

    // Use a safe width when output is redirected or the terminal size is unavailable.
    private static int GetConsoleWidth()
    {
        try
        {
            return Console.IsOutputRedirected ? 80 : Console.WindowWidth;
        }
        catch (IOException)
        {
            return 80;
        }
    }
}
