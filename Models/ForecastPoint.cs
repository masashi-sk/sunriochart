namespace sunriochart.Models;

/// <summary>
/// One predicted future day, with a 95% confidence band.
/// </summary>
public class ForecastPoint
{
    public DateTime Date { get; set; }
    public float PredictedClose { get; set; }
    public float LowerBound { get; set; }
    public float UpperBound { get; set; }
}

/// <summary>
/// Everything the Index view needs: past prices + the forward-looking forecast.
/// </summary>
public class ChartViewModel
{
    public string Ticker { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public List<StockPrice> History { get; set; } = new();
    public List<ForecastPoint> Forecast { get; set; } = new();

    /// <summary>True when History came from stooq.com just now; false if the
    /// live fetch failed and the bundled sample CSV was used instead.</summary>
    public bool IsLiveData { get; set; }
    public string? DataNote { get; set; }
}
