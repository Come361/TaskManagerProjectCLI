using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Read physical RAM and the processes using the most working-set memory.
public sealed class MemoryMonitor : IMemoryMonitor
{
    private const int TopProcessLimit = 5;

    // Windows API structure for physical and virtual memory status.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private sealed class MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;

        // Give Windows the structure size it expects.
        public MEMORYSTATUSEX()
        {
            dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>();
        }
    }

    // Ask Windows for current physical memory totals.
    [return: MarshalAs(UnmanagedType.Bool)]
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

    // Capture live totals and the five largest accessible processes.
    public MemorySnapshot Capture()
    {
        var capturedAt = DateTimeOffset.UtcNow;

        var memStatus = new MEMORYSTATUSEX();
        if (!GlobalMemoryStatusEx(memStatus))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read physical memory from Windows.");

        var totalBytes = memStatus.ullTotalPhys;
        // Ensure AvailableBytes never exceeds TotalBytes to prevent UsedBytes underflow.
        var availableBytes = Math.Min(memStatus.ullAvailPhys, totalBytes);

        var candidates = new List<ProcessInfo>();
        Process[] processes = Process.GetProcesses();

        foreach (Process process in processes)
        {
            try
            {
                int pid = process.Id;
                string name = string.IsNullOrWhiteSpace(process.ProcessName) ? "unknown" : process.ProcessName;
                long workingSet = Math.Max(0L, process.WorkingSet64);

                int threadCount = 0;
                try
                {
                    threadCount = process.Threads.Count;
                }
                catch (Exception exception) when (IsExpectedProcessException(exception))
                {
                    // Protected processes may deny thread enumeration; keep the process entry anyway.
                }

                candidates.Add(new ProcessInfo(
                    ProcessId: pid,
                    Name: name,
                    CpuPercent: 0.0,
                    MemoryBytes: workingSet,
                    ThreadCount: threadCount));
            }
            catch (Exception exception) when (IsExpectedProcessException(exception))
            {
                // Skip processes that exited or denied access during inspection.
            }
            finally
            {
                process.Dispose();
            }
        }

        IReadOnlyList<ProcessInfo> topProcesses = candidates
            .OrderByDescending(p => p.MemoryBytes)
            .ThenBy(p => p.ProcessId)
            .Take(TopProcessLimit)
            .ToList();

        return new MemorySnapshot(
            CapturedAt: capturedAt,
            TotalBytes: totalBytes,
            AvailableBytes: availableBytes,
            TopProcesses: topProcesses);
    }

    // Read past peak working-set memory for one process, returning null if access is denied or it exits.
    public static long? TryGetPeakWorkingSetBytes(Process process)
    {
        try
        {
            return Math.Max(0L, process.PeakWorkingSet64);
        }
        catch (Exception exception) when (IsExpectedProcessException(exception))
        {
            // Keep going without peak memory if Windows blocks it or the process already exited.
            return null;
        }
    }

    // Ignore process races and access restrictions, but keep unexpected errors visible.
    private static bool IsExpectedProcessException(Exception exception) =>
        exception is ArgumentException
            or InvalidOperationException
            or NotSupportedException
            or UnauthorizedAccessException
            or Win32Exception;
}
