using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using NitroControl.Core.Monitoring;
using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Models;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using SkiaSharp;
using System.Collections.Generic;

namespace NitroControl_App.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly HardwareMonitor _monitor;
    private readonly DispatcherQueue _dispatcherQueue;
    private readonly ThermalPolicyEngine _thermalEngine;

    [ObservableProperty]
    private string _modelName = "Loading...";

    [ObservableProperty]
    private string _cpuName = "";

    [ObservableProperty]
    private string _gpuName = "";

    [ObservableProperty]
    private string _errorMessage = "";

    [ObservableProperty]
    private WindowsPowerPlan _activePowerPlan = WindowsPowerPlan.Unknown;

    [ObservableProperty]
    private FanMode _activeFanMode = FanMode.Auto;

    public FanCurve CpuCurve => _thermalEngine.CpuCurve;
    public FanCurve GpuCurve => _thermalEngine.GpuCurve;

    public ObservableCollection<SensorReadingViewModel> Sensors { get; } = new();

    // Charting Properties
    public ObservableCollection<ISeries> TemperatureSeries { get; set; }
    public ObservableCollection<ISeries> FanSpeedSeries { get; set; }
    
    private readonly ObservableCollection<ObservablePoint> _cpuTempValues = new();
    private readonly ObservableCollection<ObservablePoint> _gpuTempValues = new();
    private readonly ObservableCollection<ObservablePoint> _cpuFanSpeedValues = new();
    private readonly ObservableCollection<ObservablePoint> _gpuFanSpeedValues = new();

    // Max-hold tracking
    private readonly ObservableCollection<ObservablePoint> _cpuTempMaxValues = new();
    private readonly ObservableCollection<ObservablePoint> _gpuTempMaxValues = new();
    private readonly ObservableCollection<ObservablePoint> _cpuFanMaxValues = new();
    private readonly ObservableCollection<ObservablePoint> _gpuFanMaxValues = new();
    private double _cpuTempMax = 0;
    private double _gpuTempMax = 0;
    private double _cpuFanMax = 0;
    private double _gpuFanMax = 0;

    // Axis configuration
    public List<Axis> TempXAxes { get; set; }
    public List<Axis> TempYAxes { get; set; }
    public List<Axis> FanXAxes { get; set; }
    public List<Axis> FanYAxes { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsResumeTempVisible))]
    private bool _isAutoScrollTempEnabled = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsResumeFanVisible))]
    private bool _isAutoScrollFanEnabled = true;

    public bool IsResumeTempVisible => !IsAutoScrollTempEnabled;
    public bool IsResumeFanVisible => !IsAutoScrollFanEnabled;

    [RelayCommand]
    private void ResumeAutoScrollTemp()
    {
        IsAutoScrollTempEnabled = true;
        if (_timeIndex > 60)
        {
            TempXAxes[0].MinLimit = _timeIndex - 60;
            TempXAxes[0].MaxLimit = _timeIndex;
        }
    }

    [RelayCommand]
    private void ResumeAutoScrollFan()
    {
        IsAutoScrollFanEnabled = true;
        if (_timeIndex > 60)
        {
            FanXAxes[0].MinLimit = _timeIndex - 60;
            FanXAxes[0].MaxLimit = _timeIndex;
        }
    }

    private int _timeIndex = 0;

    public MainViewModel(HardwareMonitor monitor)
    {
        _monitor = monitor;
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        _thermalEngine = new ThermalPolicyEngine(monitor);

        UpdateIdentity(_monitor.Identity);
        
        // Setup Charts with max-hold dashed lines
        var dashEffect = new DashEffect(new float[] { 6, 4 });

        TemperatureSeries = new ObservableCollection<ISeries>
        {
            new LineSeries<ObservablePoint> { Values = _cpuTempValues, Name = "CPU Temp", GeometrySize = 0, Fill = null, Stroke = new SolidColorPaint(SKColors.IndianRed) { StrokeThickness = 2 } },
            new LineSeries<ObservablePoint> { Values = _gpuTempValues, Name = "GPU Temp", GeometrySize = 0, Fill = null, Stroke = new SolidColorPaint(SKColors.MediumPurple) { StrokeThickness = 2 } },
            new LineSeries<ObservablePoint> { Values = _cpuTempMaxValues, Name = "CPU Max", GeometrySize = 0, Fill = null, Stroke = new SolidColorPaint(SKColors.IndianRed) { StrokeThickness = 1, PathEffect = dashEffect } },
            new LineSeries<ObservablePoint> { Values = _gpuTempMaxValues, Name = "GPU Max", GeometrySize = 0, Fill = null, Stroke = new SolidColorPaint(SKColors.MediumPurple) { StrokeThickness = 1, PathEffect = dashEffect } }
        };

        FanSpeedSeries = new ObservableCollection<ISeries>
        {
            new LineSeries<ObservablePoint> { Values = _cpuFanSpeedValues, Name = "CPU Fan", GeometrySize = 0, Fill = null, Stroke = new SolidColorPaint(SKColors.LightBlue) { StrokeThickness = 2 } },
            new LineSeries<ObservablePoint> { Values = _gpuFanSpeedValues, Name = "GPU Fan", GeometrySize = 0, Fill = null, Stroke = new SolidColorPaint(SKColors.LightGreen) { StrokeThickness = 2 } },
            new LineSeries<ObservablePoint> { Values = _cpuFanMaxValues, Name = "CPU Fan Max", GeometrySize = 0, Fill = null, Stroke = new SolidColorPaint(SKColors.LightBlue) { StrokeThickness = 1, PathEffect = dashEffect } },
            new LineSeries<ObservablePoint> { Values = _gpuFanMaxValues, Name = "GPU Fan Max", GeometrySize = 0, Fill = null, Stroke = new SolidColorPaint(SKColors.LightGreen) { StrokeThickness = 1, PathEffect = dashEffect } }
        };

        // Setup axes with sliding window
        TempXAxes = new List<Axis> { new Axis { Name = "Time (s)", MinLimit = 0, MaxLimit = 60, Labeler = value => $"{value - _timeIndex}s" } };
        TempYAxes = new List<Axis> { new Axis { Name = "°C", MinLimit = 0, MaxLimit = 110 } };
        FanXAxes = new List<Axis> { new Axis { Name = "Time (s)", MinLimit = 0, MaxLimit = 60, Labeler = value => $"{value - _timeIndex}s" } };
        FanYAxes = new List<Axis> { new Axis { Name = "RPM", MinLimit = 0 } };
        
        ActivePowerPlan = _monitor.Backend.Power.GetActivePlan();

        _monitor.SensorsUpdated += Monitor_SensorsUpdated;
        _monitor.ErrorOccurred += Monitor_ErrorOccurred;
    }

    [RelayCommand]
    private void SetPowerPlan(string planName)
    {
        if (Enum.TryParse<WindowsPowerPlan>(planName, out var plan))
        {
            if (_monitor.Backend.Power.SetActivePlan(plan))
            {
                ActivePowerPlan = plan;
                
                // Adjust Fan Policies based on the power plan
                if (plan == WindowsPowerPlan.PowerSaver)
                {
                    // Eco Mode: Lowest RPMs, let temp go to >80
                    ApplyThermalPolicy(new List<FanCurveNode> { new(40, 20), new(75, 30), new(85, 50), new(95, 80) });
                }
                else if (plan == WindowsPowerPlan.Balanced)
                {
                    // Balanced: ~3k-4k RPM (approx 40-50%) until 80-85
                    ApplyThermalPolicy(new List<FanCurveNode> { new(40, 30), new(70, 45), new(80, 50), new(90, 80) });
                }
                else if (plan == WindowsPowerPlan.HighPerformance || plan == WindowsPowerPlan.Acer)
                {
                    // Turbo: Max performance, keep temps ~85 (Aggressive curve)
                    ApplyThermalPolicy(new List<FanCurveNode> { new(40, 40), new(60, 60), new(75, 80), new(85, 100) });
                }
            }
        }
    }

    private void ApplyThermalPolicy(List<FanCurveNode> curveNodes)
    {
        _thermalEngine.CpuCurve.Nodes.Clear();
        _thermalEngine.GpuCurve.Nodes.Clear();
        foreach (var node in curveNodes)
        {
            _thermalEngine.CpuCurve.Nodes.Add(new FanCurveNode(node.Temperature, node.SpeedPercent));
            _thermalEngine.GpuCurve.Nodes.Add(new FanCurveNode(node.Temperature, node.SpeedPercent));
        }
        
        SetFanMode("Custom");
    }

    [RelayCommand]
    private void SetFanMode(string modeName)
    {
        if (Enum.TryParse<FanMode>(modeName, out var mode))
        {
            _monitor.Backend.Fans.SetFanMode(FanIndex.CPU, mode);
            _monitor.Backend.Fans.SetFanMode(FanIndex.GPU, mode);
            ActiveFanMode = mode;

            if (mode == FanMode.Custom)
            {
                _thermalEngine.Start();
            }
            else
            {
                _thermalEngine.Stop();
            }
        }
    }

    public bool IsPowerSaver => ActivePowerPlan == WindowsPowerPlan.PowerSaver;
    public bool IsBalanced => ActivePowerPlan == WindowsPowerPlan.Balanced;
    public bool IsHighPerformance => ActivePowerPlan == WindowsPowerPlan.HighPerformance || ActivePowerPlan == WindowsPowerPlan.Acer;

    partial void OnActivePowerPlanChanged(WindowsPowerPlan value)
    {
        OnPropertyChanged(nameof(IsPowerSaver));
        OnPropertyChanged(nameof(IsBalanced));
        OnPropertyChanged(nameof(IsHighPerformance));
    }

    public bool IsFanModeAuto => ActiveFanMode == FanMode.Auto;
    public bool IsFanModeMax => ActiveFanMode == FanMode.Max;
    public bool IsFanModeCustom => ActiveFanMode == FanMode.Custom;
    public bool IsFanModeNotCustom => ActiveFanMode != FanMode.Custom;
    public double FanCurveOpacity => IsFanModeCustom ? 1.0 : 0.4;

    partial void OnActiveFanModeChanged(FanMode value)
    {
        OnPropertyChanged(nameof(IsFanModeAuto));
        OnPropertyChanged(nameof(IsFanModeMax));
        OnPropertyChanged(nameof(IsFanModeCustom));
        OnPropertyChanged(nameof(IsFanModeNotCustom));
        OnPropertyChanged(nameof(FanCurveOpacity));
    }

    private void UpdateIdentity(HardwareIdentity identity)
    {
        ModelName = $"{identity.Manufacturer} {identity.Model}";
        CpuName = identity.CpuName;
        GpuName = identity.GpuName;
    }

    private void Monitor_ErrorOccurred(object? sender, Exception e)
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            ErrorMessage = $"Hardware Error: {e.Message}";
        });
    }

    private void Monitor_SensorsUpdated(object? sender, SensorSnapshot e)
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            ErrorMessage = e.HasErrors ? "Some sensors reported errors." : "";

            ActivePowerPlan = _monitor.Backend.Power.GetActivePlan();
            _timeIndex++;

            float cpuTemp = 0;
            float gpuTemp = 0;
            float cpuFan = 0;
            float gpuFan = 0;

            // Useful categories for the Metrics page
            var usefulCategories = new HashSet<SensorCategory>
            {
                SensorCategory.CpuTemperature, SensorCategory.CpuPower, SensorCategory.CpuClock,
                SensorCategory.GpuTemperature, SensorCategory.GpuPower, SensorCategory.GpuClock,
                SensorCategory.FanSpeed, SensorCategory.BatteryCharge, SensorCategory.BatteryDischargeRate,
                SensorCategory.Memory
            };

            var allowedSensorNames = new[] { "Package", "Core #1", "Core (average)", "Core", "Total", "Charge", "Discharge", "Memory Used", "CPU", "GPU", "Tctl/Tdie" };

            foreach (var reading in e.Readings)
            {
                var existing = Sensors.FirstOrDefault(s => s.SensorId == reading.SensorId);
                if (existing != null)
                {
                    existing.Update(reading);
                }
                else
                {
                    if (reading.Value.HasValue && !float.IsNaN(reading.Value.Value) && usefulCategories.Contains(reading.Category))
                    {
                        // Filter out per-core clutter
                        bool isAllowed = false;
                        foreach (var name in allowedSensorNames)
                        {
                            if (reading.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
                            {
                                isAllowed = true;
                                break;
                            }
                        }

                        // Specifically exclude individual core threads unless it's Core #1 or average
                        if (reading.Category == SensorCategory.CpuClock || reading.Category == SensorCategory.CpuTemperature || reading.Category == SensorCategory.CpuPower)
                        {
                            if (reading.Name.Contains("Core #") && !reading.Name.Contains("Core #1", StringComparison.OrdinalIgnoreCase))
                            {
                                isAllowed = false; // block Core #2, Core #3, etc.
                            }
                        }

                        if (isAllowed)
                        {
                            Sensors.Add(new SensorReadingViewModel(reading));
                        }
                    }
                }
            }

            // Extract values for charting
            var cpuTemps = e.Readings.Where(r => r.Category == SensorCategory.CpuTemperature && r.Value.HasValue).ToList();
            if (cpuTemps.Any())
            {
                var package = cpuTemps.FirstOrDefault(r => r.Name.Contains("Package", StringComparison.OrdinalIgnoreCase)) ??
                              cpuTemps.FirstOrDefault(r => r.Name.Contains("Core Max", StringComparison.OrdinalIgnoreCase)) ??
                              cpuTemps.FirstOrDefault(r => r.Name.Contains("Tctl", StringComparison.OrdinalIgnoreCase)) ??
                              cpuTemps.OrderByDescending(r => r.Value.Value).FirstOrDefault(r => r.Name.Contains("Core", StringComparison.OrdinalIgnoreCase));
                
                cpuTemp = package != null ? package.Value.Value : cpuTemps.Max(r => r.Value.Value);
            }

            var gpuTemps = e.Readings.Where(r => r.Category == SensorCategory.GpuTemperature && r.Value.HasValue).ToList();
            if (gpuTemps.Any())
            {
                var core = gpuTemps.FirstOrDefault(r => r.Name.Contains("Core", StringComparison.OrdinalIgnoreCase)) ??
                           gpuTemps.OrderByDescending(r => r.Value.Value).FirstOrDefault();
                           
                gpuTemp = core != null ? core.Value.Value : gpuTemps.Max(r => r.Value.Value);
            }

            var fanSpeeds = e.Readings.Where(r => r.Category == SensorCategory.FanSpeed && r.Value.HasValue).ToList();
            if (fanSpeeds.Any())
            {
                var cpuF = fanSpeeds.FirstOrDefault(r => r.Name.Contains("CPU", StringComparison.OrdinalIgnoreCase) || r.Name.Contains("#1"));
                var gpuF = fanSpeeds.FirstOrDefault(r => r.Name.Contains("GPU", StringComparison.OrdinalIgnoreCase) || r.Name.Contains("#2"));
                if (cpuF != null) cpuFan = cpuF.Value.Value;
                if (gpuF != null) gpuFan = gpuF.Value.Value;
            }

            // Update Charts (Always add a point to keep series in sync, even if 0)
            _cpuTempValues.Add(new ObservablePoint(_timeIndex, cpuTemp));
            _gpuTempValues.Add(new ObservablePoint(_timeIndex, gpuTemp));
            _cpuFanSpeedValues.Add(new ObservablePoint(_timeIndex, cpuFan));
            _gpuFanSpeedValues.Add(new ObservablePoint(_timeIndex, gpuFan));

            // Update max-hold tracking
            if (cpuTemp > _cpuTempMax) _cpuTempMax = cpuTemp;
            if (gpuTemp > _gpuTempMax) _gpuTempMax = gpuTemp;
            if (cpuFan > _cpuFanMax) _cpuFanMax = cpuFan;
            if (gpuFan > _gpuFanMax) _gpuFanMax = gpuFan;

            // Max-hold lines: just keep 2 points spanning the visible window
            _cpuTempMaxValues.Clear();
            _cpuTempMaxValues.Add(new ObservablePoint(0, _cpuTempMax));
            _cpuTempMaxValues.Add(new ObservablePoint(_timeIndex, _cpuTempMax));
            _gpuTempMaxValues.Clear();
            _gpuTempMaxValues.Add(new ObservablePoint(0, _gpuTempMax));
            _gpuTempMaxValues.Add(new ObservablePoint(_timeIndex, _gpuTempMax));
            _cpuFanMaxValues.Clear();
            _cpuFanMaxValues.Add(new ObservablePoint(0, _cpuFanMax));
            _cpuFanMaxValues.Add(new ObservablePoint(_timeIndex, _cpuFanMax));
            _gpuFanMaxValues.Clear();
            _gpuFanMaxValues.Add(new ObservablePoint(0, _gpuFanMax));
            _gpuFanMaxValues.Add(new ObservablePoint(_timeIndex, _gpuFanMax));

            // Slide the visible X-axis window (last 60 seconds visible, older data scrollable)
            if (_timeIndex > 60)
            {
                if (IsAutoScrollTempEnabled)
                {
                    TempXAxes[0].MinLimit = _timeIndex - 60;
                    TempXAxes[0].MaxLimit = _timeIndex;
                }
                
                if (IsAutoScrollFanEnabled)
                {
                    FanXAxes[0].MinLimit = _timeIndex - 60;
                    FanXAxes[0].MaxLimit = _timeIndex;
                }
            }
        });
    }

    public void Dispose()
    {
        _thermalEngine.Dispose();
        _monitor.SensorsUpdated -= Monitor_SensorsUpdated;
        _monitor.ErrorOccurred -= Monitor_ErrorOccurred;
    }
}

