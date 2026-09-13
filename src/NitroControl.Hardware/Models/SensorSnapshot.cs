namespace NitroControl.Hardware.Models;

/// <summary>
/// A snapshot of all sensor readings at a point in time.
/// </summary>
public sealed class SensorSnapshot
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyList<SensorReading> Readings { get; init; } = [];
    public string Provider { get; init; } = "";
    public bool HasErrors => Readings.Any(r => r.Error is not null);
    public int StaleCount => Readings.Count(r => r.IsStale);

    public SensorReading? GetReading(string sensorId) =>
        Readings.FirstOrDefault(r => r.SensorId == sensorId);

    public IEnumerable<SensorReading> GetByCategory(SensorCategory category) =>
        Readings.Where(r => r.Category == category);
}
