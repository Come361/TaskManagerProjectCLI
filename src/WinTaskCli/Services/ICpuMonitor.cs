using WinTaskCli.Models;
using System;

namespace WinTaskCli.Services;

// Describe CPU sampling supplied by the monitor implementation.
public interface ICpuMonitor
{
    // Capture system and top-process CPU usage over the requested interval.
    CpuSnapshot Capture(TimeSpan sampleDuration);

    // F08: Belirli bir sürecin canlı verilerini çekmek için eklendi.
    ProcessInfo? CaptureSingleProcess(int pid, TimeSpan sampleDuration, IProcessService processService);
}

