# Person 3 handoff to Person 4

- **What works:** `MemoryMonitor.Capture()` returns live total and available physical RAM in bytes and the five readable processes with the highest working-set memory. `Program.cs` uses it for `memory` and the dashboard.
- **Windows check:** On 2026-10-22, the app built without warnings, matched Task Manager's RAM total and approximate usage, and returned twelve successful captures while a test process exited. Details are in [MANUAL_TESTS.md](MANUAL_TESTS.md).
- **Known limits:** Protected or exiting processes can be omitted from the top list. No access-denied memory field occurred in this check, so that path still needs a direct Windows exercise. If the Windows memory API fails, `Capture()` throws `Win32Exception`; the CLI displays its message and returns exit code 2. CPU values remain samples until Person 2's monitor arrives.
