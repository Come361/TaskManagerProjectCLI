# Person 4 — CLI and integration

The detailed boundaries and acceptance criteria are in [PROJECT_PLAN.md](PROJECT_PLAN.md).
Mark an item only after it works on Windows.

- [x] Extend parsing for `processes`, `process`, `kill`, `cpu`, `memory`, and
      `dashboard`.
- [x] Validate PID arguments and the `--force` option.
- [x] Accept a positive optional row count for `processes`, `cpu`, and `memory`.
      Defaults remain all processes and top five CPU/memory rows.
- [x] Add table, byte-unit, percentage, and error rendering.
- [x] Add kill confirmation.
- [x] Integrate `ProcessService` and manually check its commands.
      Live listing, detail, cancellation, and termination work with a temporary test process.
- [x] Integrate `CpuMonitor` and manually check its command.
      Live totals and top five checked against Task Manager and a controlled CPU load.
      Process list, detail, and dashboard also show sampled per-process CPU.
- [x] Integrate `MemoryMonitor` and manually check its command.
      Live RAM and top-five processes checked against Task Manager and Get-Process.
- [x] Add dashboard refresh and Ctrl+C handling.
- [x] Sort dashboard rows by CPU, RAM, thread count, name, or PID.
      Plain `dashboard` keeps RAM order; the chosen order persists during refresh.
- [x] Reverse dashboard sort direction with `r` or `reverse`.
      CPU readings marked `--` stay after measured rows.
- [x] Expose Person 1's name filter and uptime, Person 2's watch and CPU sample
      interval, and Person 3's services panel through discoverable CLI commands.
      Checked help, redirected snapshots, and interactive Q/Ctrl+C on Windows.
- [x] Integrate Person 1's F07 `start <executable>` command and quoted-path
      input while preserving the existing dashboard commands. Checked a real
      executable, missing executable, invalid syntax, and regressions on Windows.
- [x] Complete `MANUAL_TESTS.md` on Windows, recording real-service checks as blocked.
- [x] Finish README examples, known limits, and demo sequence.
