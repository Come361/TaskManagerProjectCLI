# WinTask CLI

WinTask CLI is a small Windows command-line task manager for the COME 361
course project at Dogus University. It will list running processes, stop a
process, and show surface-level CPU, memory, and thread information in a
readable terminal view.

The project deliberately has a one-month MVP feature scope. The ten-week
course schedule is used for gradual implementation, integration, manual
testing, documentation, and presentation preparation—not for adding more
features.

## Commands

```text
wintask processes [count]         List processes (default: all)
wintask process <pid>             Show one process and its threads
wintask kill <pid>                Ask for confirmation, then stop a process
wintask kill <pid> --force        Stop without the confirmation prompt
wintask cpu [count]               Show CPU usage (default: top 5)
wintask memory [count]            Show memory usage (default: top 5)
wintask dashboard [sort] [r]      Refresh overview (cpu, ram, threads, name, pid)
wintask help                      Show command help
wintask version                   Show the version
```

## Technology

- C# and .NET 8
- Windows 10/11 terminal
- Built-in .NET APIs and small Windows API calls only where needed
- No database, GUI, accounts, networking, CI pipeline, or automated test suite

## Run on Windows

Double-click `wintask.cmd` to start one CLI session. The overview panel shows
available commands above the `wintask>` prompt. Type commands without
`wintask.cmd`:

```text
wintask> help
wintask> processes
wintask> processes 20
wintask> process <pid>
wintask> cpu
wintask> cpu 10
wintask> memory
wintask> memory 10
wintask> dashboard
wintask> dashboard cpu
wintask> dashboard cpu r
wintask> exit
```

The window stays open between commands and closes when you type `exit`. The
`dashboard` command refreshes every two seconds; press `Q` or Ctrl+C to return
to the prompt. When output is redirected, it prints one snapshot instead.
You can also run one command from a terminal with `.\wintask.cmd processes`.
The command file builds the .NET 8 project, reuses a previous package restore
when available, and can use a newer .NET runtime when .NET 8 is not installed.

## Build

```powershell
dotnet build WinTaskCli.sln
dotnet run --project src/WinTaskCli -- help
```

## Current integration

`processes`, `process <pid>`, and `kill <pid>` use Person 1's live
`ProcessService`. It lists readable Windows processes, shows accessible thread
details, and can terminate an allowed process. `kill` asks for `y` before
stopping a process unless `--force` is given. PID 0, PID 4, and WinTask's own
PID are refused. A protected or exited process may be missing from the list or
have no thread details. The process list and detail view show sampled CPU values
for readable processes. Sampling takes about one second; an inaccessible or
exited process shows `--` for CPU.

`memory` uses Person 3's live `MemoryMonitor` for physical RAM totals and the
five processes with the largest working sets. `cpu` uses Person 2's live
`CpuMonitor` for system CPU and the five busiest readable processes over a
one-second sample. The dashboard refreshes live CPU, RAM, and process rows
every two seconds. Its process table is sorted by memory use and matches each
row to the same CPU sample by PID. Protected or short-lived processes may show
`--` for CPU. Invalid input returns exit code 1.

`dashboard` shows ten process rows sorted by RAM by default. Use `dashboard cpu`,
`dashboard ram`, or `dashboard threads` for highest values first; use
`dashboard name` for alphabetical names or `dashboard pid` for ascending PIDs.
The chosen order is used on every refresh. Processes without a readable CPU
sample appear after those with one when sorting by CPU.

Add `r` (or `reverse`) after the sort name to reverse its direction. For
example, `dashboard cpu r` shows the lowest measured CPU first, while
`dashboard pid r` shows the highest PID first. `dashboard r` reverses the
default RAM order. CPU rows without a reading stay at the end in either order.

The optional `[count]` is a positive whole number. `processes 20` shows up to
20 PIDs in PID order; `cpu 10` shows up to 10 readable processes ranked by
sampled CPU; `memory 10` shows up to 10 processes ranked by working-set memory.
If fewer processes are available, fewer rows appear. The commands without a
count keep their original defaults.

## Demo sequence

1. Start a harmless process you own, such as Notepad, and open `wintask.cmd`.
2. Run `processes`, find its PID, then run `process <pid>` to show live details.
3. Run `cpu` and `memory` to show live system and top-process readings.
4. Run `dashboard`, watch it refresh, then press `Q` or Ctrl+C to return.
5. Run `kill <pid>` and answer `n` to show cancellation. Run it again and
   answer `y` to close only that test process.
6. Run `process abc` and `process 999999` to show friendly errors.
7. Type `exit` to close the session.

Responsibilities are in [the project plan](docs/PROJECT_PLAN.md), and the
day-to-day checklist is in [the team backlog](docs/TEAM_BACKLOG.md).

## Repository ownership

Each developer has an exclusive implementation area:

- Person 1: `Services/ProcessService.cs` Eren
- Person 2: `Services/CpuMonitor.cs` Gürkan
- Person 3: `Services/MemoryMonitor.cs` Çağlar
- Person 4: `Program.cs`, `Commands/`, and `UI/` Mustafa Güray

The files under `Models/` and the service interface files are shared contracts.
They should change only after the team agrees, which keeps normal feature work
from producing merge conflicts.
