using System.Text;

namespace WinTaskCli.Commands;

// Names the commands understood by the CLI.
public enum CliCommandKind
{
    Help,
    Version,
    Processes,
    Process,
    Start,
    Kill,
    Cpu,
    Memory,
    Dashboard,
    Services,
    Service,
    Watch
}

// Names the supported dashboard process orders.
public enum DashboardSort
{
    Ram,
    Cpu,
    Threads,
    Name,
    Pid
}

// Carries validated command arguments to the application.
public sealed record ParsedCommand(
    CliCommandKind Kind,
    int? ProcessId = null,
    bool Force = false,
    int? Count = null,
    string? NameFilter = null,
    string? Executable = null,
    DashboardSort Sort = DashboardSort.Ram,
    bool Reverse = false,
    int? SampleMilliseconds = null,
    string? ServiceName = null);

// Keeps argument syntax and validation separate from command execution.
public static class CommandParser
{
    // Turn raw arguments into a command or a short input error.
    public static bool TryParse(string[] args, out ParsedCommand? command, out string? error)
    {
        command = null;
        error = null;

        if (args.Length == 0)
        {
            command = new ParsedCommand(CliCommandKind.Help);
            return true;
        }

        var name = args[0].ToLowerInvariant();
        switch (name)
        {
            case "help":
            case "--help":
            case "-h":
                return ParseWithoutArguments(args, CliCommandKind.Help, out command, out error);
            case "version":
            case "--version":
                return ParseWithoutArguments(args, CliCommandKind.Version, out command, out error);
            case "processes":
                return ParseProcesses(args, out command, out error);
            case "start":
                return ParseStart(args, out command, out error);
            case "cpu":
                return ParseCpu(args, out command, out error);
            case "memory":
                return ParseOptionalCount(args, CliCommandKind.Memory, out command, out error);
            case "dashboard":
                return ParseDashboard(args, out command, out error);
            case "services":
                return ParseServices(args, out command, out error);
            case "service":
                return ParseService(args, out command, out error);
            case "process":
            case "kill":
            case "watch":
                if (args.Length < 2 || !int.TryParse(args[1], out var pid) || pid <= 0)
                {
                    error = $"Enter a positive numeric PID for '{name}'.";
                    return false;
                }

                if (name == "process" && args.Length == 2)
                {
                    command = new ParsedCommand(CliCommandKind.Process, pid);
                    return true;
                }

                if (name == "watch" && args.Length == 2)
                {
                    command = new ParsedCommand(CliCommandKind.Watch, pid);
                    return true;
                }

                if (name == "kill" && args.Length == 2)
                {
                    command = new ParsedCommand(CliCommandKind.Kill, pid);
                    return true;
                }

                if (name == "kill" && args.Length == 3 && args[2] == "--force")
                {
                    command = new ParsedCommand(CliCommandKind.Kill, pid, Force: true);
                    return true;
                }

                error = name switch
                {
                    "kill" => "Usage: wintask kill <pid> [--force]",
                    "watch" => "Usage: wintask watch <pid>",
                    _ => "Usage: wintask process <pid>"
                };
                return false;
            default:
                error = $"Unknown command: {args[0]}";
                return false;
        }
    }

    // Reject extra arguments for commands that accept none.
    private static bool ParseWithoutArguments(
        string[] args,
        CliCommandKind kind,
        out ParsedCommand? command,
        out string? error)
    {
        command = null;
        error = null;

        if (args.Length != 1)
        {
            error = $"'{args[0]}' does not take arguments.";
            return false;
        }

        command = new ParsedCommand(kind);
        return true;
    }

    // Accept a count and an optional process-name filter for the process list.
    private static bool ParseProcesses(
        string[] args,
        out ParsedCommand? command,
        out string? error)
    {
        command = null;
        error = null;

        if (args.Length == 1)
        {
            command = new ParsedCommand(CliCommandKind.Processes);
            return true;
        }

        if (args.Length >= 2 && int.TryParse(args[1], out var count) && count > 0)
        {
            if (args.Length == 2)
            {
                command = new ParsedCommand(CliCommandKind.Processes, Count: count);
                return true;
            }

            if (IsNameFlag(args[2]))
            {
                var nameFilter = string.Join(" ", args.Skip(3)).Trim();
                if (nameFilter.Length == 0)
                {
                    error = "Usage: wintask processes [count] --name <text>";
                    return false;
                }

                command = new ParsedCommand(CliCommandKind.Processes, Count: count, NameFilter: nameFilter);
                return true;
            }

            error = "Usage: wintask processes [count] --name <text>";
            return false;
        }

        if (IsNameFlag(args[1]))
        {
            var nameFilter = string.Join(" ", args.Skip(2)).Trim();
            if (nameFilter.Length == 0)
            {
                error = "Usage: wintask processes [count] --name <text>";
                return false;
            }

            command = new ParsedCommand(CliCommandKind.Processes, NameFilter: nameFilter);
            return true;
        }

        error = "Usage: wintask processes [count] --name <text>";
        return false;
    }

    // Parse a single executable name or path without adding argument support.
    private static bool ParseStart(string[] args, out ParsedCommand? command, out string? error)
    {
        command = null;
        error = null;

        if (args.Length != 2 || string.IsNullOrWhiteSpace(args[1]))
        {
            error = "Usage: wintask start <executable>";
            return false;
        }

        command = new ParsedCommand(CliCommandKind.Start, Executable: args[1]);
        return true;
    }

