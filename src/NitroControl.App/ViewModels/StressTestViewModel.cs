using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NitroControl.Core.Monitoring;
using NitroControl.Core.Tuning;
using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Models;

namespace NitroControl_App.ViewModels;

public partial class StressTestViewModel : ObservableObject, IDisposable
{
    private readonly HardwareMonitor _monitor;
    private readonly StressTestService _stressTestService;

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private double _currentCpuTemp;

    [ObservableProperty]
    private double _currentGpuTemp;
    
    [ObservableProperty]
    private int _cpuFanSpeed;

    [ObservableProperty]
    private int _gpuFanSpeed;

    [ObservableProperty]
    private bool _isManualFanControl;

    [ObservableProperty]
    private int _manualFanSpeed = 50; // Default reasonable speed
    
    public ObservableCollection<CalibrationResult> Results { get; } = new();

    private readonly Microsoft.UI.Dispatching.DispatcherQueue _dispatcherQueue;

    public StressTestViewModel(HardwareMonitor monitor)
    {
        _monitor = monitor;
        _dispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        _stressTestService = new StressTestService();
        _stressTestService.StateChanged += OnStressTestStateChanged;
        _monitor.SensorsUpdated += OnSensorsUpdated;
    }

    private void OnStressTestStateChanged(object? sender, StressTestStateChangedEventArgs e)
    {
        _dispatcherQueue?.TryEnqueue(() => 
        {
            IsRunning = e.IsRunning;
        });
    }

    private void OnSensorsUpdated(object? sender, SensorSnapshot e)
    {
        _dispatcherQueue?.TryEnqueue(() => 
        {
            var cpuTemp = e.Readings.FirstOrDefault(r => r.Category == SensorCategory.CpuTemperature);
            if (cpuTemp != null && cpuTemp.Value.HasValue) CurrentCpuTemp = cpuTemp.Value.Value;

            var gpuTemp = e.Readings.FirstOrDefault(r => r.Category == SensorCategory.GpuTemperature);
            if (gpuTemp != null && gpuTemp.Value.HasValue) CurrentGpuTemp = gpuTemp.Value.Value;

            var cpuFan = e.Readings.FirstOrDefault(r => r.Category == SensorCategory.FanSpeed && r.Name.Contains("CPU", StringComparison.OrdinalIgnoreCase));
            if (cpuFan != null && cpuFan.Value.HasValue) CpuFanSpeed = (int)cpuFan.Value.Value;
            
            var gpuFan = e.Readings.FirstOrDefault(r => r.Category == SensorCategory.FanSpeed && r.Name.Contains("GPU", StringComparison.OrdinalIgnoreCase));
            if (gpuFan != null && gpuFan.Value.HasValue) GpuFanSpeed = (int)gpuFan.Value.Value;

            // Safety shutdown
            if (IsRunning && (CurrentCpuTemp > 95 || CurrentGpuTemp > 90))
            {
                StopStressTestCommand.Execute(null);
            }
        });
    }

    [RelayCommand]
    private void StartStressTest()
    {
        if (IsManualFanControl)
        {
            _monitor.Backend.Fans.SetFanMode(FanIndex.CPU, FanMode.Custom);
            _monitor.Backend.Fans.SetFanMode(FanIndex.GPU, FanMode.Custom);
            _monitor.Backend.Fans.SetFanSpeed(FanIndex.CPU, ManualFanSpeed);
            _monitor.Backend.Fans.SetFanSpeed(FanIndex.GPU, ManualFanSpeed);
        }
        _stressTestService.Start();
    }

    [RelayCommand]
    private void StopStressTest()
    {
        _stressTestService.Stop();
        if (IsManualFanControl)
        {
            _monitor.Backend.Fans.SetFanMode(FanIndex.CPU, FanMode.Auto);
            _monitor.Backend.Fans.SetFanMode(FanIndex.GPU, FanMode.Auto);
        }
    }

    [RelayCommand]
    private void RecordResult()
    {
        Results.Add(new CalibrationResult
        {
            Timestamp = DateTime.Now.ToString("HH:mm:ss"),
            FanSpeed = CpuFanSpeed, // Or ManualFanSpeed
            CpuTemperature = CurrentCpuTemp,
            GpuTemperature = CurrentGpuTemp
        });
    }

    partial void OnIsManualFanControlChanged(bool value)
    {
        if (value && IsRunning)
        {
            _monitor.Backend.Fans.SetFanMode(FanIndex.CPU, FanMode.Custom);
            _monitor.Backend.Fans.SetFanMode(FanIndex.GPU, FanMode.Custom);
            _monitor.Backend.Fans.SetFanSpeed(FanIndex.CPU, ManualFanSpeed);
            _monitor.Backend.Fans.SetFanSpeed(FanIndex.GPU, ManualFanSpeed);
        }
        else if (!value)
        {
            _monitor.Backend.Fans.SetFanMode(FanIndex.CPU, FanMode.Auto);
            _monitor.Backend.Fans.SetFanMode(FanIndex.GPU, FanMode.Auto);
        }
    }

    partial void OnManualFanSpeedChanged(int value)
    {
        if (IsManualFanControl && IsRunning)
        {
            _monitor.Backend.Fans.SetFanSpeed(FanIndex.CPU, value);
            _monitor.Backend.Fans.SetFanSpeed(FanIndex.GPU, value);
        }
    }

    public void Dispose()
    {
        _monitor.SensorsUpdated -= OnSensorsUpdated;
        _stressTestService.StateChanged -= OnStressTestStateChanged;
        _stressTestService.Dispose();
        if (IsManualFanControl)
        {
            _monitor.Backend.Fans.SetFanMode(FanIndex.CPU, FanMode.Auto);
            _monitor.Backend.Fans.SetFanMode(FanIndex.GPU, FanMode.Auto);
        }
    }
}

public class CalibrationResult
{
    public string Timestamp { get; set; } = string.Empty;
    public int FanSpeed { get; set; }
    public double CpuTemperature { get; set; }
    public double GpuTemperature { get; set; }
}
