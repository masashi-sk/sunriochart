# sunriochart
                                   
ASP.NET Core (.NET 8) MVC app that charts a stock's price history and projects
it forward ~30 days using ML.NET's SSA (Singular Spectrum Analysis) time-series
forecaster, displayed with Chart.js.

**Data source:** `StockDataService` fetches real daily closing prices for
Sanrio (TSE: 8136) from stooq.com's free CSV export
(`https://stooq.com/q/d/l/?s=8136.jp&i=d`) — no API key needed. If that
request fails (no internet, stooq down, symbol issue), the app falls back to
`Data/sanrio_prices_sample.csv`, a small bundled **synthetic** dataset, and
the page shows a red banner saying so. The page shows a green banner instead
when live data was used.

Also: this forecast is a statistical extrapolation of past price patterns,
not a real prediction of the future — it doesn't know about earnings, news,
or market shocks. Don't treat its output as investment advice.

## Folder structure

```
sunriochart/
├── sunriochart.csproj          # project file, ML.NET package refs
├── Program.cs                  # app startup / DI wiring
├── appsettings.json            # ticker, company name, forecast horizon
├── README.md
│
├── Controllers/
│   └── HomeController.cs       # loads history, runs forecast, passes to view
│
├── Models/
│   ├── StockPrice.cs           # one day's closing price
│   └── ForecastPoint.cs        # one predicted day + confidence band, and the page view model
│
├── Services/
│   ├── IStockDataService.cs
│   ├── StockDataService.cs     # fetches from stooq.com, falls back to Data/sanrio_prices_sample.csv
│   ├── IForecastService.cs
│   └── ForecastService.cs      # ML.NET SSA forecasting
│
├── Data/
│   ├── sanrio_prices_sample.csv  # fallback SAMPLE data (Date,Close), used only if the live fetch fails
│   └── sunriochart_model.zip     # generated at runtime — the trained ML.NET model (gitignored)
│
├── Views/
│   ├── _ViewStart.cshtml
│   ├── _ViewImports.cshtml
│   ├── Shared/
│   │   └── _Layout.cshtml      # page shell, loads Chart.js from CDN
│   └── Home/
│       └── Index.cshtml        # renders the chart (history + forecast + band)
│
└── wwwroot/
    └── css/site.css
```

## Running it

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download).

```bash
cd sunriochart
dotnet restore
dotnet run
```

Then open the URL shown in the console (typically `https://localhost:5001` or similar).

## Changing the data source

`StockDataService` currently calls stooq.com directly. To switch tickers,
just change `StockSettings:StooqSymbol` in `appsettings.json` (stooq's
Tokyo Stock Exchange suffix is `.jp`, e.g. `7203.jp` for Toyota).

To use a different provider entirely (e.g. **Alpha Vantage** or
**Twelve Data**, both free-tier + API key, or a paid source like **Tiingo**/
**Polygon.io**), replace the body of `GetHistoryAsync()` — just keep
returning a `StockHistoryResult` with `Prices` ordered oldest→newest, and
nothing else in the app needs to change.

## Tuning the forecast

`ForecastService.cs` exposes the SSA parameters that matter most:

- `windowSize` — how many past days define one "cycle" (7 = weekly pattern).
- `seriesLength` / `trainSize` — how much history feeds the model.
- `horizon` — how many days ahead to project (wired to
  `StockSettings:ForecastHorizonDays` in `appsettings.json`, default 30).
- `confidenceLevel` — width of the shaded uncertainty band.

More history generally makes the trend/seasonality estimate more stable, but
SSA is still just curve extrapolation — it won't anticipate a surprise
earnings beat or a product recall.
