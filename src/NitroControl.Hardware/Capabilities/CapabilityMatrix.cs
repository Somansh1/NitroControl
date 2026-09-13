using System;
using System.Collections.Generic;
using NitroControl.Hardware.Models;

namespace NitroControl.Hardware.Capabilities;

public interface ICapabilityProvider
{
    DeviceCapabilities GetCapabilities(HardwareIdentity identity);
}

public class CapabilityMatrix : ICapabilityProvider
{
    private static readonly Dictionary<string, DeviceCapabilities> _capabilities = new(StringComparer.OrdinalIgnoreCase)
    {
        {
            "Nitro AN515-58", new DeviceCapabilities
            {
                CanSetFanCurve = true,
                CanSetBatteryChargeLimit = false, // To be investigated later
                CanSetPowerLimits = false // To be investigated later
            }
        }
    };

    public DeviceCapabilities GetCapabilities(HardwareIdentity identity)
    {
        if (identity.Model != null && _capabilities.TryGetValue(identity.Model, out var capabilities))
        {
            return capabilities;
        }

        // Default capabilities for unknown models
        return new DeviceCapabilities
        {
            CanSetFanCurve = false,
            CanSetBatteryChargeLimit = false,
            CanSetPowerLimits = false
        };
    }
}
