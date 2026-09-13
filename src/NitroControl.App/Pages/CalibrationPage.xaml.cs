using Microsoft.UI.Xaml.Controls;
using NitroControl_App.ViewModels;

namespace NitroControl_App.Pages;

public sealed partial class CalibrationPage : Page
{
    public StressTestViewModel ViewModel { get; }

    public CalibrationPage()
    {
        InitializeComponent();
        ViewModel = App.StressTestViewModel;
    }
}
