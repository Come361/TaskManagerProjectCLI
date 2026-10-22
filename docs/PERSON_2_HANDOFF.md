# Person 2 handoff to Person 4

- **What works:** `CpuMonitor.Capture()` samples live system CPU and the five busiest readable processes over the requested interval. `Program.cs` uses it for `cpu` and the dashboard.
- **Formula and Windows check:** System CPU is `(kernel + user - idle) / (kernel + user)` across two Windows `GetSystemTimes` readings; kernel includes idle. Each process uses `CPU-time change / (elapsed wall time × logical processor count)`, clamped to 0–100. On 2026-10-22, WinTask showed 24.2% near Task Manager's 24%, and a one-core test load appeared at 12.4% on an eight-thread machine. See [MANUAL_TESTS.md](MANUAL_TESTS.md).
- **Known limits:** Protected or short-lived processes are skipped. The CPU snapshot now retains a PID-to-CPU lookup alongside the top five, so `processes`, process detail, and memory-sorted dashboard rows show sampled CPU when readable. Each capture takes about one second; the dashboard starts captures every two seconds.
