using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using NitroControl.Hardware.Models;
using NitroControl.Core.Monitoring;

namespace NitroControl_App.Services;

public class SettingsService
{
    private readonly string _configFilePath;

    public SettingsService()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string appFolder = Path.Combine(localAppData, "NitroControl");
        
        if (!Directory.Exists(appFolder))
        {
            Directory.CreateDirectory(appFolder);
        }

        _configFilePath = Path.Combine(appFolder, "config.json");
    }

    public void SaveFanCurves(List<FanCurveNode> cpuNodes, List<FanCurveNode> gpuNodes)
    {
        var config = new AppConfig
        {
            CpuFanNodes = cpuNodes,
            GpuFanNodes = gpuNodes
        };

        string json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configFilePath, json);
    }

    public AppConfig? LoadFanCurves()
    {
        if (!File.Exists(_configFilePath))
        {
            return null;
        }

        try
        {
            string json = File.ReadAllText(_configFilePath);
            return JsonSerializer.Deserialize<AppConfig>(json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load config: {ex.Message}");
            return null;
        }
    }
}

public class AppConfig
{
    public List<FanCurveNode> CpuFanNodes { get; set; } = new();
    public List<FanCurveNode> GpuFanNodes { get; set; } = new();
}