    // Accept an optional name filter for the live services panel.
    private static bool ParseServices(string[] args, out ParsedCommand? command, out string? error)
    {
        command = null;
        error = null;
        if (args.Length == 1)
        {
            command = new ParsedCommand(CliCommandKind.Services);
            return true;
        }

        if (args.Length >= 3 && args[1].Equals("--name", StringComparison.OrdinalIgnoreCase))
        {
            var filter = string.Join(" ", args.Skip(2)).Trim();
            if (filter.Length > 0)
            {
                command = new ParsedCommand(CliCommandKind.Services, NameFilter: filter);
                return true;
            }
        }

        error = "Usage: wintask services [--name <text>]";
        return false;
    }

    // Accept a service name or display name for a detail lookup.
    private static bool ParseService(string[] args, out ParsedCommand? command, out string? error)
    {
        command = null;
        error = null;
        var name = string.Join(" ", args.Skip(1)).Trim();
        if (name.Length == 0)
        {
            error = "Usage: wintask service <name>";
            return false;
        }

        command = new ParsedCommand(CliCommandKind.Service, ServiceName: name);
        return true;
    }

    // Split interactive input while keeping whitespace inside double quotes together.
    public static bool TryTokenize(string input, out string[] args, out string? error)
    {
        var parsed = new List<string>();
        var current = new StringBuilder();
        var insideQuotes = false;
        var tokenStarted = false;
        error = null;

        foreach (var character in input)
        {
            if (character == '"')
            {
                insideQuotes = !insideQuotes;
                tokenStarted = true;
            }
            else if (char.IsWhiteSpace(character) && !insideQuotes)
            {
                if (tokenStarted)
                {
                    parsed.Add(current.ToString());
                    current.Clear();
                    tokenStarted = false;
                }
            }
            else
            {
                current.Append(character);
                tokenStarted = true;
            }
        }

        if (insideQuotes)
        {
            args = Array.Empty<string>();
            error = "Unclosed quote in command.";
            return false;
        }

        if (tokenStarted)
            parsed.Add(current.ToString());

        args = parsed.ToArray();
        return true;
    }

    // Accept one positive row count while keeping the command's default when omitted.
    private static bool ParseOptionalCount(
        string[] args,
        CliCommandKind kind,
        out ParsedCommand? command,
        out string? error)
    {
        command = null;
        error = null;

        if (args.Length == 1)
        {
            command = new ParsedCommand(kind);
            return true;
        }

        if (args.Length == 2 && int.TryParse(args[1], out var count) && count > 0)
        {
            command = new ParsedCommand(kind, Count: count);
            return true;
        }

        error = $"Usage: wintask {args[0]} [count] (count must be a positive integer).";
        return false;
    }

    // Accept a CPU row count and an optional bounded sample time in milliseconds.
    private static bool ParseCpu(string[] args, out ParsedCommand? command, out string? error)
    {
        command = null;
        error = null;
        const string usage = "Usage: wintask cpu [count] [--interval-ms 100..5000].";
        var index = 1;
        int? count = null;
        int? milliseconds = null;

        if (index < args.Length && int.TryParse(args[index], out var requestedCount))
        {
            if (requestedCount <= 0)
            {
                error = usage;
                return false;
            }
            count = requestedCount;
            index++;
        }

        if (index < args.Length && args[index].Equals("--interval-ms", StringComparison.OrdinalIgnoreCase))
        {
            if (index + 1 >= args.Length || !int.TryParse(args[index + 1], out var requestedMilliseconds)
                || requestedMilliseconds < 100 || requestedMilliseconds > 5000)
            {
                error = usage;
                return false;
            }
            milliseconds = requestedMilliseconds;
            index += 2;
        }

        if (index != args.Length)
        {
            error = usage;
            return false;
        }

        command = new ParsedCommand(CliCommandKind.Cpu, Count: count, SampleMilliseconds: milliseconds);
        return true;
    }

    // Support the process-name flag used by the process list command.
    private static bool IsNameFlag(string value) =>
        value.Equals("--name", StringComparison.OrdinalIgnoreCase)
        || value.Equals("-n", StringComparison.OrdinalIgnoreCase);

    // Accept a sort name and an optional reverse flag, using RAM by default.
    private static bool ParseDashboard(string[] args, out ParsedCommand? command, out string? error)
    {
        command = null;
        error = null;

        if (args.Length == 1)
        {
            command = new ParsedCommand(CliCommandKind.Dashboard);
            return true;
        }

        var reverse = args.Length > 1 && IsReverseFlag(args[^1]);
        if (args.Length == 2 && reverse)
        {
            command = new ParsedCommand(CliCommandKind.Dashboard, Reverse: true);
            return true;
        }

        DashboardSort? sort = (args.Length == 2 || args.Length == 3 && reverse)
            ? args[1].ToLowerInvariant() switch
            {
                "cpu" => DashboardSort.Cpu,
                "ram" => DashboardSort.Ram,
                "threads" => DashboardSort.Threads,
                "name" => DashboardSort.Name,
                "pid" => DashboardSort.Pid,
                _ => null
            } : null;

        if (sort.HasValue)
        {
            command = new ParsedCommand(CliCommandKind.Dashboard, Sort: sort.Value, Reverse: reverse);
            return true;
        }

        error = "Usage: wintask dashboard [cpu|ram|threads|name|pid] [r].";
        return false;
    }

    // Let users write either the short or full reverse flag.
    private static bool IsReverseFlag(string value) =>
        value.Equals("r", StringComparison.OrdinalIgnoreCase)
        || value.Equals("reverse", StringComparison.OrdinalIgnoreCase);
}
