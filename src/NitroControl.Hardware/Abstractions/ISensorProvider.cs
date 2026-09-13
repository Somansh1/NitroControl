using NitroControl.Hardware.Models;

namespace NitroControl.Hardware.Abstractions;

/// <summary>
/// Pluggable sensor data provider. Implementations wrap LibreHardwareMonitor,
/// Acer WMI, or mock data sources.
/// </summary>
public interface ISensorProvider : IDisposable
{
    /// <summary>Provider name for logging (e.g. "LibreHardwareMonitor", "AcerWMI").</summary>
    string ProviderName { get; }

    /// <summary>Initialize the provider. Returns false if the provider is unavailable.</summary>
    bool TryInitialize();

    /// <summary>Collect a snapshot of all available sensors.</summary>
    SensorSnapshot ReadSensors();
}
