using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using FlexTimerizeror.Models;
using FlexTimerizeror.Services;

namespace FlexTimerizeror;

public partial class MainPage : ContentPage
{
    private readonly DataService _dataService;
    private Dictionary<string, WorkDayData> _allData;
    private DateTime _currentWeekStart;

    public ObservableCollection<DayEntry> Days { get; }

    private string _totalFlexDecimalText = "0,00";
    public string TotalFlexDecimalText
    {
        get => _totalFlexDecimalText;
        private set => SetProperty(ref _totalFlexDecimalText, value);
    }

    private string _totalFlexTimeText = "+00:00";
    public string TotalFlexTimeText
    {
        get => _totalFlexTimeText;
        private set => SetProperty(ref _totalFlexTimeText, value);
    }

    private string _weekRangeText = "";
    public string WeekRangeText
    {
        get => _weekRangeText;
        private set => SetProperty(ref _weekRangeText, value);
    }

    public MainPage()
    {
        InitializeComponent();

        _dataService = new DataService();
        _allData = _dataService.LoadAllData();
        
        Days = new ObservableCollection<DayEntry>();
        
        // Start med indeværende uge (mandag)
        _currentWeekStart = GetMondayOfWeek(DateTime.Today);
        
        LoadWeek(_currentWeekStart);

        BindingContext = this;
        RecalculateTotals();
    }

    private void LoadWeek(DateTime monday)
    {
        _currentWeekStart = monday;
        Days.Clear();

        for (int i = 0; i < 7; i++)
        {
            var date = monday.AddDays(i);
            var dateKey = date.ToString("yyyy-MM-dd");
            
            WorkDayData? data = _allData.ContainsKey(dateKey) ? _allData[dateKey] : null;
            
            var dayEntry = new DayEntry(date, data);
            dayEntry.PropertyChanged += OnDayPropertyChanged;
            Days.Add(dayEntry);
        }

        var weekEnd = monday.AddDays(6);
        WeekRangeText = $"Uge {GetWeekNumber(monday)} ({monday:dd/MM} - {weekEnd:dd/MM yyyy})";
        
        RecalculateTotals();
    }

