# Person 1 — Process management

The detailed boundaries and acceptance criteria are in [PROJECT_PLAN.md](PROJECT_PLAN.md).
Mark an item only after it works on Windows.

- [x] Add `Services/ProcessService.cs` implementing `IProcessService`.
- [x] Enumerate processes safely.
- [x] Get one process by PID.
- [x] Enumerate threads for one process.
- [x] Kill an allowed process and report the result.
- [x] Block PID 0, PID 4, and the current application.
- [x] Check invalid, exited, and access-denied process behavior on Windows.
      See the Windows checks in [MANUAL_TESTS.md](MANUAL_TESTS.md).
- [x] Hand implementation and known-limit note to Person 4.
      See [PERSON_1_HANDOFF.md](PERSON_1_HANDOFF.md).

## Optional task ownership

- [x] F01 — Process name filter, taken by Person 1.
- [x] F04 — Show process start time or uptime, taken by Person 1.
- [x] F07 — Start a process, taken by Person 1.
