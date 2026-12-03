# Manual Test Record

Run this checklist on Windows 10 or 11 before each demonstration build. Enter
`Pass`, `Fail`, or `Blocked` and add only the short detail needed to reproduce a
failure.

| ID | Check | Expected result | Status | Notes |
|---|---|---|---|---|
| M01 | `wintask help` | Lists valid command syntax | Pass | `wintask.cmd help` shows commands and options. |
| M02 | `wintask processes` | Table contains PID, name, CPU, RAM, threads | Pass | Live PID 23172 showed 12.5% CPU under a one-core test load; inaccessible rows show `--`. |
| M03 | `wintask process <valid-pid>` | Shows process and its threads | Pass | Inspected a running PowerShell PID and its threads. |
| M04 | `wintask process abc` and `process 0` | Friendly invalid-PID message | Pass | Both returned exit code 1; no stack trace. |
| M05 | `wintask process 999999` | Friendly not-found message | Pass | Live service returned a readable error and exit code 1. |
| M06 | Inspect protected processes | List continues without crashing | Pass | PID 4 listed; its thread CPU times raise Win32Exception (access denied), and detail shows 0 accessible threads without crashing. |
| M07 | Kill test process, answer `n` | Process remains running | Pass | Temporary hidden PowerShell process remained alive. |
| M08 | Kill test process, answer `y` | Process stops | Pass | Same test process exited; `--force` stopped a separate test process. |
| M09 | Kill WinTask CLI's own PID | Operation is refused | Pass | Sent its own PID with `--force`; refusal shown. |
| M10 | `wintask cpu` | Total and top five CPU values are plausible | Pass | Three idle captures and a controlled load returned five live rows; one busy PowerShell process showed 12.4% on eight logical CPUs. WinTask 24.2% aligned with Task Manager about 24%. |
| M11 | `wintask memory` | RAM totals and top five values are plausible | Pass | Live 16.0 GB total and 9.7–9.8 GB used matched Task Manager approximately; top five aligned with Get-Process. |
| M12 | `wintask dashboard` | View refreshes without scrolling continuously | Pass | Live CPU, RAM, and process rows refreshed; Q stopped it. |
| M13 | Press Ctrl+C in dashboard | Dashboard stops cleanly and returns to prompt | Pass | Rechecked with live CPU sampling; Ctrl+C closed the dashboard with exit code 0. |
| M14 | Use a narrow console | Output remains usable and does not crash | Pass | Dashboard refreshed at 60 columns with live CPU and RAM values. |
| M15 | Run an unknown command | Error and help hint appear; no stack trace | Pass | `bogus` returned exit code 1. |
| M16 | Inspect and kill an already exited test process | Friendly not-found result | Pass | Temporary PowerShell PID 39580 exited; `process` and `kill --force` each returned exit code 1 with a clear message. |
| M17 | List while a test process exits | Listings continue successfully | Pass | Across 15 scans, temporary PID 21444 disappeared after scan 9; every `processes` command returned exit code 0. |
| M18 | Optional row counts | Defaults and positive counts show requested rows; invalid counts are rejected | Pass | `cpu`/`memory` showed 5; `cpu 2`/`memory 2` showed 2; `cpu 10`/`memory 10` showed 10; `processes 3` showed 3. Zero, negative, text, and extra arguments returned exit code 1. |
| M19 | Dashboard sorting | CPU, RAM, threads descending; name, PID ascending; invalid sort rejected | Pass | Live snapshots showed 10 rows in each selected order. Missing CPU readings followed numeric values. Invalid sort names returned exit code 1. |
| M20 | Reverse dashboard sorting | `dashboard <sort> r` reverses each sort; `dashboard r` reverses RAM | Pass | All five reverse sorts showed 10 rows in the opposite direction. `dashboard cpu reverse` also worked; malformed arguments returned exit code 1. |
| M21 | Person 1 name filter | Case-insensitive and multiword matches, count limit, and empty result | Pass | `processes 2 --name SVCHOST` showed 2; `--name Memory Compression` showed 1; `-n svchost` worked; unmatched name showed zero rows. Missing filter and invalid count returned exit code 1. |
| M22 | Person 1 start time and uptime | Uptime increases; inaccessible start time is shown as unavailable | Pass | Temporary PowerShell process increased from 1s to 4s. `process 4` returned exit code 0 and showed unavailable start time/uptime. |
| M23 | `services` snapshot | Live service counts and rows match Windows | Pass | 139 running and 198 stopped matched `Get-Service`; 15 rows shown with 322 hidden. Invalid extra argument returned exit code 1. |
| M24 | Interactive `services` | Refreshes in place; Q and Ctrl+C return to prompt | Pass | Observed successive updates in a real terminal; Q and Ctrl+C each closed the panel cleanly. |
| M25 | Person 2 single-process capture | Returns live CPU/RAM/threads for a valid PID and null for exited/invalid PIDs | Pass | Busy PowerShell PID showed 13.7% CPU; invalid and exited PIDs returned null. |
| M26 | `watch <pid>` command | Opens a live single-process panel; Q and Ctrl+C return | Pass | Watched an owned PowerShell process in a real terminal; CPU, memory, threads, and uptime updated. Q and Ctrl+C each returned to the prompt. Invalid PID was rejected. |
| M27 | Adjustable CPU sample interval | CLI accepts and validates a chosen sample duration | Pass | `cpu 3 --interval-ms 250` showed three rows. `cpu --interval-ms 50` returned exit code 1; default remains one second. |
| M28 | Start an executable | Reports PID; quoted path, missing executable, and bad syntax are handled | Pass | `wintask.cmd start C:\Windows\System32\whoami.exe` returned PID and immediate exit code 0. Interactive quoted `C:\Program Files\Git\cmd\git.exe` worked. Missing executable, missing argument, and extra argument returned exit code 1. |

