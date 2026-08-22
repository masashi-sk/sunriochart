using sunriochart.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// StockDataService calls out to stooq.com, so it needs a managed HttpClient
// (AddHttpClient handles pooling/lifetime correctly, unlike a bare `new HttpClient()`).
builder.Services.AddHttpClient<IStockDataService, StockDataService>();
builder.Services.AddSingleton<IForecastService, ForecastService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
