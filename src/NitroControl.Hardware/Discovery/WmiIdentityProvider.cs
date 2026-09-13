using System.Management;
using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Models;

namespace NitroControl.Hardware.Discovery;

/// <summary>
/// Read-only WMI-based hardware identity collection.
/// No writes, no state changes — safe for M0/M1.
/// </summary>
public sealed class WmiIdentityProvider : IIdentityProvider
{
    public HardwareIdentity GetIdentity()
    {
        var system = QueryFirst("SELECT Manufacturer, Model, SystemFamily, SystemSKUNumber, TotalPhysicalMemory FROM Win32_ComputerSystem");
        var board = QueryFirst("SELECT Manufacturer, Product, Version FROM Win32_BaseBoard");
        var bios = QueryFirst("SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate FROM Win32_BIOS");
        var cpu = QueryFirst("SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor");
        var os = QueryFirst("SELECT Caption, BuildNumber FROM Win32_OperatingSystem");
        var battery = QueryFirst("SELECT Name FROM Win32_Battery");

        // Get discrete GPU (skip integrated)
        string gpuName = "Unknown";
        string gpuDriver = "";
        using var gpuSearcher = new ManagementObjectSearcher("SELECT Name, DriverVersion FROM Win32_VideoController");
        foreach (ManagementObject gpu in gpuSearcher.Get())
        {
            var name = gpu["Name"]?.ToString() ?? "";
            if (name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
            {
                gpuName = name;
                gpuDriver = gpu["DriverVersion"]?.ToString() ?? "";
                break;
            }
            // Fallback to first GPU if no discrete found
            if (gpuName == "Unknown")
            {
                gpuName = name;
                gpuDriver = gpu["DriverVersion"]?.ToString() ?? "";
            }
        }

        return new HardwareIdentity
        {
            Manufacturer = GetString(system, "Manufacturer"),
            Model = GetString(system, "Model"),
            SystemFamily = GetString(system, "SystemFamily"),
            Sku = GetString(system, "SystemSKUNumber"),
            TotalMemoryBytes = system?["TotalPhysicalMemory"] is ulong mem ? (long)mem : 0,
            BoardManufacturer = GetString(board, "Manufacturer"),
            BoardProduct = GetString(board, "Product"),
            BoardVersion = GetString(board, "Version"),
            BiosManufacturer = GetString(bios, "Manufacturer"),
            BiosVersion = GetString(bios, "SMBIOSBIOSVersion"),
            BiosDate = bios?["ReleaseDate"]?.ToString() ?? "",
            CpuName = GetString(cpu, "Name"),
            CpuCores = cpu?["NumberOfCores"] is uint cores ? (int)cores : 0,
            CpuThreads = cpu?["NumberOfLogicalProcessors"] is uint threads ? (int)threads : 0,
            GpuName = gpuName,
            GpuDriverVersion = gpuDriver,
            OsCaption = GetString(os, "Caption"),
            OsBuild = GetString(os, "BuildNumber"),
            BatteryName = GetString(battery, "Name"),
            CollectedAt = DateTimeOffset.Now
        };
    }

    private static ManagementObject? QueryFirst(string wql)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(wql);
            foreach (ManagementObject obj in searcher.Get())
                return obj;
        }
        catch
        {
            // WMI query failed — return null, caller handles missing data
        }
        return null;
    }

    private static string GetString(ManagementObject? obj, string property)
    {
        try
        {
            return obj?[property]?.ToString()?.Trim() ?? "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }
}
