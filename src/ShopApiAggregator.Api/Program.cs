using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Scalar.AspNetCore;
using ShopApiAggregator.Api.Auth;
using ShopApiAggregator.Api.Currencies;
using ShopApiAggregator.Api.Offers;
using ShopApiAggregator.Api.Shops;
using ShopApiAggregator.Api.Statistics;
using ShopApiAggregator.Api.Telemetry;
using ShopApiAggregator.Application;
using ShopApiAggregator.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options => options
    .AddDocumentTransformer<BearerSecurityTransformer>()
    .AddOperationTransformer<BearerSecurityTransformer>());
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddJwtLogin();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddMetricsExport(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference(options => options
            .WithTitle("ShopApiAggregator")
            .AddPreferredSecuritySchemes(JwtBearerDefaults.AuthenticationScheme)
            .DisableAgent()
            .DisableMcp()
            .DisableTelemetry()
            .HideDeveloperTools()
            .HideClientButton())
        .AllowAnonymous();
}

app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api/v1")
    .RequireAuthorization()
    .ProducesProblem(StatusCodes.Status401Unauthorized);
api.MapAuthEndpoints();
api.MapOfferEndpoints();
api.MapShopEndpoints();
api.MapCurrencyEndpoints();
api.MapStatisticsEndpoints();

app.Run();
