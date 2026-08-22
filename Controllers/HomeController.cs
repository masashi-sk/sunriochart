using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using sunriochart.Models;
using sunriochart.Services;

namespace sunriochart.Controllers;

public class HomeController : Controller
{
    private readonly IStockDataService _stockData;
    private readonly IForecastService _forecast;
    private readonly IConfiguration _config;

    public HomeController(IStockDataService stockData, IForecastService forecast, IConfiguration config)
    {
        _stockData = stockData;
        _forecast = forecast;
        _config = config;
    }

    public async Task<IActionResult> Index()
    {
        var horizonDays = _config.GetValue<int>("StockSettings:ForecastHorizonDays", 30);

        var historyResult = await _stockData.GetHistoryAsync();
        var forecast = _forecast.Forecast(historyResult.Prices, horizonDays);

        var vm = new ChartViewModel
        {
            Ticker = _config["StockSettings:Ticker"] ?? "8136.T",
            CompanyName = _config["StockSettings:CompanyName"] ?? "Sanrio Co., Ltd.",
            History = historyResult.Prices,
            Forecast = forecast,
            IsLiveData = historyResult.IsLiveData,
            DataNote = historyResult.Note
        };

        return View(vm);
    }

    public IActionResult Error() => View();
}
