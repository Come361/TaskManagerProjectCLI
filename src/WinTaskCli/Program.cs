using WinTaskCli.Commands;
using WinTaskCli.Services;
using WinTaskCli.UI;

// This CLI reads Windows process and service information.
if (!OperatingSystem.IsWindows())
{
    Console.Error.WriteLine("WinTask CLI is supported only on Windows.");
    return 2;
}

// Connect the live process, CPU, memory, and Windows service monitors to the CLI.
var processService = new ProcessService();
var cpuMonitor = new CpuMonitor();
var memoryMonitor = new MemoryMonitor();
var windowsServiceMonitor = new WindowsServiceMonitor();

var app = new CliApplication(
    new ConsoleRenderer(),
    processService,
    cpuMonitor,
    memoryMonitor,
    windowsServiceMonitor);

return args.Length == 0 ? app.RunInteractive() : app.Run(args);
