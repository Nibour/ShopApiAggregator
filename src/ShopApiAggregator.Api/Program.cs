using ShopApiAggregator.Api.Currencies;
using ShopApiAggregator.Api.Offers;
using ShopApiAggregator.Api.Shops;
using ShopApiAggregator.Api.Statistics;
using ShopApiAggregator.Application;
using ShopApiAggregator.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var api = app.MapGroup("/api/v1");
api.MapOfferEndpoints();
api.MapShopEndpoints();
api.MapCurrencyEndpoints();
api.MapStatisticsEndpoints();

app.Run();
