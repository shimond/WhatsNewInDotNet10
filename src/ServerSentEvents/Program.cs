using Microsoft.AspNetCore.Authentication.JwtBearer;
using ServerSentEvents.Data;
using ServerSentEvents.Orders;
using ServerSentEvents.Prices;
using ServerSentEvents.Stock;

var builder = WebApplication.CreateBuilder(args);

// JWT Bearer. Local tokens: run `dotnet user-jwts create --role admin` (see README).
builder.Services.AddAuthentication().AddJwtBearer(options =>
{
    // Option B: the browser's EventSource can't send an Authorization header,
    // so accept ?access_token=... but ONLY on the stream endpoints.
    // Option A (fetch-event-source with a Bearer header) needs nothing here.
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            var token = ctx.Request.Query["access_token"];
            var path = ctx.Request.Path;

            if (!string.IsNullOrEmpty(token) &&
                (path.StartsWithSegments("/products/stream") || path.StartsWithSegments("/orders/stream")))
            {
                ctx.Token = token;
            }

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("admin", policy => policy.RequireRole("admin"));

// The Angular dev server runs on another origin (module 7).
builder.Services.AddCors(options => options.AddPolicy("angular", policy => policy
    .WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddProblemDetails();
builder.Services.AddValidation();

builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
builder.Services.AddSingleton<ProductFeed>();
builder.Services.AddSingleton<OrderFeed>();

var app = builder.Build();

app.UseDefaultFiles();   // wwwroot/index.html: a tiny browser client for the demos
app.UseStaticFiles();
app.UseCors("angular");
app.UseAuthentication();
app.UseAuthorization();

app.MapPriceEndpoints();   // The basics: public price ticker
app.MapStockEndpoints();   // Real world: live stock, secured with JWT
app.MapOrderEndpoints();   // Exercise solution: per-user order status

app.Run();
