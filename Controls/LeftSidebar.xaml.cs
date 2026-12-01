using GrayKeeper.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace GrayKeeper.Controls;

public partial class LeftSidebar : UserControl
{
    public LeftSidebar()
    {
        InitializeComponent();
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        vm.ExportCurrentTrip();
    }

}