    private void OnDayPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is DayEntry day && e.PropertyName == nameof(DayEntry.FlexMinutes))
        {
            SaveDayData(day);
            RecalculateTotals();
        }
    }

    private void SaveDayData(DayEntry day)
    {
        var dateKey = day.Date.ToString("yyyy-MM-dd");
        var data = new WorkDayData
        {
            Date = dateKey,
            StartTime = day.StartTime,
            EndTime = day.EndTime,
            BreakHours = day.BreakHours,
            BreakMinutes = day.BreakMinutes,
            NormHours = day.NormHours,
            NormMinutes = day.NormMinutes
        };

        _allData[dateKey] = data;
        _dataService.SaveAllData(_allData);
    }

    private void RecalculateTotals()
    {
        var startDate = _dataService.GetStartDate();
        
        var totalMinutes = _allData
            .Where(kvp => startDate == null || DateTime.Parse(kvp.Key) >= startDate.Value)
            .Sum(kvp => CalculateFlexForData(kvp.Value));

        var decimalValue = totalMinutes / 60.0;

        TotalFlexDecimalText = decimalValue.ToString("N2", CultureInfo.CurrentCulture);
        TotalFlexTimeText = FormatMinutes(totalMinutes);
    }

    private int CalculateFlexForData(WorkDayData data)
    {
        var worked = CalculateWorkedMinutes(data.StartTime, data.EndTime);
        var breakTime = ToMinutes(data.BreakHours, data.BreakMinutes);
        var norm = ToMinutes(data.NormHours, data.NormMinutes);
        return worked - breakTime - norm;
    }

    private void OnPreviousWeekClicked(object sender, EventArgs e)
    {
        LoadWeek(_currentWeekStart.AddDays(-7));
    }

    private void OnNextWeekClicked(object sender, EventArgs e)
    {
        LoadWeek(_currentWeekStart.AddDays(7));
    }

    private void OnTodayClicked(object sender, EventArgs e)
    {
        LoadWeek(GetMondayOfWeek(DateTime.Today));
    }

    private async void OnSettingsClicked(object sender, EventArgs e)
    {
        var currentStartDate = _dataService.GetStartDate();
        var startDateString = currentStartDate?.ToString("yyyy-MM-dd") ?? "";

        var result = await DisplayPromptAsync(
            "Indstillinger",
            "Angiv startdato (yyyy-MM-dd) eller lad tom for at inkludere alt:",
            initialValue: startDateString,
            placeholder: "2024-01-01",
            maxLength: 10,
            keyboard: Keyboard.Default);

        if (result != null)
        {
            if (string.IsNullOrWhiteSpace(result))
            {
                _dataService.SaveStartDate(null);
            }
            else if (DateTime.TryParse(result, out var newStartDate))
            {
                _dataService.SaveStartDate(newStartDate);
            }
            else
            {
                await DisplayAlert("Fejl", "Ugyldig datoformat. Brug yyyy-MM-dd", "OK");
                return;
            }

            RecalculateTotals();
        }
    }

    private static DateTime GetMondayOfWeek(DateTime date)
    {
        var dayOfWeek = date.DayOfWeek;
        var daysFromMonday = dayOfWeek == DayOfWeek.Sunday ? 6 : (int)dayOfWeek - 1;
        return date.AddDays(-daysFromMonday).Date;
    }

    private static int GetWeekNumber(DateTime date)
    {
        var culture = CultureInfo.CurrentCulture;
        return culture.Calendar.GetWeekOfYear(date, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    internal static string FormatMinutes(int minutes)
    {
        var sign = minutes < 0 ? "-" : "+";
        var absolute = Math.Abs(minutes);
        var hours = absolute / 60;
        var remainderMinutes = absolute % 60;
        return $"{sign}{hours:00}:{remainderMinutes:00}";
    }

    internal static int CalculateWorkedMinutes(string startTime, string endTime)
    {
        if (string.IsNullOrWhiteSpace(startTime) || string.IsNullOrWhiteSpace(endTime))
        {
            return 0;
        }

        if (TryParseTime(startTime, out int startMinutes) && TryParseTime(endTime, out int endMinutes))
        {
            var diff = endMinutes - startMinutes;
            return diff >= 0 ? diff : diff + (24 * 60);
        }

        return 0;
    }

    private static bool TryParseTime(string time, out int totalMinutes)
    {
        totalMinutes = 0;
        var parts = time.Split(':');
        
        if (parts.Length != 2)
        {
            return false;
        }

        if (int.TryParse(parts[0], out int hours) && int.TryParse(parts[1], out int minutes))
        {
            if (hours >= 0 && hours < 24 && minutes >= 0 && minutes < 60)
            {
                totalMinutes = (hours * 60) + minutes;
                return true;
            }
        }

        return false;
    }

    internal static int ToMinutes(string hours, string minutes)
    {
        var parsedHours = ParseNonNegative(hours);
        var parsedMinutes = ParseNonNegative(minutes);
        return (parsedHours * 60) + parsedMinutes;
    }

    private static int ParseNonNegative(string? text)
    {
        return int.TryParse(text, out var value) && value >= 0 ? value : 0;
    }
}

public sealed class DayEntry : INotifyPropertyChanged
{
    private string _startTime = "";
    private string _endTime = "";
    private string _breakHours = "0";
    private string _breakMinutes = "0";
    private string _normHours = "7";
    private string _normMinutes = "24";

    public DayEntry(DateTime date, WorkDayData? existingData)
    {
        Date = date;
        
        if (existingData != null)
        {
            _startTime = existingData.StartTime;
            _endTime = existingData.EndTime;
            _breakHours = existingData.BreakHours;
            _breakMinutes = existingData.BreakMinutes;
            _normHours = existingData.NormHours;
            _normMinutes = existingData.NormMinutes;
        }
    }

    public DateTime Date { get; }

    public string DayName => $"{Date:dddd d/M}";

    public string StartTime
    {
        get => _startTime;
        set => SetField(ref _startTime, value);
    }

    public string EndTime
    {
        get => _endTime;
        set => SetField(ref _endTime, value);
    }

    public string BreakHours
    {
        get => _breakHours;
        set => SetField(ref _breakHours, value);
    }

    public string BreakMinutes
    {
        get => _breakMinutes;
        set => SetField(ref _breakMinutes, value);
    }

    public string NormHours
    {
        get => _normHours;
        set => SetField(ref _normHours, value);
    }

    public string NormMinutes
    {
        get => _normMinutes;
        set => SetField(ref _normMinutes, value);
    }

    public int FlexMinutes
    {
        get
        {
            var worked = MainPage.CalculateWorkedMinutes(StartTime, EndTime);
            var breakTime = MainPage.ToMinutes(BreakHours, BreakMinutes);
            var norm = MainPage.ToMinutes(NormHours, NormMinutes);
            return worked - breakTime - norm;
        }
    }

    public string DailyFlexClockText => MainPage.FormatMinutes(FlexMinutes);

    public string DailyFlexDecimalText => (FlexMinutes / 60.0).ToString("N2", CultureInfo.CurrentCulture);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        var normalized = propertyName == nameof(StartTime) || propertyName == nameof(EndTime) 
            ? NormalizeTimeInput(value) 
            : NormalizeNumericInput(value);
        
        if (field == normalized)
        {
            return;
        }

        field = normalized;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FlexMinutes)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DailyFlexClockText)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DailyFlexDecimalText)));
    }

    private static string NormalizeTimeInput(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        var cleaned = new string(value.Where(c => char.IsDigit(c) || c == ':').ToArray());
        return cleaned;
    }

    private static string NormalizeNumericInput(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "0";
        }

        var digitsOnly = new string(value.Where(char.IsDigit).ToArray());
        return string.IsNullOrEmpty(digitsOnly) ? "0" : digitsOnly;
    }
}
