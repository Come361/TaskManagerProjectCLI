using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Describe CPU sampling supplied by the monitor implementation.
public interface ICpuMonitor
{
    // Capture system and top-process CPU usage over the requested interval.
    CpuSnapshot Capture(TimeSpan sampleDuration);
}

