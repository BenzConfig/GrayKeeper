using GrayKeeper.Models;

namespace GrayKeeper.Services;

public interface IDialogService
{
    Trip? ShowTripDialog(Trip? trip = null);

    bool ConfirmDelete();
}