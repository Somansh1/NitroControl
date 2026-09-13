using Microsoft.UI.Xaml;
using NitroControl.Core.Monitoring;
using NitroControl.Hardware;
using NitroControl.Hardware.Models;
using NitroControl_App.Services;
using System;
using System.Linq;

namespace NitroControl_App;

public partial class App : Application
{
    private Window? _window;
    
    // Simple MVP static dependency injection
    public static HardwareMonitor Monitor { get; }
    public static ViewModels.MainViewModel ViewModel { get; }
    public static ViewModels.StressTestViewModel StressTestViewModel { get; }
    public static SettingsService Settings { get; }

    static App()
    {
        Settings = new SettingsService();
        
        // 1-second polling interval for telemetry
        Monitor = new HardwareMonitor(new NitroHardwareBackend(), TimeSpan.FromSeconds(1));
        ViewModel = new ViewModels.MainViewModel(Monitor);
        
        // Load custom fan curves
        var savedConfig = Settings.LoadFanCurves();
        if (savedConfig != null)
        {
            if (savedConfig.CpuFanNodes?.Any() == true)
            {
                ViewModel.CpuCurve.Nodes.Clear();
                foreach (var node in savedConfig.CpuFanNodes) ViewModel.CpuCurve.Nodes.Add(node);
            }
            if (savedConfig.GpuFanNodes?.Any() == true)
            {
                ViewModel.GpuCurve.Nodes.Clear();
                foreach (var node in savedConfig.GpuFanNodes) ViewModel.GpuCurve.Nodes.Add(node);
            }
        }
        
        StressTestViewModel = new ViewModels.StressTestViewModel(Monitor);
    }

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        Monitor.Start();

        _window = new MainWindow();
        
        var cmdArgs = Environment.GetCommandLineArgs();
        if (cmdArgs.Contains("--minimized"))
        {
            _window.Activate();
            _window.AppWindow.Hide();
        }
        else
        {
            _window.Activate();
        }
    }
}
