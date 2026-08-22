using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;
using sunriochart.Models;

namespace sunriochart.Services;

// ML.NET's SSA transform reads/writes rows shaped like these two classes.
public class ForecastInput
{
    public float Close { get; set; }
}

public class ForecastOutput
{
    public float[] ForecastedClose { get; set; } = Array.Empty<float>();
    public float[] LowerBoundClose { get; set; } = Array.Empty<float>();
    public float[] UpperBoundClose { get; set; } = Array.Empty<float>();
}

/// <summary>
/// Forecasts future closing prices using Singular Spectrum Analysis (SSA),
/// ML.NET's built-in time-series model. SSA decomposes the series into
/// trend/seasonal/noise components and projects the trend forward — it is
/// a statistical extrapolation of past behavior, not a prediction of future
/// news, earnings, or market events. Treat the output as a modeled range,
/// not a guarantee.
/// </summary>
public class ForecastService : IForecastService
{
    private readonly MLContext _mlContext = new(seed: 0);
    private readonly string _modelPath;

    // Needs IWebHostEnvironment to know where "Data/" is on disk, so the
    // trained model can be written there (visible, inspectable, reloadable).
    public ForecastService(IWebHostEnvironment env)
    {
        _modelPath = Path.Combine(env.ContentRootPath, "Data", "sunriochart_model.zip");
    }

    public List<ForecastPoint> Forecast(List<StockPrice> history, int horizonDays)
    {
        var result = new List<ForecastPoint>();

        // SSA needs a reasonable amount of history to find a window/pattern.
        if (history.Count < 30)
            return result;

        var inputData = history.Select(h => new ForecastInput { Close = h.Close });
        var dataView = _mlContext.Data.LoadFromEnumerable(inputData);

        var pipeline = _mlContext.Forecasting.ForecastBySsa(
            outputColumnName: nameof(ForecastOutput.ForecastedClose),
            inputColumnName: nameof(ForecastInput.Close),
            windowSize: 7,                                   // weekly cycle in daily data
            seriesLength: Math.Min(30, history.Count),
            trainSize: history.Count,
            horizon: horizonDays,
            confidenceLevel: 0.95f,
            confidenceLowerBoundColumn: nameof(ForecastOutput.LowerBoundClose),
            confidenceUpperBoundColumn: nameof(ForecastOutput.UpperBoundClose));

        var model = pipeline.Fit(dataView);

        // Persist the trained model to Data/sunriochart_model.zip. This is what
        // makes the "machine learning" part visible on disk — without this call
        // the model only ever existed in memory for the duration of the request.
        _mlContext.Model.Save(model, dataView.Schema, _modelPath);

        var engine = model.CreateTimeSeriesEngine<ForecastInput, ForecastOutput>(_mlContext);
        var forecast = engine.Predict();

        var lastDate = history.Max(h => h.Date);

        for (int i = 0; i < horizonDays; i++)
        {
            result.Add(new ForecastPoint
            {
                Date = lastDate.AddDays(i + 1),
                PredictedClose = forecast.ForecastedClose[i],
                LowerBound = forecast.LowerBoundClose[i],
                UpperBound = forecast.UpperBoundClose[i]
            });
        }

        return result;
    }
}
