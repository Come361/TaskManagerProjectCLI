using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Measure Windows CPU activity and the busiest readable processes.
public sealed class CpuMonitor : ICpuMonitor
{
    private const int TopProcessLimit = 5;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;

        // Combine the two Windows counters into one unsigned value.
        public readonly ulong ToUInt64() => ((ulong)High << 32) | Low;
    }

    // Read CPU time for the whole machine; kernel time includes idle time.
    [return: MarshalAs(UnmanagedType.Bool)]
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);

    // Sample total CPU and per-process CPU over the requested interval.
    public CpuSnapshot Capture(TimeSpan sampleDuration)
    {
        if (sampleDuration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(sampleDuration), "CPU sampling needs a positive interval.");

        var firstProcesses = new Dictionary<int, (TimeSpan CpuTime, long SampleTick)>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    var cpuTime = process.TotalProcessorTime;
                    firstProcesses[process.Id] = (cpuTime, Stopwatch.GetTimestamp());
                }
                catch (Exception exception) when (IsExpectedProcessException(exception))
                {
                    // Processes can exit or deny access while we sample them.
                }
            }
        }

        if (!GetSystemTimes(out var firstIdle, out var firstKernel, out var firstUser))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read Windows CPU times.");

        Thread.Sleep(sampleDuration);

        if (!GetSystemTimes(out var lastIdle, out var lastKernel, out var lastUser))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read Windows CPU times.");

        // Kernel includes idle, so busy CPU is (kernel + user - idle) / (kernel + user).
        var idleDelta = lastIdle.ToUInt64() - firstIdle.ToUInt64();
        var kernelDelta = lastKernel.ToUInt64() - firstKernel.ToUInt64();
        var userDelta = lastUser.ToUInt64() - firstUser.ToUInt64();
        var totalDelta = kernelDelta + userDelta;
        var totalUsage = totalDelta == 0 ? 0 : Math.Clamp(
            (totalDelta - Math.Min(idleDelta, totalDelta)) * 100d / totalDelta, 0, 100);

        var candidates = new List<ProcessInfo>();
        var processCpuPercent = new Dictionary<int, double>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (!firstProcesses.TryGetValue(process.Id, out var first))
                        continue;

                    var cpuTime = process.TotalProcessorTime;
                    var elapsed = Stopwatch.GetElapsedTime(first.SampleTick).TotalMilliseconds;
                    var cpuUsed = (cpuTime - first.CpuTime).TotalMilliseconds;
                    if (elapsed <= 0 || cpuUsed < 0)
                        continue;

                    // A process percentage is its CPU-time change divided by elapsed
                    // wall time and logical CPU count, then limited to 0–100.
                    var cpuPercent = Math.Clamp(
                        cpuUsed * 100d / (elapsed * Environment.ProcessorCount), 0, 100);
                    processCpuPercent[process.Id] = cpuPercent;
                    candidates.Add(new ProcessInfo(
                        process.Id,
                        process.ProcessName,
                        cpuPercent,
                        Math.Max(0, process.WorkingSet64),
                        process.Threads.Count));
                }
                catch (Exception exception) when (IsExpectedProcessException(exception))
                {
                    // A process can disappear or become inaccessible between reads.
                }
            }
        }

        return new CpuSnapshot(
            DateTimeOffset.UtcNow,
            totalUsage,
            candidates.OrderByDescending(process => process.CpuPercent)
                .ThenBy(process => process.ProcessId)
                .Take(TopProcessLimit)
                .ToList(),
            processCpuPercent);
    }

    // Identify ordinary process races and permission failures.
    private static bool IsExpectedProcessException(Exception exception) =>
        exception is ArgumentException
            or InvalidOperationException
            or NotSupportedException
            or UnauthorizedAccessException
            or Win32Exception;
}
