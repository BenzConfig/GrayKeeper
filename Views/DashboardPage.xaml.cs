using GrayKeeper.Models;
using GrayKeeper.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GrayKeeper.Views;

public partial class DashboardPage : UserControl
{
    public DashboardPage()
    {
        InitializeComponent();

        PreviewKeyDown += DashboardPage_PreviewKeyDown;
        DataContextChanged += DashboardPage_DataContextChanged;
    }

    private void DashboardPage_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AddExpense();

            e.Handled = true;
        }
    }

    private void AddExpense_Click(object sender, RoutedEventArgs e)
    {
        AddExpense();
    }

    private void AddExpense()
    {
        if (DataContext is not MainViewModel vm)
            return;

        if (DateBox.SelectedDate == null)
        {
            var messageWindow = new MessageWindow(
                "Некорректная дата",
                "Выберите дату расхода.")
            {
                Owner = Window.GetWindow(this)
            };

            messageWindow.ShowDialog();

            return;
        }

        var date = DateBox.SelectedDate.Value;

        var entry = new ExpenseEntry
        {
            Date = date,
            Rent = Parse(RentBox.Text),
            Fuel = Parse(FuelBox.Text),
            PerDiem = Parse(PerDiemBox.Text),
            Tickets = Parse(TicketBox.Text),
            Other = Parse(OtherBox.Text),
            Income = Parse(IncomeBox.Text)
        };

        vm.AddExpense(entry);

        ClearFields();
    }

    private void DashboardPage_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source)
        {
            var item = FindParent<ListBoxItem>(source);
            var input = FindParent<TextBox>(source);
            var button = FindParent<Button>(source);

            if (item == null &&
                input == null &&
                button == null)
            {
                Keyboard.ClearFocus();

                if (DataContext is MainViewModel vm)
                    vm.SelectedExpense = null;
            }
        }
    }

    private static T? FindParent<T>(DependencyObject child) where T : DependencyObject
    {
        while (child != null)
        {
            if (child is T result)
                return result;

            child = VisualTreeHelper.GetParent(child);
        }

        return null;
    }

    private decimal Parse(string text)
    {
        text = text
            .Trim()
            .Replace(" ", "")
            .Replace("\u00A0", "")
            .Replace("\u202F", "")
            .Replace(',', '.');

        if (decimal.TryParse(
            text,
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture,
            out var value))
        {
            return value;
        }

        return 0m;
    }

    private void ClearFields()
    {
        RentBox.Text = "";
        FuelBox.Text = "";
        PerDiemBox.Text = "";
        TicketBox.Text = "";
        OtherBox.Text = "";
        IncomeBox.Text = "";
    }

    private MainViewModel? _dashboardViewModel;

    private void DashboardPage_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_dashboardViewModel != null)
        {
            _dashboardViewModel.PropertyChanged -=
                ViewModel_PropertyChanged;
        }

        _dashboardViewModel =
            e.NewValue as MainViewModel;

        if (_dashboardViewModel != null)
        {
            _dashboardViewModel.PropertyChanged +=
                ViewModel_PropertyChanged;

            UpdateDeleteButtonVisibility();
        }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SelectedExpense))
        {
            UpdateDeleteButtonVisibility();
        }
    }

    private void UpdateDeleteButtonVisibility()
    {
        DeleteExpenseButton.Visibility =
            _dashboardViewModel?.SelectedExpense != null
                ? Visibility.Visible
                : Visibility.Collapsed;
    }

    private void EditExpense_Click(object sender, RoutedEventArgs e)
    {
        AddExpense();
    }

}
