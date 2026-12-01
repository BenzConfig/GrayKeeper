using GrayKeeper.Models;

namespace GrayKeeper.Services;

public interface IExcelExportService
{
    void Export(
        Trip trip,
        IEnumerable<ExpenseEntry> expenses);
}