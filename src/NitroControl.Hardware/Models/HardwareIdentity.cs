namespace NitroControl.Hardware.Models;

/// <summary>
/// Complete hardware identity snapshot. Immutable record collected at discovery time.
/// </summary>
public sealed record HardwareIdentity
{
    public string Manufacturer { get; init; } = "Unknown";
    public string Model { get; init; } = "Unknown";
    public string SystemFamily { get; init; } = "Unknown";
    public string Sku { get; init; } = "";
    public string BoardManufacturer { get; init; } = "";
    public string BoardProduct { get; init; } = "";
    public string BoardVersion { get; init; } = "";
    public string BiosManufacturer { get; init; } = "";
    public string BiosVersion { get; init; } = "";
    public string BiosDate { get; init; } = "";
    public string CpuName { get; init; } = "Unknown";
    public int CpuCores { get; init; }
    public int CpuThreads { get; init; }
    public string GpuName { get; init; } = "Unknown";
    public string GpuDriverVersion { get; init; } = "";
    public string OsCaption { get; init; } = "";
    public string OsBuild { get; init; } = "";
    public long TotalMemoryBytes { get; init; }
    public string BatteryName { get; init; } = "";
    public DateTimeOffset CollectedAt { get; init; } = DateTimeOffset.UtcNow;
}
