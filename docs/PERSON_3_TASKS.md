# Person 3 — RAM/memory monitoring

The detailed boundaries and acceptance criteria are in [PROJECT_PLAN.md](PROJECT_PLAN.md).
Mark an item only after it works on Windows.

- [x] Add `Services/MemoryMonitor.cs` implementing `IMemoryMonitor`.
- [x] Read total and available physical RAM.
- [x] Collect process working-set memory.
- [x] Return the top five memory processes.
- [x] Check approximate results against Task Manager.
      On 2026-10-22, both showed 16.0 GB total and about 9.7–9.8 GB used.
- [ ] Check process-exit and access-denied behavior.
      Twelve captures succeeded while a temporary process exited. No access-denied
      memory field occurred during this Windows check; the catch path remains untested.
- [x] Hand implementation and API note to Person 4.
      See [PERSON_3_HANDOFF.md](PERSON_3_HANDOFF.md).
