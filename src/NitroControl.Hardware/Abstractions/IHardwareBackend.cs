using System;
using NitroControl.Hardware.Capabilities;
using NitroControl.Hardware.Fans;
using NitroControl.Hardware.Models;

namespace NitroControl.Hardware.Abstractions;

/// <summary>
/// Hardware abstraction facade that unifies sensors, power, and capability management.
/// </summary>
public interface IHardwareBackend : IDisposable
{
    /// <summary>
    /// Gets the hardware identity (e.g. Model, CPU, GPU).
    /// </summary>
    HardwareIdentity Identity { get; }

    /// <summary>
    /// Gets the sensor provider for hardware telemetry.
    /// </summary>
    ISensorProvider Sensors { get; }

    /// <summary>
    /// Gets the power provider for managing power plans.
    /// </summary>
    IPowerProvider Power { get; }

    /// <summary>
    /// Gets the fan provider for managing fans.
    /// </summary>
    IFanProvider Fans { get; }

    /// <summary>
    /// Gets the capability provider.
    /// </summary>
    ICapabilityProvider Capabilities { get; }

    /// <summary>
    /// Collects a point-in-time snapshot of all sensors.
    /// </summary>
    SensorSnapshot ReadSensors();
}
