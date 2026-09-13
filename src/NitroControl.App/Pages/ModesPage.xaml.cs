using Microsoft.UI.Xaml.Controls;
using NitroControl_App.ViewModels;

namespace NitroControl_App.Pages;

public sealed partial class ModesPage : Page
{
    public MainViewModel ViewModel { get; }

    public ModesPage()
    {
        InitializeComponent();
        ViewModel = App.ViewModel;
    }

    private void FanCurveEditor_CurveChanged(object sender, System.EventArgs e)
    {
        App.Settings.SaveFanCurves(ViewModel.CpuCurve.Nodes, ViewModel.GpuCurve.Nodes);
    }
}
