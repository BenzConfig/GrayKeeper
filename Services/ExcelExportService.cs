using ClosedXML.Excel;
using GrayKeeper.Models;
using GrayKeeper.Views;
using Microsoft.Win32;
using System.IO;
using System.Windows;

namespace GrayKeeper.Services;

public class ExcelExportService : IExcelExportService
{
    public void Export(Trip trip, IEnumerable<ExpenseEntry> expenses)
    {
        if (trip == null)
            return;

        var expenseList = expenses?.ToList() ?? new List<ExpenseEntry>();

        decimal fuel = expenseList.Sum(x => x.Fuel);
        decimal rent = expenseList.Sum(x => x.Rent);
        decimal perDiem = expenseList.Sum(x => x.PerDiem);
        decimal tickets = expenseList.Sum(x => x.Tickets);
        decimal other = expenseList.Sum(x => x.Other);
        decimal totalExpenses = fuel + rent + perDiem + tickets + other;

        int days = (trip.EndDate.Date - trip.StartDate.Date).Days + 1;

        var dialog = new SaveFileDialog
        {
            Title = "Сохранить отчёт",
            Filter = "Excel файл (*.xlsx)|*.xlsx",
            FileName = $"journey {trip.StartDate:dd.MM.yy}-{trip.EndDate:dd.MM.yy}.xlsx",
            DefaultExt = ".xlsx",
            AddExtension = true,
            OverwritePrompt = false
        };

        if (dialog.ShowDialog() != true)
            return;

        string finalPath = GetUniqueFilePath(dialog.FileName);

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("trip");

        worksheet.Cell(1, 1).Value = "Дата";
        worksheet.Cell(1, 2).Value = "Кол-во дней";
        worksheet.Cell(1, 3).Value = "ГСМ";
        worksheet.Cell(1, 4).Value = "Амортизация";
        worksheet.Cell(1, 5).Value = "Билеты";
        worksheet.Cell(1, 6).Value = "нал (сумма)/б/нал";
        worksheet.Cell(1, 7).Value = "Гостиница";
        worksheet.Cell(1, 8).Value = "нал (сумма)/б/нал";
        worksheet.Cell(1, 9).Value = "Суточные";
        worksheet.Cell(1, 10).Value = "Прочие";
        worksheet.Cell(1, 11).Value = "Итог";

        worksheet.Cell(2, 1).Value = $"{trip.StartDate:dd.MM.yyyy}-{trip.EndDate:dd.MM.yyyy}";
        worksheet.Cell(2, 2).Value = days;
        worksheet.Cell(2, 3).Value = fuel;
        worksheet.Cell(2, 5).Value = tickets;
        worksheet.Cell(2, 7).Value = rent;
        worksheet.Cell(2, 9).Value = perDiem;
        worksheet.Cell(2, 10).Value = other;
        worksheet.Cell(2, 11).Value = totalExpenses;

        var headerRange = worksheet.Range(1, 1, 1, 11);
        headerRange.Style.Font.Bold = false;
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        var dataRange = worksheet.Range(2, 1, 2, 11);
        dataRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        dataRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        worksheet.Cell(2, 3).Style.NumberFormat.Format = "@";
        worksheet.Cell(2, 5).Style.NumberFormat.Format = "@";
        worksheet.Cell(2, 7).Style.NumberFormat.Format = "@";
        worksheet.Cell(2, 8).Style.NumberFormat.Format = "@";
        worksheet.Cell(2, 9).Style.NumberFormat.Format = "@";
        worksheet.Cell(2, 10).Style.NumberFormat.Format = "@";

        var usedRange = worksheet.Range(1, 1, 2, 11);
        usedRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        usedRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

        worksheet.Column(1).Width = 25;
        worksheet.Column(2).Width = 15;
        worksheet.Column(3).Width = 15;
        worksheet.Column(4).Width = 15;
        worksheet.Column(5).Width = 15;
        worksheet.Column(6).Width = 20;
        worksheet.Column(7).Width = 15;
        worksheet.Column(8).Width = 20;
        worksheet.Column(9).Width = 15;
        worksheet.Column(10).Width = 15;
        worksheet.Column(11).Width = 15;

        worksheet.Row(1).Height = 25;
        worksheet.Row(2).Height = 15;

        workbook.SaveAs(finalPath);

        var fileName = Path.GetFileName(finalPath);
        if (Application.Current.MainWindow is MainWindow mainWindow)
        {
            mainWindow.ShowToast(
                $"Сохранён: {fileName}",
                "Нажмите, чтобы открыть файл",
                finalPath);
        }
    }

    private static string GetUniqueFilePath(string filePath)
    {
        if (!File.Exists(filePath))
            return filePath;

        string directory = Path.GetDirectoryName(filePath) ?? string.Empty;
        string fileNameWithoutExt = Path.GetFileNameWithoutExtension(filePath);
        string extension = Path.GetExtension(filePath);

        int counter = 1;
        string newFilePath;

        do
        {
            newFilePath = Path.Combine(directory, $"{fileNameWithoutExt} ({counter}){extension}");
            counter++;
        }
        while (File.Exists(newFilePath));

        return newFilePath;
    }
}