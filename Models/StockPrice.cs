namespace sunriochart.Models;

/// <summary>
/// One day's closing price, fetched live from stooq.com via StockDataService
/// (falls back to Data/sanrio_prices_sample.csv if that request fails).
/// </summary>
public class StockPrice
{
    public DateTime Date { get; set; }
    public float Close { get; set; }
}
