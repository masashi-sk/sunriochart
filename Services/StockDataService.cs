using System.Globalization;
using sunriochart.Models;

namespace sunriochart.Services;

/// <summary>
/// Fetches real daily closing prices from stooq.com's public CSV export —
/// no API key needed:
///
///   https://stooq.com/q/d/l/?s={symbol}&i=d
///
/// Sanrio (TSE: 8136) is requested as "8136.jp" (stooq's suffix for Tokyo
/// Stock Exchange tickers). Response columns are Date,Open,High,Low,Close,Volume.
///
/// If the request fails (offline, symbol typo, stooq rate-limiting, etc.),
/// this falls back to the bundled sample CSV so the app still runs — the
/// view is told which case happened via StockHistoryResult.IsLiveData.
/// </summary>
public class StockDataService : IStockDataService
{
    private readonly HttpClient _http;
    private readonly string _symbol;
    private readonly string _fallbackCsvPath;
    private readonly ILogger<StockDataService> _logger;

    public StockDataService(HttpClient http, IConfiguration config, IWebHostEnvironment env, ILogger<StockDataService> logger)
    {
        _http = http;
        _symbol = config["StockSettings:StooqSymbol"] ?? "8136.jp";
        _fallbackCsvPath = Path.Combine(env.ContentRootPath, "Data", "sanrio_prices_sample.csv");
        _logger = logger;

        if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            // Some sites reject requests with no User-Agent at all.
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; sunriochart/1.0)");
        }
    }

    public async Task<StockHistoryResult> GetHistoryAsync()
    {
        try
        {
            var url = $"https://stooq.com/q/d/l/?s={_symbol}&i=d";
            var csv = await _http.GetStringAsync(url);

            // stooq's error response is a tiny CSV like: "Date,Open,High,Low,Close,Volume\nN/D,N/D,..."
            if (csv.Contains("N/D"))
                throw new InvalidOperationException($"stooq has no data for symbol '{_symbol}'.");

            var prices = ParseCsv(csv, dateIndex: 0, closeIndex: 4);

            if (prices.Count == 0)
                throw new InvalidOperationException("stooq returned an empty series.");

            return new StockHistoryResult { Prices = prices, IsLiveData = true };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch live data from stooq for {Symbol}; using bundled sample data.", _symbol);

            var fallback = LoadFromFile(_fallbackCsvPath, dateIndex: 0, closeIndex: 1);
            return new StockHistoryResult
            {
                Prices = fallback,
                IsLiveData = false,
                Note = "stooq.com から実データを取得できなかったため、サンプルデータを表示しています。"
            };
        }
    }

    private static List<StockPrice> LoadFromFile(string path, int dateIndex, int closeIndex)
    {
        if (!File.Exists(path)) return new List<StockPrice>();
        var lines = File.ReadAllLines(path).Skip(1); // skip header
        return ParseLines(lines, dateIndex, closeIndex);
    }

    private static List<StockPrice> ParseCsv(string csvText, int dateIndex, int closeIndex)
    {
        var lines = csvText.Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1); // skip header
        return ParseLines(lines, dateIndex, closeIndex);
    }

    private static List<StockPrice> ParseLines(IEnumerable<string> lines, int dateIndex, int closeIndex)
    {
        var list = new List<StockPrice>();

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (string.IsNullOrWhiteSpace(line)) continue;

            var parts = line.Split(',');
            if (parts.Length <= Math.Max(dateIndex, closeIndex)) continue;

            var dateOk = DateTime.TryParse(parts[dateIndex], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);
            var closeOk = float.TryParse(parts[closeIndex], NumberStyles.Float, CultureInfo.InvariantCulture, out var close);

            if (dateOk && closeOk)
                list.Add(new StockPrice { Date = date, Close = close });
        }

        return list.OrderBy(p => p.Date).ToList();
    }
}
