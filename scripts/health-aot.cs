#:sdk Microsoft.NET.Sdk.Web
// Same endpoint, but it keeps native AOT (the default for dotnet publish):
// a record instead of an anonymous type, plus a source-generated JsonSerializerContext.
using System.Text.Json.Serialization;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJson.Default));

var app = builder.Build();

app.MapGet("/health", () => TypedResults.Ok(
    new Health("ok", app.Configuration["ServiceName"], DateTimeOffset.UtcNow)));

app.Run();

record Health(string Status, string? Service, DateTimeOffset At);

[JsonSerializable(typeof(Health))]
partial class AppJson : JsonSerializerContext { }
