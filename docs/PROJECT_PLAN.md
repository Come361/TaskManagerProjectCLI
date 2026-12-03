# WinTask CLI Project Plan

## 1. Project definition

WinTask CLI is a Windows command-line task manager. It gives a student-level,
surface view of running processes and computer resource use without trying to
replace Windows Task Manager. It is a four-person COME 361 project with the
feature scope of a focused one-month MVP and a ten-week delivery schedule.

### Problem

Windows users can inspect processes through Task Manager or PowerShell, but
those tools either use a graphical interface or require several separate
commands. This project demonstrates operating-system concepts by bringing the
most understandable process, CPU, memory, and thread information into one CLI.

### MVP outcome

From Windows Terminal, a user can:

1. List processes with PID, name, CPU, memory, and thread count.
2. Inspect one process and list its threads.
3. Terminate a process by PID after a confirmation prompt.
4. See total CPU usage and the highest-CPU processes.
5. See total/available/used RAM and the highest-memory processes.
6. Open a simple dashboard that refreshes the information every two seconds.
7. Receive readable messages for invalid PIDs, exited processes, access denial,
   and unsupported commands.

### Explicitly out of scope

- Graphical UI, mouse support, remote computers, user accounts, or networking
- Pausing, prioritizing, or scheduling processes
- Persistent history, database storage, alerts, exporting, or configuration
- GPU, disk, network, temperature, or startup-program monitoring
- CI/CD, installers, telemetry, benchmarks, or a formal automated test suite
- Perfect Task Manager parity or administrator-only system process control

No new feature is added unless an existing MVP item is removed. This prevents
the four-month calendar from silently turning into a four-month feature scope.

Scope update (2026-11-12): The team approved the optional read-only Windows
services panel (F02). It shows service names and states and refreshes like the
dashboard. Service control and detailed service inspection remain out of scope.

Scope update (2026-12-03): F07 adds `start <executable>` for launching one
user-chosen executable and reporting its PID. It does not run a shell command
or accept program arguments.

## 2. Technical approach

Use .NET 8 and C#. `System.Diagnostics.Process` supplies process and thread
data. CPU usage is calculated from two samples rather than presented as an
instantaneous value. System-wide CPU and memory values may use small,
well-commented Windows API calls when the managed API does not expose them.
The dashboard is ordinary console output: clear/redraw, fixed-width columns,
simple percentage bars, and a two-second refresh loop stopped by Ctrl+C.

```text
arguments
   |
CliApplication (Person 4)
   |-------------------|------------------|
IProcessService      ICpuMonitor       IMemoryMonitor
   |                   |                  |
Person 1            Person 2           Person 3
   |-------------------|------------------|
           records in Models (frozen contract)
                       |
             ConsoleRenderer (Person 4)
```

The command layer depends only on interfaces and model records. This means each
monitor can be built independently and the CLI can temporarily use simple
placeholder data during integration.

## 3. Stable contracts and merge-conflict rules

The initial contracts are in `Models/` and the `I*` files in `Services/`.
Freeze them after the first team review.

Rules:

1. Each person edits only the files in their ownership area during feature work.
2. A contract change is proposed first in the group chat and merged separately.
3. Person 4 owns `Program.cs`, dependency wiring, commands, UI, and releases.
4. Implementation classes use these exact future filenames:
   `ProcessService.cs`, `CpuMonitor.cs`, and `MemoryMonitor.cs`.
5. Nobody creates a second process model, output helper, or command parser.
6. Branches are `person-1/process`, `person-2/cpu`, `person-3/memory`, and
   `person-4/cli`. Pull/rebase from `main` before handing work to Person 4.
7. Integrate one area at a time in the order Process, CPU, Memory, then dashboard.

### Data conventions

- CPU: `double`, 0 through 100, one decimal place in the UI.
- Memory: bytes in services; Person 4 converts to MB/GB for display.
- Time: `DateTimeOffset`; duration: `TimeSpan`.
- Missing/inaccessible data: skip the item or return a friendly result; do not
  crash the full process list.
- Lists are sorted by the command layer unless the interface states otherwise.

## 4. Responsibilities and acceptance criteria

### Person 1 — Process management

Exclusive file: `Services/ProcessService.cs`.

- Implement `IProcessService.GetProcesses` with PID, name, working-set memory,
  and thread count. CPU may remain zero here because Person 2 owns calculation.
- Implement lookup by PID and thread enumeration.
- Implement termination with `Process.Kill` and return a useful message.
- Handle process-exited races, invalid PID, and access-denied exceptions.
- Never terminate until the CLI has confirmed; confirmation itself belongs to
  Person 4. Refuse PID 0, PID 4, and the WinTask CLI's own PID.
- Give Person 4 a short note containing any exceptions or Windows permissions
  observed during manual checks.

Done when process listing, detail/thread listing, and safe termination work on
Windows for ordinary user-owned processes without crashing on protected ones.

### Person 2 — CPU monitoring

Exclusive file: `Services/CpuMonitor.cs`.

- Implement `ICpuMonitor.Capture`.
- Measure system-wide CPU across a short interval (default target: one second).
- Measure per-process CPU using change in `TotalProcessorTime`, elapsed wall
  time, and logical processor count.
- Clamp display values to 0–100 and return the top five processes.
- Treat processes that exit or deny access during sampling as unavailable.
- Document the formula in a code comment and manually compare rough values with
  Windows Task Manager; exact matching is not required.

