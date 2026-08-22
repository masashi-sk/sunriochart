using sunriochart.Models;

namespace sunriochart.Services;

public interface IStockDataService
{
    /// <summary>Fetches closing-price history (oldest to newest), live if possible.</summary>
    Task<StockHistoryResult> GetHistoryAsync();
}
