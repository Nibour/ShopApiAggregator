using ShopApiAggregator.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiServices(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapApiDocumentation();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapApiEndpoints();

app.Run();
