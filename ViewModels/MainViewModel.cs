using GrayKeeper.Charts;
using GrayKeeper.Helpers;
using GrayKeeper.Interfaces;
using GrayKeeper.Models;
using GrayKeeper.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;

namespace GrayKeeper.ViewModels;

public class MainViewModel : BaseViewModel
{
    private readonly BalanceChartBuilder _balanceChartBuilder;
    private readonly IStorageService _storage;
    private readonly IDialogService _dialogService;
    private readonly IExcelExportService _excelExportService;

    public ICommand EditTripCommand { get; }
    public ICommand AddTripCommand { get; }
    public ICommand DeleteTripCommand { get; }
    public ICommand DeleteExpenseCommand { get; }

    public ObservableCollection<Trip> Trips { get; } = new();
    public ICollectionView TripsView { get; }
    private string _searchText = "";
    public string SearchText
    {
        get => _searchText;

        set
        {
            if (SetProperty(ref _searchText, value))
                TripsView.Refresh();
        }
    }
    private Trip? _selectedTrip;
    public Trip? SelectedTrip
    {
        get => _selectedTrip;

        set
        {
            if (SetProperty(ref _selectedTrip, value))
            {
                CurrentExpenses.Clear();

                if (_selectedTrip != null)
                {
                    foreach (var expense in _selectedTrip.Expenses)
                    {
                        CurrentExpenses.Add(expense);
                    }
                }

                CurrentExpensesView.Refresh();

                OnPropertyChanged(nameof(HasExpenses));

                OnPropertyChanged(nameof(TotalIncome));
                OnPropertyChanged(nameof(TotalExpenses));
                OnPropertyChanged(nameof(Balance));
                OnPropertyChanged(nameof(IsBalancePositive));
                OnPropertyChanged(nameof(IsBalanceNegative));

                UpdateBalanceChart();
                UpdateExpenseChart();
            }
        }
    }
    public void ExportCurrentTrip()
    {
        if (SelectedTrip == null)
            return;

        _excelExportService.Export(
            SelectedTrip,
            CurrentExpenses);
    }

    public ObservableCollection<ExpenseEntry> CurrentExpenses { get; } = new();

    public ICollectionView CurrentExpensesView { get; }

    private ExpenseEntry? _selectedExpense;

    public ExpenseEntry? SelectedExpense
    {
        get => _selectedExpense;

        set
        {
            if (SetProperty(ref _selectedExpense, value))
            {
                ExpenseDraft = value == null
                    ? new ExpenseEntry
                    {
                        Date = DateTime.Today
                    }
                    : new ExpenseEntry

                    {
                        Date = value.Date,
                        Rent = value.Rent,
                        Fuel = value.Fuel,
                        PerDiem = value.PerDiem,
                        Tickets = value.Tickets,
                        Other = value.Other,
                        Income = value.Income
                    };

                OnPropertyChanged(nameof(IsExpenseSelected));
            }
        }
    }

    private ExpenseEntry _expenseDraft = new()
    {
        Date = DateTime.Today
    };

    public ExpenseEntry ExpenseDraft
    {
        get => _expenseDraft;
        private set => SetProperty(ref _expenseDraft, value);
    }

    public bool IsExpenseSelected => SelectedExpense != null;

    public bool HasExpenses => CurrentExpenses.Count > 0;

    public decimal TotalIncome
    {
        get
        {
            return CurrentExpenses.Sum(x => x.Income);
        }
    }

    public decimal TotalExpenses
    {
        get
        {
            return CurrentExpenses.Sum(x =>
                x.Rent +
                x.Fuel +
                x.PerDiem +
                x.Tickets +
                x.Other);
        }
    }

    public decimal Balance => TotalIncome - TotalExpenses;

    public bool IsBalancePositive => Balance > 0;

    public bool IsBalanceNegative => Balance < 0;

