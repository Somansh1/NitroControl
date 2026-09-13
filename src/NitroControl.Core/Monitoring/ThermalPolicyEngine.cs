using System;
using System.Collections.Generic;
using System.Linq;
using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Models;

namespace NitroControl.Core.Monitoring;

public class ThermalPolicyEngine : IDisposable
{
    private readonly HardwareMonitor _monitor;
    private readonly IFanProvider _fanProvider;

    public FanCurve CpuCurve { get; set; } = new();
    public FanCurve GpuCurve { get; set; } = new();

    public bool IsEnabled { get; private set; }

    // State Tracking for CPU
    private readonly Queue<int> _cpuTempHistory = new();
    private DateTime _cpuLastWriteTime = DateTime.MinValue;
    private int _cpuLastAppliedSpeed = -1;
    private DateTime _cpuSpinDownRequestedSince = DateTime.MaxValue;

    // State Tracking for GPU
    private readonly Queue<int> _gpuTempHistory = new();
    private DateTime _gpuLastWriteTime = DateTime.MinValue;
    private int _gpuLastAppliedSpeed = -1;
    private DateTime _gpuSpinDownRequestedSince = DateTime.MaxValue;

    private DateTime _lastValidTelemetry = DateTime.UtcNow;
    private bool _inFallbackMode = false;

    // Policy Constants
    private const int SlidingWindowSize = 3;
    private const int HysteresisSeconds = 3;
    private const int RateLimitSeconds = 2;
    private const int MinSpeedChangeThreshold = 3;

    public ThermalPolicyEngine(HardwareMonitor monitor)
    {
        _monitor = monitor;
        _fanProvider = _monitor.Backend.Fans;
    }

    public void Start()
    {
        if (IsEnabled) return;
        
        _fanProvider.SetFanMode(FanIndex.CPU, FanMode.Custom);
        _fanProvider.SetFanMode(FanIndex.GPU, FanMode.Custom);
        
        _monitor.SensorsUpdated += Monitor_SensorsUpdated;
        _lastValidTelemetry = DateTime.UtcNow;
        IsEnabled = true;
        _inFallbackMode = false;
    }

    public void Stop()
    {
        if (!IsEnabled) return;
        
        _monitor.SensorsUpdated -= Monitor_SensorsUpdated;
        
        _fanProvider.SetFanMode(FanIndex.CPU, FanMode.Auto);
        _fanProvider.SetFanMode(FanIndex.GPU, FanMode.Auto);
        
        IsEnabled = false;
    }

    private void Monitor_SensorsUpdated(object? sender, SensorSnapshot e)
    {
        if (!IsEnabled || _fanProvider == null) return;

        // 1. Telemetry Validation & Fallback
        if (e.HasErrors || e.Readings.Count == 0)
        {
            if ((DateTime.UtcNow - _lastValidTelemetry).TotalSeconds > 3)
            {
                TriggerFallback();
            }
            return;
        }
        
        _lastValidTelemetry = DateTime.UtcNow;
        if (_inFallbackMode)
        {
            // Recover from fallback
            _fanProvider.SetFanMode(FanIndex.CPU, FanMode.Custom);
            _fanProvider.SetFanMode(FanIndex.GPU, FanMode.Custom);
            _inFallbackMode = false;
        }

        // 2. CPU Policy Evaluation
        var cpuTemps = e.Readings.Where(r => r.Category == SensorCategory.CpuTemperature && r.Value.HasValue).ToList();
        if (cpuTemps.Any())
        {
            var package = cpuTemps.FirstOrDefault(r => r.Name.Contains("Package", StringComparison.OrdinalIgnoreCase)) ??
                          cpuTemps.FirstOrDefault(r => r.Name.Contains("Core Max", StringComparison.OrdinalIgnoreCase)) ??
                          cpuTemps.FirstOrDefault(r => r.Name.Contains("Tctl", StringComparison.OrdinalIgnoreCase)) ??
                          cpuTemps.OrderByDescending(r => r.Value.Value).FirstOrDefault(r => r.Name.Contains("Core", StringComparison.OrdinalIgnoreCase));
            
            int maxCpuTemp = (int)(package != null ? package.Value.Value : cpuTemps.Max(r => r.Value.Value));
            EvaluateFan(FanIndex.CPU, maxCpuTemp, CpuCurve, _cpuTempHistory, ref _cpuLastAppliedSpeed, ref _cpuLastWriteTime, ref _cpuSpinDownRequestedSince);
        }

        // 3. GPU Policy Evaluation
        var gpuTemps = e.Readings.Where(r => r.Category == SensorCategory.GpuTemperature && r.Value.HasValue).ToList();
        if (gpuTemps.Any())
        {
            var core = gpuTemps.FirstOrDefault(r => r.Name.Contains("Core", StringComparison.OrdinalIgnoreCase)) ??
                       gpuTemps.OrderByDescending(r => r.Value.Value).FirstOrDefault();
            
            int maxGpuTemp = (int)(core != null ? core.Value.Value : gpuTemps.Max(r => r.Value.Value));
            EvaluateFan(FanIndex.GPU, maxGpuTemp, GpuCurve, _gpuTempHistory, ref _gpuLastAppliedSpeed, ref _gpuLastWriteTime, ref _gpuSpinDownRequestedSince);
        }
    }

