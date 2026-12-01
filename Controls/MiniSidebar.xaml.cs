using GrayKeeper.ViewModels;
using GrayKeeper.Views;
using System.Windows;
using System.Windows.Controls;

namespace GrayKeeper.Controls;

public partial class MiniSidebar : UserControl
{
    public MiniSidebar()
    {
        InitializeComponent();
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        vm.ExportCurrentTrip();
    }

    private void AboutButton_Click(object sender, RoutedEventArgs e)
    {
        var aboutWindow = new AboutWindow
        {
            Owner = Window.GetWindow(this)
        };

        aboutWindow.ShowDialog();
    }
}