    public ISeries[] BalanceSeries { get; private set; } = [];
    public Axis[] BalanceXAxes { get; private set; } = [];
    public Axis[] BalanceYAxes { get; private set; } = [];
    public ISeries[] ExpenseSeries { get; private set; } = [];
    public Axis[] ExpenseXAxes { get; private set; } = [];
    public Axis[] ExpenseYAxes { get; private set; } = [];
    public ObservableCollection<string> ExpenseLabels { get; } = new();
    public SolidColorPaint BalanceTooltipTextPaint => _balanceChartBuilder.TooltipTextPaint;
    public SolidColorPaint BalanceTooltipBackgroundPaint => _balanceChartBuilder.TooltipBackgroundPaint;
    private void UpdateExpenseChart()
    {
        var categories = new[]
            {
                    new
                    {
                        Name = "Аренда",
                        Value = CurrentExpenses.Sum(x => x.Rent)
                    },

                    new
                    {
                        Name = "Суточные",
                        Value = CurrentExpenses.Sum(x => x.PerDiem)
                    },

                    new
                    {
                        Name = "Топливо",
                        Value = CurrentExpenses.Sum(x => x.Fuel)
                    },

                    new
                    {
                        Name = "Билеты",
                        Value = CurrentExpenses.Sum(x => x.Tickets)
                    },

                    new
                    {
                        Name = "Прочее",
                        Value = CurrentExpenses.Sum(x => x.Other)
                    },

                    new
                    {
                        Name = "Поступление",
                        Value = CurrentExpenses.Sum(x => x.Income)
                    }
                }

        .OrderByDescending(x => x.Value)
        .ToArray();

        ExpenseLabels.Clear();

        foreach (var category in categories)
        {
            ExpenseLabels.Add(category.Name);
        }

        ExpenseSeries =
        [
            new RowSeries<ExpensePoint>
            {
                Values = categories
                    .Select(x => new ExpensePoint
                    {
                        Name = x.Name,
                        Value = x.Value
                    })
                    .Reverse()
                    .ToArray(),

                Mapping = (point, index) => new(index, (double)point.Value),

                Fill = new SolidColorPaint(new SKColor(170, 170, 170)),
                Stroke = null,
                MaxBarWidth = 20,
                Padding = 1
            }
        ];

        ExpenseXAxes =
            [
                new Axis
            {
                IsVisible = false
            }
            ];

        ExpenseYAxes =
        [
            new Axis
            {
                IsVisible = false
            }
        ];

        OnPropertyChanged(nameof(ExpenseSeries));
        OnPropertyChanged(nameof(ExpenseXAxes));
        OnPropertyChanged(nameof(ExpenseYAxes));
    }

    public MainViewModel()
    {
        _balanceChartBuilder = new BalanceChartBuilder();
        _storage = new JsonStorageService();
        _dialogService = new DialogService();
        _excelExportService = new ExcelExportService();

        TripsView = CollectionViewSource.GetDefaultView(Trips);

        TripsView.Filter =
            obj => obj is Trip trip &&
                    TripFilter.Match(trip, SearchText);

        CurrentExpensesView =
            CollectionViewSource.GetDefaultView(CurrentExpenses);

        CurrentExpensesView.SortDescriptions.Add(
            new SortDescription(
                nameof(ExpenseEntry.Date),
                ListSortDirection.Ascending));

        EditTripCommand =
            new RelayCommand(t => EditTrip(t as Trip));

        AddTripCommand =
            new RelayCommand(_ => AddTrip());

        DeleteTripCommand =
            new RelayCommand(trip => DeleteTrip(trip as Trip));

        DeleteExpenseCommand =
            new RelayCommand(_ => DeleteSelectedExpense());

        foreach (var trip in _storage.LoadTrips())
        {
            Trips.Add(trip);
        }

        if (Trips.Count > 0)
        {
            CreateBalanceChart();

            SelectedTrip = Trips.First();
        }
        else
        {
            CreateBalanceChart();
        }
    }

