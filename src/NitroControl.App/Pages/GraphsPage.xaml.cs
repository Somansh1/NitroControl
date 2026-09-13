using Microsoft.UI.Xaml.Controls;
using NitroControl_App.ViewModels;

namespace NitroControl_App.Pages;

public sealed partial class GraphsPage : Page
{
    public MainViewModel ViewModel { get; }

    public GraphsPage()
    {
        InitializeComponent();
        ViewModel = App.ViewModel;

        // Set axes programmatically (x:Bind can't coerce List<Axis> to IEnumerable<ICartesianAxis>)
        TempChart.XAxes = ViewModel.TempXAxes;
        TempChart.YAxes = ViewModel.TempYAxes;
        FanChart.XAxes = ViewModel.FanXAxes;
        FanChart.YAxes = ViewModel.FanYAxes;
        
        // Detect user interactions to pause auto-scrolling
        TempChart.PointerPressed += TempChart_UserInteraction;
        TempChart.PointerWheelChanged += TempChart_UserInteraction;
        FanChart.PointerPressed += FanChart_UserInteraction;
        FanChart.PointerWheelChanged += FanChart_UserInteraction;
    }

    private void TempChart_UserInteraction(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (ViewModel.IsAutoScrollTempEnabled)
        {
            ViewModel.IsAutoScrollTempEnabled = false;
        }
    }

    private void FanChart_UserInteraction(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (ViewModel.IsAutoScrollFanEnabled)
        {
            ViewModel.IsAutoScrollFanEnabled = false;
        }
    }

    public Microsoft.UI.Xaml.Visibility ConvertToVisibility(bool isVisible)
    {
        return isVisible ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;
    }
}
