using System.Text.Json.Serialization;

namespace FlexTimerizeror.Models;

public class WorkDayData
{
    [JsonPropertyName("date")]
    public string Date { get; set; } = string.Empty;

    [JsonPropertyName("startTime")]
    public string StartTime { get; set; } = string.Empty;

    [JsonPropertyName("endTime")]
    public string EndTime { get; set; } = string.Empty;

    [JsonPropertyName("breakHours")]
    public string BreakHours { get; set; } = "0";

    [JsonPropertyName("breakMinutes")]
    public string BreakMinutes { get; set; } = "0";

    [JsonPropertyName("normHours")]
    public string NormHours { get; set; } = "7";

    [JsonPropertyName("normMinutes")]
    public string NormMinutes { get; set; } = "24";
}
