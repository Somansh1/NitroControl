using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using NitroControl_App.Pages;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace NitroControl_App;

public sealed partial class MainWindow : Window
{
    public ICommand ShowAppCommand { get; }
    public ICommand ExitAppCommand { get; }

    public MainWindow()
    {
        ShowAppCommand = new RelayCommand(ShowApp);
        ExitAppCommand = new RelayCommand(ExitApp);

        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.SetIcon("Assets/AppIcon.ico");
    }

    private void TitleBar_PaneToggleRequested(TitleBar sender, object args)
    {
        NavView.IsPaneOpen = !NavView.IsPaneOpen;
    }

    private void TitleBar_BackRequested(TitleBar sender, object args)
    {
        NavFrame.GoBack();
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem item)
        {
            switch (item.Tag)
            {
                case "modes":
                    NavFrame.Navigate(typeof(ModesPage));
                    break;
                case "graphs":
                    NavFrame.Navigate(typeof(GraphsPage));
                    break;
                case "metrics":
                    NavFrame.Navigate(typeof(MetricsPage));
                    break;
                case "calibration":
                    NavFrame.Navigate(typeof(CalibrationPage));
                    break;
                case "about":
                    NavFrame.Navigate(typeof(AboutPage));
                    break;
                default:
                    throw new InvalidOperationException($"Unknown navigation item tag: {item.Tag}");
            }
        }
    }

    private void Window_Closed(object sender, WindowEventArgs args)
    {
        // Cancel the close operation and hide the window instead
        args.Handled = true;
        this.AppWindow.Hide();
    }

    private void ShowApp()
    {
        this.AppWindow.Show();
        this.Activate(); // Bring to foreground
        
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        Microsoft.UI.WindowId windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
        appWindow.Show();
    }

    private void ShowApp_Click(object sender, RoutedEventArgs e)
    {
        ShowApp();
    }

    private void ExitApp()
    {
        TrayIcon.Dispose();
        App.Monitor?.Dispose();
        Application.Current.Exit();
        Environment.Exit(0);
    }

    private void ExitApp_Click(object sender, RoutedEventArgs e)
    {
        ExitApp();
    }
}