public partial class SensorReadingViewModel : ObservableObject
{
    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private string _valueDisplay = "";

    [ObservableProperty]
    private bool _isStale;

    public string SensorId { get; }
    public SensorCategory Category { get; }
    
    public string CategoryDisplay => Category switch
    {
        SensorCategory.CpuTemperature or SensorCategory.GpuTemperature => "Temperatures",
        SensorCategory.CpuPower or SensorCategory.GpuPower => "Power",
        SensorCategory.CpuClock or SensorCategory.GpuClock => "Clocks",
        SensorCategory.FanSpeed => "Fans",
        SensorCategory.BatteryCharge or SensorCategory.BatteryDischargeRate => "Battery",
        SensorCategory.Memory => "Memory",
        _ => "Other"
    };

    public SensorReadingViewModel(SensorReading reading)
    {
        SensorId = reading.SensorId;
        Category = reading.Category;
        _name = CleanName(reading.Name, reading.Category);
        Update(reading);
    }

    public void Update(SensorReading reading)
    {
        Name = CleanName(reading.Name, reading.Category);
        IsStale = reading.IsStale;

        if (reading.Error != null)
        {
            ValueDisplay = "Error";
        }
        else if (reading.IsStale)
        {
            ValueDisplay = "--";
        }
        else
        {
            ValueDisplay = $"{reading.Value:F1} {reading.Unit}";
        }
    }

