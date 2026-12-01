using GrayKeeper.Interfaces;
using GrayKeeper.Models;
using System.IO;
using System.Text.Json;

namespace GrayKeeper.Services;

public class JsonStorageService : IStorageService
{
    private readonly string _folder;
    private readonly string _file;
    private readonly string _legacyFolder;

    public JsonStorageService()
    {
        _folder = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Data");

        _file = Path.Combine(
            _folder,
            "trips.json");

        _legacyFolder = Path.Combine(
            _folder,
            "Trips");
    }

    public List<Trip> LoadTrips()
    {
        try
        {
            if (!Directory.Exists(_folder))
                Directory.CreateDirectory(_folder);

            if (!File.Exists(_file))
                return new List<Trip>();

            var json = File.ReadAllText(_file);

            var trips =
                JsonSerializer.Deserialize<List<Trip>>(json)
                ?? new List<Trip>();

            LoadLegacyExpenses(trips);

            return trips;
        }
        catch
        {
            return new List<Trip>();
        }
    }

    public void SaveTrips(IEnumerable<Trip> trips)
    {
        if (!Directory.Exists(_folder))
            Directory.CreateDirectory(_folder);

        var json = JsonSerializer.Serialize(
            trips,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

        File.WriteAllText(_file, json);
    }

    private void LoadLegacyExpenses(List<Trip> trips)
    {
        if (!Directory.Exists(_legacyFolder))
            return;

        foreach (var trip in trips)
        {
            if (trip.Expenses.Count > 0)
                continue;

            var file = GetLegacyFile(trip);

            if (!File.Exists(file))
                continue;

            try
            {
                var json = File.ReadAllText(file);

                var legacyTrip =
                    JsonSerializer.Deserialize<Trip>(json);

                if (legacyTrip == null)
                    continue;

                foreach (var expense in legacyTrip.Expenses)
                {
                    trip.Expenses.Add(expense);
                }
            }
            catch
            {
            }
        }
    }

    private string GetLegacyFile(Trip trip)
    {
        var safeName = string.IsNullOrWhiteSpace(trip.Organization)
            ? "Командировка"
            : trip.Organization;

        safeName = string.Concat(
            safeName
                .Where(c =>
                    !Path.GetInvalidFileNameChars().Contains(c)));

        return Path.Combine(
            _legacyFolder,
            $"{safeName}_{trip.StartDate:yyyyMMdd}_{trip.Id[..8]}.json");
    }
}