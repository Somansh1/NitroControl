using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Models;

namespace NitroControl.Core.Monitoring;

public sealed class HardwareMonitor : IDisposable
{
    private readonly IHardwareBackend _backend;
    private readonly TimeSpan _interval;
    private readonly CancellationTokenSource _cts = new();
    private Task? _pollingTask;

    public IHardwareBackend Backend => _backend;
    public HardwareIdentity Identity => _backend.Identity;

    public event EventHandler<SensorSnapshot>? SensorsUpdated;
    public event EventHandler<Exception>? ErrorOccurred;

    public HardwareMonitor(IHardwareBackend backend, TimeSpan interval)
    {
        _backend = backend;
        _interval = interval;
    }

    public void Start()
    {
        if (_pollingTask is not null && !_pollingTask.IsCompleted)
            return;

        _pollingTask = Task.Run(PollLoopAsync, _cts.Token);
    }

    public void Stop()
    {
        _cts.Cancel();
    }

    private async Task PollLoopAsync()
    {
        while (!_cts.Token.IsCancellationRequested)
        {
            try
            {
                var snapshot = _backend.ReadSensors();
                SensorsUpdated?.Invoke(this, snapshot);
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, ex);
            }

            try
            {
                await Task.Delay(_interval, _cts.Token);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }

    public void Dispose()
    {
        Stop();
        _cts.Dispose();
        _backend.Dispose();
    }
}
