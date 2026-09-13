using LibreHardwareMonitor.Hardware;
using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Models;

namespace NitroControl.Hardware.Sensors;

/// <summary>
/// Sensor provider using LibreHardwareMonitorLib.
/// Requires administrator privileges for CPU/GPU/fan data.
/// Read-only — no hardware writes.
/// </summary>
public sealed class LibreHardwareSensorProvider : ISensorProvider
{
    private Computer? _computer;
    private readonly TimeSpan _staleThreshold = TimeSpan.FromSeconds(5);

    public string ProviderName => "LibreHardwareMonitor";

    public bool TryInitialize()
    {
        try
        {
            _computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
                IsMemoryEnabled = true,
                IsBatteryEnabled = true,
                IsControllerEnabled = false,  // no fan control writes
                IsMotherboardEnabled = true,
                IsStorageEnabled = false,
                IsNetworkEnabled = false
            };
            _computer.Open();
            return true;
        }
        catch
        {
            _computer = null;
            return false;
        }
    }

    public SensorSnapshot ReadSensors()
    {
        if (_computer is null)
        {
            return new SensorSnapshot
            {
                Provider = ProviderName,
                Readings = [new SensorReading { Error = "Provider not initialized" }]
            };
        }

        var readings = new List<SensorReading>();
        var now = DateTimeOffset.Now;

        try
        {
            foreach (var hardware in _computer.Hardware)
            {
                hardware.Update();

                foreach (var subHardware in hardware.SubHardware)
                    subHardware.Update();

                CollectSensors(hardware, readings, now);

                foreach (var sub in hardware.SubHardware)
                    CollectSensors(sub, readings, now);
            }
        }
        catch (Exception ex)
        {
            readings.Add(new SensorReading
            {
                SensorId = "error",
                Name = "Provider Error",
                Error = ex.Message,
                Timestamp = now
            });
        }

        return new SensorSnapshot
        {
            Timestamp = now,
            Provider = ProviderName,
            Readings = readings
        };
    }

    private void CollectSensors(IHardware hardware, List<SensorReading> readings, DateTimeOffset now)
    {
        foreach (var sensor in hardware.Sensors)
        {
            var category = MapCategory(hardware.HardwareType, sensor.SensorType);
            var unit = MapUnit(sensor.SensorType);

            readings.Add(new SensorReading
            {
                SensorId = sensor.Identifier.ToString(),
                Name = $"{hardware.Name} — {sensor.Name}",
                Category = category,
                Value = sensor.Value,
                Unit = unit,
                Provider = ProviderName,
                Timestamp = now,
                IsStale = sensor.Value is null
            });
        }
    }

    private static SensorCategory MapCategory(HardwareType hw, LibreHardwareMonitor.Hardware.SensorType st)
    {
        return hw switch
        {
            HardwareType.Cpu => st switch
            {
                LibreHardwareMonitor.Hardware.SensorType.Temperature => SensorCategory.CpuTemperature,
                LibreHardwareMonitor.Hardware.SensorType.Power => SensorCategory.CpuPower,
                LibreHardwareMonitor.Hardware.SensorType.Load => SensorCategory.CpuLoad,
                LibreHardwareMonitor.Hardware.SensorType.Clock => SensorCategory.CpuClock,
                _ => SensorCategory.Other
            },
            HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel => st switch
            {
                LibreHardwareMonitor.Hardware.SensorType.Temperature => SensorCategory.GpuTemperature,
                LibreHardwareMonitor.Hardware.SensorType.Power => SensorCategory.GpuPower,
                LibreHardwareMonitor.Hardware.SensorType.Load => SensorCategory.GpuLoad,
                LibreHardwareMonitor.Hardware.SensorType.Clock => SensorCategory.GpuClock,
                LibreHardwareMonitor.Hardware.SensorType.Fan => SensorCategory.FanSpeed,
                _ => SensorCategory.Other
            },
            HardwareType.Battery => st switch
            {
                LibreHardwareMonitor.Hardware.SensorType.Level => SensorCategory.BatteryCharge,
                LibreHardwareMonitor.Hardware.SensorType.Power => SensorCategory.BatteryDischargeRate,
                _ => SensorCategory.Other
            },
            HardwareType.Memory => SensorCategory.Memory,
            HardwareType.Motherboard or HardwareType.SuperIO => st switch
            {
                LibreHardwareMonitor.Hardware.SensorType.Fan => SensorCategory.FanSpeed,
                LibreHardwareMonitor.Hardware.SensorType.Temperature => SensorCategory.Other,
                _ => SensorCategory.Other
            },
            _ => SensorCategory.Other
        };
    }

    private static string MapUnit(LibreHardwareMonitor.Hardware.SensorType st) => st switch
    {
        LibreHardwareMonitor.Hardware.SensorType.Temperature => "°C",
        LibreHardwareMonitor.Hardware.SensorType.Power => "W",
        LibreHardwareMonitor.Hardware.SensorType.Load => "%",
        LibreHardwareMonitor.Hardware.SensorType.Fan => "RPM",
        LibreHardwareMonitor.Hardware.SensorType.Voltage => "V",
        LibreHardwareMonitor.Hardware.SensorType.Clock => "MHz",
        LibreHardwareMonitor.Hardware.SensorType.Level => "%",
        LibreHardwareMonitor.Hardware.SensorType.Data => "GB",
        _ => ""
    };

    public void Dispose()
    {
        _computer?.Close();
        _computer = null;
    }
}
