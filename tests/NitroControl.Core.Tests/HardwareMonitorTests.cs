using NitroControl.Core.Monitoring;
using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Capabilities;
using NitroControl.Hardware.Fans;
using NitroControl.Hardware.Models;
using NitroControl.Hardware.Power;
using NitroControl.Hardware.Sensors;
using NitroControl.Hardware.Models;
using Xunit;

namespace NitroControl.Core.Tests;

public class HardwareMonitorTests
{
    private class MockBackend : IHardwareBackend
    {
        public HardwareIdentity Identity { get; } = new();
        public ISensorProvider Sensors { get; } = null!;
        public IPowerProvider Power { get; } = null!;
        public IFanProvider Fans { get; } = null!;
        public ICapabilityProvider Capabilities { get; } = null!;
        
        public bool ThrowError { get; set; }
        public SensorSnapshot SnapshotToReturn { get; set; } = new();

        public void Dispose() { }

        public SensorSnapshot ReadSensors()
        {
            if (ThrowError)
                throw new InvalidOperationException("Provider crashed");
            return SnapshotToReturn;
        }
    }

    [Fact]
    public async Task StartsAndFiresEvents()
    {
        var backend = new MockBackend
        {
            SnapshotToReturn = new SensorSnapshot 
            { 
                Readings = [new SensorReading { Category = SensorCategory.CpuTemperature, Value = 50 }] 
            }
        };

        using var monitor = new HardwareMonitor(backend, TimeSpan.FromMilliseconds(10));
        
        var tcs = new TaskCompletionSource<SensorSnapshot>();
        monitor.SensorsUpdated += (s, e) => tcs.TrySetResult(e);

        monitor.Start();
        
        var result = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));
        
        Assert.NotNull(result);
        Assert.Single(result.Readings);
        Assert.Equal(50, result.Readings[0].Value);
        
        monitor.Stop();
    }

    [Fact]
    public async Task HandlesProviderCrashGracefully()
    {
        var backend = new MockBackend { ThrowError = true };
        using var monitor = new HardwareMonitor(backend, TimeSpan.FromMilliseconds(10));

        var tcs = new TaskCompletionSource<Exception>();
        monitor.ErrorOccurred += (s, e) => tcs.TrySetResult(e);

        monitor.Start();

        var result = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.NotNull(result);
        Assert.Equal("Provider crashed", result.Message);

        monitor.Stop();
    }
}
