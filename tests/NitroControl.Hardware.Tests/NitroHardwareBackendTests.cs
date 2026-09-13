using NitroControl.Hardware;
using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Models;
using NitroControl.Hardware.Capabilities;
using NitroControl.Hardware.Power;
using NitroControl.Hardware.Fans;
using NitroControl.Hardware.Sensors;
using Xunit;

namespace NitroControl.Hardware.Tests;

public class NitroHardwareBackendTests
{
    private class MockIdentityProvider : IIdentityProvider
    {
        public HardwareIdentity GetIdentity() => new() { Model = "MockModel" };
    }

    private class MockSensorProvider : ISensorProvider
    {
        public string ProviderName => "Mock";
        public bool IsInitialized { get; private set; }

        public void Dispose() { }

        public SensorSnapshot ReadSensors()
        {
            return new SensorSnapshot
            {
                Provider = ProviderName,
                Readings = [
                    new SensorReading { SensorId = "1", Category = SensorCategory.CpuTemperature, Value = 45, IsStale = false },
                    new SensorReading { SensorId = "2", Category = SensorCategory.GpuTemperature, Value = null, IsStale = true } // Missing sensor
                ]
            };
        }

        public bool TryInitialize()
        {
            IsInitialized = true;
            return true;
        }
    }

    private class MockPowerProvider : IPowerProvider
    {
        public WindowsPowerPlan GetActivePlan() => WindowsPowerPlan.Balanced;
        public bool SetActivePlan(WindowsPowerPlan plan) => true;
    }

    private class MockCapabilityProvider : ICapabilityProvider
    {
        public DeviceCapabilities GetCapabilities(HardwareIdentity identity) => new();
    }

    private class MockFanProvider : IFanProvider
    {
        public void SetFanMode(FanIndex fan, FanMode mode) { }
        public void SetFanSpeed(FanIndex fan, int percentage) { }
        public int GetFanSpeed(FanIndex fan) => 3000;
    }

    [Fact]
    public void InitializesAndExposesIdentity()
    {
        using var backend = new NitroHardwareBackend(new MockIdentityProvider(), new MockSensorProvider(), new MockPowerProvider(), new MockCapabilityProvider(), new MockFanProvider());

        Assert.Equal("MockModel", backend.Identity.Model);
    }

    [Fact]
    public void ReadsSensorsAndIdentifiesStale()
    {
        var sensorProvider = new MockSensorProvider();
        using var backend = new NitroHardwareBackend(new MockIdentityProvider(), sensorProvider, new MockPowerProvider(), new MockCapabilityProvider(), new MockFanProvider());

        var snapshot = backend.ReadSensors();

        Assert.True(sensorProvider.IsInitialized);
        // The mock's 2 readings, plus the CPU and GPU fan readings ReadSensors always adds.
        Assert.Equal(4, snapshot.Readings.Count);
        Assert.Equal(3000, snapshot.GetReading("wmi/fan/cpu")?.Value);
        Assert.Equal(3000, snapshot.GetReading("wmi/fan/gpu")?.Value);
        
        var validReading = snapshot.GetReading("1");
        Assert.NotNull(validReading);
        Assert.True(validReading.IsValid);
        Assert.Equal(45, validReading.Value);

        var staleReading = snapshot.GetReading("2");
        Assert.NotNull(staleReading);
        Assert.False(staleReading.IsValid);
        Assert.True(staleReading.IsStale);
        Assert.Null(staleReading.Value);

        Assert.Equal(1, snapshot.StaleCount);
    }
}
