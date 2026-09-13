namespace NitroControl.Hardware.Models;

public class DeviceCapabilities
{
    public bool CanSetFanCurve { get; init; }
    public bool CanSetBatteryChargeLimit { get; init; }
    public bool CanSetPowerLimits { get; init; }
}
