using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Management;
using System.Runtime.Versioning;
using System.ServiceProcess;
using WinTaskCli.Models;

namespace WinTaskCli.Services;

// Reads Windows services using ServiceController and WMI (Win32_Service) for details.
[SupportedOSPlatform("windows")]
public sealed class WindowsServiceMonitor : IWindowsService
{
    // Returns current names, display names, and states for all accessible Windows services.
    public IReadOnlyList<WindowsServiceInfo> GetServices()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows services are only supported on Windows operating systems.");
        }

        try
        {
            ServiceController[] services = ServiceController.GetServices();
            var result = new List<WindowsServiceInfo>(services.Length);

            foreach (var service in services)
            {
                using (service)
                {
                    try
                    {
                        result.Add(new WindowsServiceInfo(
                            service.ServiceName,
                            service.DisplayName,
                            service.Status.ToString()));
                    }
                    catch (Exception exception) when (IsExpectedServiceException(exception))
                    {
                        // Skip services that exit or deny access during enumeration.
                    }
                }
            }

            return result;
        }
        catch (Win32Exception exception)
        {
            throw new Win32Exception(exception.NativeErrorCode, "Could not read Windows services.");
        }
    }

    // F03: Filter services by service name or display name without case sensitivity.
    public IReadOnlyList<WindowsServiceInfo> GetServices(string? nameFilter)
    {
        var services = GetServices();
        if (string.IsNullOrWhiteSpace(nameFilter))
            return services;

        var trimmed = nameFilter.Trim();
        return services
            .Where(s =>
                s.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                s.DisplayName.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    // F03: Read status, startup type, description, and host PID for a single service.
    public WindowsServiceInfo? GetServiceDetails(string serviceName)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows services are only supported on Windows operating systems.");
        }

        if (string.IsNullOrWhiteSpace(serviceName))
            return null;

        var target = serviceName.Trim();
        string? actualName = null;
        string? displayName = null;
        string? state = null;
        string? startupType = null;

        try
        {
            ServiceController[] services = ServiceController.GetServices();
            foreach (var service in services)
            {
                using (service)
                {
                    try
                    {
                        if (actualName is null &&
                            (service.ServiceName.Equals(target, StringComparison.OrdinalIgnoreCase) ||
                             service.DisplayName.Equals(target, StringComparison.OrdinalIgnoreCase)))
                        {
                            actualName = service.ServiceName;
                            displayName = service.DisplayName;
                            state = service.Status.ToString();

                            try
                            {
                                startupType = service.StartType.ToString();
                            }
                            catch (Exception exception) when (IsExpectedServiceException(exception))
                            {
                                // Keep startup type unavailable if Windows denies access.
                            }
                        }
                    }
                    catch (Exception exception) when (IsExpectedServiceException(exception))
                    {
                        // Skip inaccessible services while searching.
                    }
                }
            }
        }
        catch (Win32Exception exception)
        {
            throw new Win32Exception(exception.NativeErrorCode, "Could not read Windows services.");
        }

        if (actualName is null || displayName is null || state is null)
            return null;

        // Read description, startup type fallback, and host PID from Win32_Service.
        var (description, wmiStartMode, hostPid) = TryReadWmiDetails(actualName);
        startupType ??= wmiStartMode;

        return new WindowsServiceInfo(
            actualName,
            displayName,
            state,
            startupType,
            description,
            hostPid);
    }

    // Query WMI Win32_Service safely; return nulls if WMI fails or denies access.
    private static (string? Description, string? StartMode, int? HostProcessId) TryReadWmiDetails(string serviceName)
    {
        try
        {
            var escapedName = serviceName.Replace("\\", "\\\\").Replace("'", "\\'");
            var query = $"SELECT Description, StartMode, ProcessId FROM Win32_Service WHERE Name = '{escapedName}'";

            using var searcher = new ManagementObjectSearcher(query);
            using var results = searcher.Get();

            foreach (ManagementBaseObject obj in results)
            {
                using (obj)
                {
                    var description = obj["Description"] as string;
                    if (string.IsNullOrWhiteSpace(description))
                        description = null;

                    var startMode = obj["StartMode"] as string;
                    if (string.IsNullOrWhiteSpace(startMode))
                        startMode = null;

                    int? hostPid = null;
                    if (obj["ProcessId"] is uint pid && pid > 0)
                    {
                        hostPid = (int)pid;
                    }

                    return (description, startMode, hostPid);
                }
            }
        }
        catch (Exception)
        {
            // Keep WMI fields unavailable without losing basic service details.
        }

        return (null, null, null);
    }

    // Identify normal permission or state-change failures.
    private static bool IsExpectedServiceException(Exception exception) =>
        exception is InvalidOperationException
            or Win32Exception
            or ArgumentException;
}