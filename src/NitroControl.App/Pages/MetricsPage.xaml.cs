using Microsoft.UI.Xaml.Controls;
using NitroControl_App.ViewModels;

namespace NitroControl_App.Pages;

public sealed partial class MetricsPage : Page
{
    public MainViewModel ViewModel { get; }

    public MetricsPage()
    {
        InitializeComponent();
        ViewModel = App.ViewModel;
    }
}
