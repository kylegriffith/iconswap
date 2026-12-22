using IconSwap.App.Services;
using IconSwap.App.ViewModels;
using Wpf.Ui.Controls;

namespace IconSwap.App.Views;

public partial class MainWindow : FluentWindow
{
    public MainWindow(MainViewModel viewModel, ThemeService themes)
    {
        // Everything in the XAML that says {Binding ...} looks at the DataContext.
        DataContext = viewModel;
        InitializeComponent();
        WindowBackdropType = ThemeService.Backdrop;

        Loaded += (_, _) =>
        {
            themes.Attach(this, viewModel.Settings.Theme);
            viewModel.RefreshCommand.Execute(null);
        };
    }
}
