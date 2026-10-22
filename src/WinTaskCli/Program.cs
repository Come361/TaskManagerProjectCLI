using WinTaskCli.Commands;
using WinTaskCli.Services;
using WinTaskCli.UI;

// Connect the live process, CPU, and memory services to the CLI.
var processService = new ProcessService();
var cpuMonitor = new CpuMonitor();
var memoryMonitor = new MemoryMonitor();
var app = new CliApplication(new ConsoleRenderer(), processService, cpuMonitor, memoryMonitor);
return args.Length == 0 ? app.RunInteractive() : app.Run(args);