    private void EvaluateFan(FanIndex fanIndex, int currentTemp, FanCurve curve, Queue<int> tempHistory, ref int lastAppliedSpeed, ref DateTime lastWriteTime, ref DateTime spinDownRequestedSince)
    {
        // Sliding Window Average
        tempHistory.Enqueue(currentTemp);
        if (tempHistory.Count > SlidingWindowSize) tempHistory.Dequeue();
        int smoothedTemp = (int)tempHistory.Average();

        int targetSpeed = curve.GetInterpolatedSpeed(smoothedTemp);

        // First run initialization
        if (lastAppliedSpeed == -1)
        {
            ApplySpeed(fanIndex, targetSpeed, ref lastAppliedSpeed, ref lastWriteTime, ref spinDownRequestedSince);
            return;
        }

        // Hysteresis Logic
        if (targetSpeed > lastAppliedSpeed)
        {
            // Spin-up: Apply immediately (subject to rate limit)
            spinDownRequestedSince = DateTime.MaxValue;
            if (CanWrite(targetSpeed, lastAppliedSpeed, lastWriteTime))
            {
                ApplySpeed(fanIndex, targetSpeed, ref lastAppliedSpeed, ref lastWriteTime, ref spinDownRequestedSince);
            }
        }
        else if (targetSpeed < lastAppliedSpeed)
        {
            // Spin-down: Require sustained lower target
            if (spinDownRequestedSince == DateTime.MaxValue)
            {
                spinDownRequestedSince = DateTime.UtcNow;
            }
            else if ((DateTime.UtcNow - spinDownRequestedSince).TotalSeconds >= HysteresisSeconds)
            {
                if (CanWrite(targetSpeed, lastAppliedSpeed, lastWriteTime))
                {
                    ApplySpeed(fanIndex, targetSpeed, ref lastAppliedSpeed, ref lastWriteTime, ref spinDownRequestedSince);
                }
            }
        }
        else
        {
            spinDownRequestedSince = DateTime.MaxValue;
        }
    }

    private bool CanWrite(int targetSpeed, int lastAppliedSpeed, DateTime lastWriteTime)
    {
        if ((DateTime.UtcNow - lastWriteTime).TotalSeconds < RateLimitSeconds) return false;
        if (Math.Abs(targetSpeed - lastAppliedSpeed) < MinSpeedChangeThreshold) return false;
        return true;
    }

    private void ApplySpeed(FanIndex fanIndex, int speed, ref int lastAppliedSpeed, ref DateTime lastWriteTime, ref DateTime spinDownRequestedSince)
    {
        _fanProvider.SetFanSpeed(fanIndex, speed);
        lastAppliedSpeed = speed;
        lastWriteTime = DateTime.UtcNow;
        spinDownRequestedSince = DateTime.MaxValue;
    }

    private void TriggerFallback()
    {
        if (_inFallbackMode) return;
        _inFallbackMode = true;
        _fanProvider.SetFanMode(FanIndex.CPU, FanMode.Auto);
        _fanProvider.SetFanMode(FanIndex.GPU, FanMode.Auto);
        System.Diagnostics.Debug.WriteLine("[ThermalPolicyEngine] Telemetry stale. Triggered safe fallback to Auto mode.");
    }

    public void Dispose()
    {
        Stop();
    }
}
