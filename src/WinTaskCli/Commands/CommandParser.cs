namespace WinTaskCli.Commands;

// Names the commands understood by the CLI.
public enum CliCommandKind
{
    Help,
    Version,
    Processes,
    Process,
    Kill,
    Cpu,
    Memory,
    Dashboard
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
    DashboardSort Sort = DashboardSort.Ram,
    bool Reverse = false);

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
                return ParseOptionalCount(args, CliCommandKind.Processes, out command, out error);
            case "cpu":
                return ParseOptionalCount(args, CliCommandKind.Cpu, out command, out error);
            case "memory":
                return ParseOptionalCount(args, CliCommandKind.Memory, out command, out error);
            case "dashboard":
                return ParseDashboard(args, out command, out error);
            case "process":
            case "kill":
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

                error = name == "kill"
                    ? "Usage: wintask kill <pid> [--force]"
                    : "Usage: wintask process <pid>";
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