## Person 1 integration check — 2026-10-10

- Branch: `person-4/cli`, based on Person 1 commit `c6a1c39`.
- Windows: NT 10.0.26200.0. Built with .NET SDK 10.0.401 using cached .NET 8
  reference packages; ran on runtime 10.0.12 with major roll-forward.
- Live process listing, detail, cancellation, confirmed termination, forced
  termination, protected PID refusal, and missing PID handling were checked.
- At the time of this October 10 check, CPU and memory command values were
  labeled samples. The dashboard used sample totals and live process rows.

## Person 1 edge-case check — 2026-10-10

- Rebuilt on Windows with .NET SDK 10.0.401: zero warnings and zero errors.
- Invalid text and zero PIDs were rejected; a missing PID returned a friendly
  error. Both lookup and forced kill of an already exited temporary process
  returned a friendly not-found result.
- PID 4 was listed, but a direct C# probe found all 303 thread CPU times raised
  `Win32Exception` (access denied). `process 4` showed zero accessible thread
  details and returned exit code 0. This is expected for protected processes.
- Fifteen process listings during a temporary process exit all returned exit
  code 0; the process was present in scans 1–9 and absent in scans 10–15.

## Person 3 memory integration check — 2026-10-22

- Fast-forwarded Person 3's monitor into `main` and wired it into `Program.cs`.
  Built on Windows with zero warnings and zero errors.
- `memory` reported 16.0 GB total, around 9.7–9.8 GB used, and five live
  processes sorted by working-set size. Task Manager's Performance > Memory
  view showed 16.0 GB total and about 9.7 GB used. `Get-Process` showed the
  same five largest process IDs within normal snapshot changes.
- `cpu` still showed labeled samples. The dashboard showed live memory and
  process rows alongside a labeled sample CPU total. Its 60-column view
  refreshed and closed with Q.
- Twelve memory captures returned exit code 0 while a temporary process
  exited. A direct scan found no access-denied memory fields on this machine,
  so that catch path was not exercised. The Windows API failure path now
  reports an error instead of displaying zero totals.

## Person 2 CPU integration check — 2026-10-22

- Merged Person 2's branch into `main`, replaced the process-sum system CPU
  estimate with Windows system CPU time counters, and removed unused sample
  fixtures. The build completed with zero warnings and zero errors.
- Three repeated `cpu` commands returned plausible live totals and five top
  processes. A short busy PowerShell process appeared first at 12.4% on eight
  logical CPUs, while total CPU rose to 20.5% and later fell after it exited.
- WinTask showed 24.2% near a Task Manager Performance > CPU reading of about
  24%. Exact values vary because the two views sample at different moments.
- Five CPU captures succeeded while temporary processes exited. A direct
  Windows probe found 230 access-denied process CPU-time reads; the monitor
  skipped these and `cpu` still returned exit code 0.
- The dashboard refreshed with live CPU and RAM at 60 columns and closed with
  Q or Ctrl+C. At the time of that check, the CPU contract returned only the
  top five CPU processes, so the general `processes` table lacked CPU values.