Done when repeated captures return believable total and top-process values and
normal process races do not terminate the application.

### Person 3 — RAM/memory monitoring

Exclusive file: `Services/MemoryMonitor.cs`.

- Implement `IMemoryMonitor.Capture`.
- Return total and available physical RAM; derive used RAM through the model.
- Return the five processes with the highest working-set memory.
- Handle overflow/conversion carefully and skip inaccessible/exited processes.
- Manually compare approximate values with Windows Task Manager.

Done when totals are expressed in bytes, top processes are correctly ordered,
and values are plausible on Windows 10/11.

### Person 4 — CLI, integration, and manual testing

Exclusive files: `Program.cs`, `Commands/*`, and `UI/*`. Person 4 also controls
the final edits to shared contracts after team agreement.

- Parse all commands in the README and validate numeric PIDs/options.
- Wire the three service implementations into `CliApplication`.
- Render aligned tables and reusable ASCII usage bars without external UI
  packages. Cope with narrow terminals by showing fewer columns.
- Require a `y` confirmation before kill unless `--force` is present.
- Implement the dashboard refresh loop and exit cleanly on Ctrl+C.
- Run the manual checklist, record issues, and coordinate fixes with the owner.
- Prepare final README usage examples and demonstration order.

Done when a fresh Windows machine with .NET 8 can build the solution and a user
can complete the demo flow without an unhandled exception.

## 5. Ten-week schedule without scope growth

The feature work remains roughly one month. Remaining course time is used for
the existing integration, refinement, documentation, and presentation tasks.

| Week | Person 1 | Person 2 | Person 3 | Person 4 | Team result |
|---|---|---|---|---|---|
| 1 | API research and process spike | CPU formula/API spike | RAM API spike | CLI layout and contract review | Contracts frozen |
| 2 | Process list | CPU snapshot | Memory snapshot | Parser and help | First independent parts ready |
| 3 | Process detail | Top-process CPU | Top-memory list | Table renderer | Independent MVP parts ready |
| 4 | Threads and kill safety | Integrate CPU and tune sampling | Integrate memory and units | Integrate process commands | Process feature integrated |
| 5 | Fix integration issues | Continue CPU integration and sampling tuning | Continue memory integration and units | CPU and memory commands | All single commands work |
| 6 | Windows permission checks | Cross-check values | Cross-check values | Dashboard integration | Full MVP works |
| 7 | Bug fixes only | Bug fixes only | Bug fixes only | Manual test pass | Manual checks completed |
| 8 | Continue bug fixes only | Continue bug fixes only | Continue bug fixes only | UX cleanup | Stable release candidate |
| 9 | Technical write-up | CPU explanation | Memory explanation | User guide and screenshots | Report materials ready |
| 10 | Rehearse own section | Rehearse own section | Rehearse own section | Package demo and coordinate | Submission/demo ready |

If work finishes early, use the time for bug fixing, code comments, manual
checks, report quality, and rehearsal. Do not add out-of-scope monitoring.

## 6. Integration contract

Feature handoff to Person 4 includes:

- The implementation file compiling on Windows.
- No edits outside the owner's area unless agreed beforehand.
- A three-line note: what works, how it was manually tried, and known limits.
- One predictable failure behavior (friendly return/exception) rather than
  printing directly from a service. Only the UI layer prints.

Person 4 integrates small changes frequently. If an integration problem belongs
inside a service, its owner fixes it rather than Person 4 editing that service.

## 7. Manual test and demonstration plan

No automated test project is required. Before a release, Person 4 records pass,
fail, and a short note for each case in `docs/MANUAL_TESTS.md`.

Recommended demo flow:

1. Open Windows Terminal and run `wintask help`.
2. Run `wintask processes` and identify a harmless test process such as Notepad.
3. Run `wintask process <pid>` to show its details and threads.
4. Run `wintask cpu`, `wintask memory`, then `wintask dashboard`.
5. Stop the dashboard with Ctrl+C.
6. Run `wintask kill <notepad-pid>`, show confirmation, and verify it closes.
7. Show graceful errors with a nonnumeric and a nonexistent PID.

## 8. Findings, assumptions, and risks

- A process can exit between enumeration and property access. Every service must
  expect that race and continue.
- Protected Windows processes may throw access-denied errors. That is expected,
  not an application failure.
- CPU percentage requires a time interval; a single `TotalProcessorTime` value
  is not CPU usage. Sampling makes `cpu` slightly slower by design.
- Working set is chosen for understandable live process memory. It is not a full
  account of every kind of allocated or shared memory.
- Thread states and timing can be inaccessible for protected processes.
- Console width, redirection, and Ctrl+C need deliberate handling in dashboard
  code. Color is optional; text must remain understandable without it.
- `.NET 8` must be installed unless the team later chooses to publish a
  self-contained build. An installer remains out of scope.

## 9. Final definition of done

- All seven user-facing capabilities under MVP outcome work on Windows 10/11.
- `dotnet build WinTaskCli.sln` succeeds from a clean clone.
- The manual checklist contains no unresolved demo-blocking failures.
- Ordinary invalid input and permission failures show a message, not a stack trace.
- README contains build, command, limitation, and demo instructions.
- No out-of-scope feature or unnecessary infrastructure has been introduced.
