# Person 2 — CPU monitoring

The detailed boundaries and acceptance criteria are in [PROJECT_PLAN.md](PROJECT_PLAN.md).
Mark an item only after it works on Windows.

- [x] Add `Services/CpuMonitor.cs` implementing `ICpuMonitor`.
- [x] Capture system CPU across a sample interval.
- [x] Capture per-process CPU deltas.
- [x] Normalize for logical processor count and clamp percentages.
- [x] Return the top five CPU processes.
- [x] Check approximate results against Task Manager.
      WinTask read 24.2% while Task Manager showed about 24% on 2026-10-22.
- [x] Check process-exit and access-denied behavior.
      Five captures succeeded while short-lived processes exited; protected CPU
      time reads were denied and skipped without failing the command.
- [x] Hand implementation and formula note to Person 4.
      See [PERSON_2_HANDOFF.md](PERSON_2_HANDOFF.md).
