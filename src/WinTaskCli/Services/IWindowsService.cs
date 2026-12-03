using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Describe the service list and detail queries needed by the Windows services panel.
public interface IWindowsService
{
    // Return current names, display names, and states for Windows services.
    IReadOnlyList<WindowsServiceInfo> GetServices();

    // Filter services by service name or display name, ignoring case.
    IReadOnlyList<WindowsServiceInfo> GetServices(string? nameFilter);

    // Return detailed information for one service, or null when not found.
    WindowsServiceInfo? GetServiceDetails(string serviceName);
}