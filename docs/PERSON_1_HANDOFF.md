# Person 1 handoff to Person 4

- **What works:** `ProcessService` is integrated through `Program.cs`. It lists and looks up processes, reads accessible threads, and stops allowed PIDs after Person 4's confirmation step. PID 0, PID 4, and WinTask's own PID are refused.
- **Windows check:** On 2026-10-10, invalid and exited PID lookups returned friendly errors; 15 listings stayed successful while a temporary process exited. PID 4 stayed readable while its inaccessible thread details were skipped. Details are in [MANUAL_TESTS.md](MANUAL_TESTS.md).
- **Known limits:** Protected or rapidly exiting processes may be skipped or have fewer thread details. `ProcessService` reports process CPU as zero; the CLI shows `--` until Person 2's `CpuMonitor` is integrated. Working-set memory is a snapshot and can change between refreshes.