    /// <summary>
    /// Strips the long hardware name prefix. 
    /// "NVIDIA GeForce RTX 3070 Ti Laptop GPU \u2014 GPU Power" -> "GPU Power"
    /// "12th Gen Intel Core i7-12650H \u2014 Core #3" -> "CPU Core #3"
    /// </summary>
    private static string CleanName(string rawName, SensorCategory category)
    {
        // Split on the " \u2014 " separator used by LibreHardwareMonitor
        var parts = rawName.Split(" \u2014 ", 2, StringSplitOptions.TrimEntries);
        string sensorName = parts.Length > 1 ? parts[1] : rawName;

        // Add a prefix for clarity based on category
        string prefix = category switch
        {
            SensorCategory.CpuTemperature or SensorCategory.CpuPower or SensorCategory.CpuClock => "CPU ",
            SensorCategory.GpuTemperature or SensorCategory.GpuPower or SensorCategory.GpuClock => "GPU ",
            _ => ""
        };

        // Avoid double-prefixing (e.g., "CPU CPU Total")
        if (sensorName.StartsWith("CPU", StringComparison.OrdinalIgnoreCase) ||
            sensorName.StartsWith("GPU", StringComparison.OrdinalIgnoreCase))
        {
            return sensorName;
        }

        return prefix + sensorName;
    }
}
