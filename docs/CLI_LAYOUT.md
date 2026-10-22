# Person 4 CLI layout and contract review (Week 1)

The CLI keeps each command's output short enough to read in Windows Terminal.
Only the UI prints text. Commands ask the service interfaces for data and pass
the returned records to the renderer.

## Planned layout

- `help`: one usage line per command, including arguments and `--force`.
- `processes`: PID, name, CPU %, memory in MB, and thread count. In a narrow
  terminal, show PID, name, and memory first.
- `process <pid>`: process summary followed by a thread list.
- `cpu` and `memory`: system total first, then the top five processes.
- `dashboard`: the same simple summaries, refreshed every two seconds.
- Errors: one clear line plus a hint to run `wintask help`.

Example table shape (sample numbers, not live process data):

```text
PID    Name                 CPU %      Memory      Threads
1234   ExampleApp              2.5       84 MB           7
```

## Contract review

The existing contracts cover the planned commands without changes:

- `IProcessService` supplies process listing, lookup, threads, and a kill
  result with a message.
- `ICpuMonitor.Capture(TimeSpan)` supplies total CPU and top processes.
- `IMemoryMonitor.Capture()` supplies RAM totals and top processes.
- `ProcessInfo` uses bytes for memory and a 0-100 CPU percentage. The renderer
  will convert units and format percentages.
- `MemorySnapshot` derives used bytes from total and available bytes.

The service implementations are not in the scaffold yet. The week 2 command
parser can validate input and show a temporary unavailable message until the
other team members add their files. Shared contracts were reviewed here, but
freezing them is a team decision.