## Per-process CPU integration check — 2026-10-22

- Extended the CPU snapshot with all readable PID-to-CPU readings while keeping
  the `cpu` command's top-five view. Built on Windows with zero warnings and
  zero errors.
- A busy PowerShell PID 23172 showed 12.5% in `processes` and 12.5% in
  `process 23172`; both commands returned exit code 0. The latter also showed
  its threads.
- `cpu` still showed its top-five list. A dashboard snapshot returned exit code
  0 and displayed numeric CPU values on readable memory-sorted rows. Protected
  rows displayed `--`. A missing PID returned a friendly error with exit code 1.

## Optional row count check — 2026-10-23

- Built on Windows with zero warnings and zero errors into a separate temporary
  output folder because a running WinTask window held the normal executable.
- Verified the default five rows for `cpu` and `memory`, 2 and 10 requested rows
  for each, and 3 rows for `processes`. A count of zero, a negative count,
  nonnumeric text, or an extra argument returned a usage error with exit code 1.

## Dashboard sort check — 2026-10-23

- Built on Windows with zero warnings and zero errors in a separate temporary
  output folder. Checked snapshots for `dashboard cpu`, `ram`, `threads`,
  `name`, and `pid`; each displayed ten rows under the selected heading.
- CPU and thread rows began with the largest values; RAM began with the largest
  working sets; names and PIDs began in ascending order. Unknown names and
  numeric sort arguments returned a usage error with exit code 1.

## Reverse dashboard sort check — 2026-10-23

- Built on Windows with zero warnings and zero errors. Live snapshots for
  `dashboard cpu r`, `ram r`, `threads r`, `name r`, and `pid r` each showed ten
  rows and a reversed heading. Lowest measured CPU, RAM, and thread counts
  appeared first; name and PID ran downward. `dashboard r` reversed RAM.
- The full `reverse` word worked as well. Invalid sort/flag combinations
  returned exit code 1. Unavailable CPU readings remained after measured rows.

## November 12 branch integration check

- Merged Person 2's `person-2/f05-f08` and Person 3's
  `person-3/service-details` into `main` without conflicts. The normal
  `dotnet build WinTaskCli.sln --no-restore` passed with zero warnings and
  zero errors after restoring the new ServiceController package.
- Rechecked Person 1's November 10 name filter and process start time/uptime.
  Both worked on live Windows processes. Protected PID 4 showed unavailable
  start time and uptime without crashing.
- The `services` snapshot matched `Get-Service` at the same check (139 running,
  198 stopped); a later run showed 140 running and 197 stopped as services
  changed. Interactive refresh, Q, and Ctrl+C worked.
- Person 2's single-process capture returned live CPU, memory, and threads for
  a busy test process. At this check, its `watch <pid>` CLI view and adjustable
  CPU sample interval were not yet implemented.

## November 13 user-facing feature check

- Added `watch <pid>` to the CLI using Person 2's single-process capture. A
  live terminal showed successive snapshots with increasing uptime; Q and
  Ctrl+C each returned to the prompt. The panel keeps the original process
  handle so a reused PID cannot silently switch to another process.
- Exposed the CPU sample duration as `cpu [count] --interval-ms <ms>` with a
  100–5000 ms range. The normal solution build passed with zero warnings and
  zero errors. A 100 ms sample finished in 289 ms and a 2000 ms sample in
  2148 ms including startup. Invalid values and missing watch PIDs returned
  exit code 1.
- Through the built CLI, checked help discoverability, case-insensitive name
  filtering, process uptime, a redirected watch snapshot, the services panel,
  and a three-row CPU sample. All checks passed.
- One inaccessible Explorer process returned an access-denied error in `watch`;
  an owned PowerShell process displayed live values. Windows permissions can
  limit which processes a user can inspect.

## December 3 Person 1 F07 merge check

- Merged `person-1/Optional-Features` into `main`. Resolved conflicts in the
  command dispatcher and dashboard command list while keeping the existing
  filter, watch, services, and CPU interval commands.
- `dotnet build WinTaskCli.sln --no-restore` passed with zero warnings and zero
  errors. The public `wintask.cmd` launcher started a chosen executable and
  reported its PID. Missing executables and invalid start syntax returned
  readable errors with exit code 1.
- An interactive quoted path with spaces was accepted. Help and dashboard
  expose `start`; filtered processes, CPU interval, watch, and services still
  returned live data after the merge.
