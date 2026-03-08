using System.Text.Json;
using FlexTimerizeror.Models;

namespace FlexTimerizeror.Services;

public class DataService
{
    private const string DataKey = "FlexTimeData";
    private const string StartDateKey = "FlexTimeStartDate";

    public Dictionary<string, WorkDayData> LoadAllData()
    {
        var json = Preferences.Get(DataKey, string.Empty);
        if (string.IsNullOrEmpty(json))
        {
            return new Dictionary<string, WorkDayData>();
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, WorkDayData>>(json) 
                   ?? new Dictionary<string, WorkDayData>();
        }
        catch
        {
            return new Dictionary<string, WorkDayData>();
        }
    }

    public void SaveAllData(Dictionary<string, WorkDayData> data)
    {
        var json = JsonSerializer.Serialize(data);
        Preferences.Set(DataKey, json);
    }

    public DateTime? GetStartDate()
    {
        var dateString = Preferences.Get(StartDateKey, string.Empty);
        if (string.IsNullOrEmpty(dateString))
        {
            return null;
        }

        if (DateTime.TryParse(dateString, out var date))
        {
            return date;
        }

        return null;
    }

    public void SaveStartDate(DateTime? date)
    {
        if (date.HasValue)
        {
            Preferences.Set(StartDateKey, date.Value.ToString("yyyy-MM-dd"));
        }
        else
        {
            Preferences.Remove(StartDateKey);
        }
    }
}
