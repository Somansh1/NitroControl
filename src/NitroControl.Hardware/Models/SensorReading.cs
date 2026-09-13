namespace NitroControl.Hardware.Models;

/// <summary>
/// A single sensor reading with metadata for staleness detection.
/// </summary>
public sealed record SensorReading
{
    public string SensorId { get; init; } = "";
    public string Name { get; init; } = "";
    public SensorCategory Category { get; init; }
    public float? Value { get; init; }
    public string Unit { get; init; } = "";
    public string Provider { get; init; } = "";
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public bool IsStale { get; init; }
    public string? Error { get; init; }

    /// <summary>
    /// Returns true if the reading is valid (has a value, is not stale, has no error).
    /// </summary>
    public bool IsValid => Value.HasValue && !IsStale && Error is null;
}

public enum SensorCategory
{
    CpuTemperature,
    CpuPower,
    CpuLoad,
    CpuClock,
    GpuTemperature,
    GpuPower,
    GpuLoad,
    GpuClock,
    FanSpeed,
    BatteryCharge,
    BatteryDischargeRate,
    Memory,
    Other
}
