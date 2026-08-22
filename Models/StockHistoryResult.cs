namespace sunriochart.Models;

/// <summary>
/// Wraps the fetched price history plus whether it actually came from
/// stooq.com (live) or the bundled sample CSV (fallback, used when the
/// network call fails).
/// </summary>
public class StockHistoryResult
{
    public List<StockPrice> Prices { get; set; } = new();
    public bool IsLiveData { get; set; }
    public string? Note { get; set; }
}
