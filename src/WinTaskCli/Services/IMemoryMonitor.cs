using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Describe memory sampling supplied by the monitor implementation.
public interface IMemoryMonitor
{
    // Capture physical RAM totals and top-memory processes.
    MemorySnapshot Capture();
}

