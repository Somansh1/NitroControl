using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Discovery;
using NitroControl.Hardware.Models;
using NitroControl.Hardware.Power;
using NitroControl.Hardware.Sensors;
using NitroControl.Hardware.Capabilities;
using NitroControl.Hardware.Fans;

namespace NitroControl.Hardware;

/// <summary>
/// Production implementation of the hardware backend using WMI and LibreHardwareMonitor.
/// </summary>
public sealed class NitroHardwareBackend : IHardwareBackend
{
    private readonly ISensorProvider _sensorProvider;

    public HardwareIdentity Identity { get; }
    public ISensorProvider Sensors => _sensorProvider;
    public IPowerProvider Power { get; }
    public IFanProvider Fans { get; }
    public ICapabilityProvider Capabilities { get; }

    public NitroHardwareBackend()
        : this(new WmiIdentityProvider(), new LibreHardwareSensorProvider(), new WindowsPowerProvider(), new NitroControl.Hardware.Capabilities.CapabilityMatrix(), new NitroControl.Hardware.Fans.AcerGamingFanProvider())
    {
    }

    public NitroHardwareBackend(IIdentityProvider identityProvider, ISensorProvider sensorProvider, IPowerProvider powerProvider, ICapabilityProvider capabilityProvider, IFanProvider fanProvider)
    {
        // 1. Discover identity once
        Identity = identityProvider.GetIdentity();

        // 2. Capabilities
        Capabilities = capabilityProvider;

        // 3. Initialize power provider
        Power = powerProvider;

        // 4. Initialize fan provider
        Fans = fanProvider;

        // 4. Initialize sensors
        _sensorProvider = sensorProvider;
        _sensorProvider.TryInitialize();
    }

    public SensorSnapshot ReadSensors()
    {
        var rawSnapshot = _sensorProvider.ReadSensors();
        var readings = rawSnapshot.Readings.ToList();

        // 1. Inject WMI CPU Temperature Fallback
        // If LibreHardwareSensorProvider couldn't read CPU Temp, we add it from WMI.
        bool hasCpuTemp = readings.Any(r => r.Category == SensorCategory.CpuTemperature && !r.IsStale && r.Value.HasValue);
        if (!hasCpuTemp)
        {
            if (Fans is AcerGamingFanProvider acerProvider)
            {
                int sysTemp = acerProvider.GetSystemTemperature();
                if (sysTemp > 0 && sysTemp < 150)
                {
                    readings.Add(new SensorReading 
                    { 
                        Category = SensorCategory.CpuTemperature, 
                        Name = "WMI System Temperature",
                        Value = sysTemp,
                        Unit = "°C",
                        Provider = "AcerWMI",
                        Timestamp = DateTimeOffset.Now,
                        SensorId = "wmi/temp/cpu"
                    });
                }
            }
        }
        
        // Inject WMI GPU Temperature Fallback
        bool hasGpuTemp = readings.Any(r => r.Category == SensorCategory.GpuTemperature && !r.IsStale && r.Value.HasValue);
        if (!hasGpuTemp)
        {
            if (Fans is AcerGamingFanProvider acerProvider)
            {
                int gpuTemp = acerProvider.GetGpuTemperature();
                if (gpuTemp > 0 && gpuTemp < 150)
                {
                    readings.Add(new SensorReading 
                    { 
                        Category = SensorCategory.GpuTemperature, 
                        Name = "WMI GPU Core Temperature",
                        Value = gpuTemp,
                        Unit = "°C",
                        Provider = "AcerWMI",
                        Timestamp = DateTimeOffset.Now,
                        SensorId = "wmi/temp/gpu"
                    });
                }
            }
        }

        // 2. Inject True WMI Fan Speeds
        // WMI is more reliable for Fan RPMs on Acers than standard SuperIO chips.
        int cpuRpm = Fans.GetFanSpeed(FanIndex.CPU);
        int gpuRpm = Fans.GetFanSpeed(FanIndex.GPU);

        // Remove any 0 or bogus fan speeds from LHM to prevent conflicts
        readings.RemoveAll(r => r.Category == SensorCategory.FanSpeed);

        readings.Add(new SensorReading 
        { 
            Category = SensorCategory.FanSpeed, 
            Name = "CPU Fan", 
            Value = cpuRpm, 
            Unit = "RPM", 
            Provider = "AcerWMI",
            Timestamp = DateTimeOffset.Now,
            SensorId = "wmi/fan/cpu"
        });

        readings.Add(new SensorReading 
        { 
            Category = SensorCategory.FanSpeed, 
            Name = "GPU Fan", 
            Value = gpuRpm, 
            Unit = "RPM", 
            Provider = "AcerWMI",
            Timestamp = DateTimeOffset.Now,
            SensorId = "wmi/fan/gpu"
        });

        return new SensorSnapshot 
        {
            Timestamp = rawSnapshot.Timestamp,
            Provider = rawSnapshot.Provider,
            Readings = readings
        };
    }

    public void Dispose()
    {
        _sensorProvider.Dispose();
    }
}
