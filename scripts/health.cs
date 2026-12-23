#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
// A whole Minimal API in one file: a mock health endpoint for demos.
// Run: dotnet run health.cs   (URL from health.run.json, ServiceName from appsettings.json)

var app = WebApplication.Create(args);

app.MapGet("/health", () => TypedResults.Ok(new
{
    Status = "ok",
    Service = app.Configuration["ServiceName"],
    At = DateTimeOffset.UtcNow
}));

app.Run();