    private void AddTrip()
    {
        var trip = _dialogService.ShowTripDialog();

        if (trip == null)
            return;

        if (string.IsNullOrWhiteSpace(trip.Title))
        {
            trip.Title = $"Командировка №{Trips.Count + 1}";
        }

        Trips.Add(trip);

        SelectedTrip = trip;

        _storage.SaveTrips(Trips);
    }

    private void EditTrip(Trip? trip)
    {
        if (trip == null)
            return;

        var edited = _dialogService.ShowTripDialog(trip);

        if (edited == null)
            return;

        trip.Organization = edited.Organization;
        trip.City = edited.City;
        trip.StartDate = edited.StartDate;
        trip.EndDate = edited.EndDate;

        TripsView.Refresh();

        _storage.SaveTrips(Trips);
    }

    private void DeleteTrip(Trip? trip)
    {
        if (trip == null)
            return;

        if (!_dialogService.ConfirmDelete())
            return;

        Trips.Remove(trip);

        if (SelectedTrip == trip)
            SelectedTrip = Trips.FirstOrDefault();

        _storage.SaveTrips(Trips);
    }

    public void AddExpense(ExpenseEntry entry)
    {
        if (SelectedTrip == null)
            return;

        if (SelectedExpense != null)
        {
            SelectedExpense.Date = entry.Date;
            SelectedExpense.Rent = entry.Rent;
            SelectedExpense.Fuel = entry.Fuel;
            SelectedExpense.PerDiem = entry.PerDiem;
            SelectedExpense.Tickets = entry.Tickets;
            SelectedExpense.Other = entry.Other;
            SelectedExpense.Income = entry.Income;
        }
        else
        {
            CurrentExpenses.Add(entry);
        }

        SelectedTrip.Expenses.Clear();

        foreach (var expense in CurrentExpenses)
        {
            SelectedTrip.Expenses.Add(expense);
        }

        CurrentExpensesView.Refresh();
        OnPropertyChanged(nameof(HasExpenses));
        _storage.SaveTrips(Trips);

        SelectedExpense = null;

        OnPropertyChanged(nameof(TotalIncome));
        OnPropertyChanged(nameof(TotalExpenses));
        OnPropertyChanged(nameof(Balance));
        OnPropertyChanged(nameof(IsBalancePositive));
        OnPropertyChanged(nameof(IsBalanceNegative));

        UpdateBalanceChart();
        UpdateExpenseChart();
    }

    private void DeleteSelectedExpense()
    {
        if (SelectedExpense == null || SelectedTrip == null)
            return;

        CurrentExpenses.Remove(SelectedExpense);
        OnPropertyChanged(nameof(HasExpenses));

        SelectedTrip.Expenses.Clear();

        foreach (var expense in CurrentExpenses)
        {
            SelectedTrip.Expenses.Add(expense);
        }

        _storage.SaveTrips(Trips);

        SelectedExpense = null;

        OnPropertyChanged(nameof(TotalIncome));
        OnPropertyChanged(nameof(TotalExpenses));
        OnPropertyChanged(nameof(Balance));
        OnPropertyChanged(nameof(IsBalancePositive));
        OnPropertyChanged(nameof(IsBalanceNegative));

        UpdateBalanceChart();
        UpdateExpenseChart();
    }

    private void CreateBalanceChart()
    {
        BalanceXAxes =
            _balanceChartBuilder.BuildXAxes(
                CurrentExpenses.Count);

        BalanceYAxes =
            _balanceChartBuilder.BuildYAxes();

        OnPropertyChanged(nameof(BalanceXAxes));
        OnPropertyChanged(nameof(BalanceYAxes));
    }

    private void UpdateBalanceChart()
    {
        BalanceSeries =
            _balanceChartBuilder.BuildSeries(CurrentExpenses);

        BalanceXAxes =
            _balanceChartBuilder.BuildXAxes(
                CurrentExpenses.Count);

        OnPropertyChanged(nameof(BalanceSeries));
        OnPropertyChanged(nameof(BalanceXAxes));
    }

}