using sunriochart.Models;

namespace sunriochart.Services;

public interface IForecastService
{
    /// <summary>Projects the series forward by horizonDays using SSA.</summary>
    List<ForecastPoint> Forecast(List<StockPrice> history, int horizonDays);
}
