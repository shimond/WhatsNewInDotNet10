using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using OpenTelemetry.Metrics;

// Restore the .NET 9 redirects for the whole app (slide 7, way 2). Must run before the builder.
// AppContext.SetSwitch("Microsoft.AspNetCore.Authentication.Cookies.IgnoreRedirectMetadata", true);

if (args.Contains("--verify"))
{
    await Verify.RunAsync(BuildApp);
    return;
}

BuildApp(args).Run();

static WebApplication BuildApp(string[] args)
{
    var builder = WebApplication.CreateBuilder(args);

    // Cookie authentication: the browser keeps the cookie and sends it on every request.
    // Cookie:Domain comes from configuration. Empty: the cookie stays on this host only.
    // Development: "dev.localhost", production: "keyz.ai" to share it with admin.* (slide 13).
    var cookieDomain = builder.Configuration["Cookie:Domain"];

    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            // __Host- prefix: HTTPS only, no Domain, path "/". A shared cookie can't use it.
            options.Cookie.Name = string.IsNullOrEmpty(cookieDomain) ? "__Host-products" : "products-auth";
            options.Cookie.Domain = string.IsNullOrEmpty(cookieDomain) ? null : cookieDomain;
            options.Cookie.HttpOnly = true;                          // default
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;           // default: Lax

            options.LoginPath = "/login-page";
            options.AccessDeniedPath = "/forbidden-page";

            // Full control (slide 7, way 3): redirect every challenge, like before .NET 10.
            // options.Events.OnRedirectToLogin = ctx =>
            //     { ctx.Response.Redirect(ctx.RedirectUri); return Task.CompletedTask; };
            // options.Events.OnRedirectToAccessDenied = options.Events.OnRedirectToLogin;
        });

    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(Policies.Admin, policy => policy.RequireRole(Roles.Admin));

    // New in .NET 10: metrics for authentication, authorization and Identity.
    // With OTEL_EXPORTER_OTLP_ENDPOINT set, send them over OTLP (Grafana, CloudWatch, Google Cloud);
    // otherwise print them to the console. Azure Monitor: UseAzureMonitor() instead.
    var otlp = !string.IsNullOrEmpty(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
    builder.Services.AddOpenTelemetry()
        .WithMetrics(metrics =>
        {
            metrics
                .AddAspNetCoreInstrumentation()
                .AddMeter("Microsoft.AspNetCore.Authentication")
                .AddMeter("Microsoft.AspNetCore.Authorization")
                .AddMeter("Microsoft.AspNetCore.Identity");
            if (otlp) metrics.AddOtlpExporter();
            else if (!args.Contains("--verify")) metrics.AddConsoleExporter();
        });

    var app = builder.Build();

    app.UseAuthentication();
    app.UseAuthorization();

    // Demo sign-in: POST /login?user=alice  or  /login?user=admin1
    app.MapPost("/login", (string user) =>
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user), new(ClaimTypes.Name, user) };
        if (user.StartsWith("admin")) claims.Add(new(ClaimTypes.Role, Roles.Admin));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.SignIn(new ClaimsPrincipal(identity));
    });

    app.MapPost("/logout", () => TypedResults.SignOut());

    var products = new[] { new Product(1, "Desk Lamp", 149.90m), new Product(2, "Office Chair", 899m) };
    var report = new { Revenue = 12_345m, Orders = 87 };
    var summary = new { Products = products.Length };

    // Slide 5: which endpoints get 401 / 403 instead of a redirect
    app.MapGet("/api/products", () => TypedResults.Ok(products))
       .RequireAuthorization();                         // 401

    app.MapGet("/api/admin/report", () => TypedResults.Ok(report))
       .RequireAuthorization(Policies.Admin);           // 403

    app.MapGet("/api/ping", () => "pong")
       .RequireAuthorization();                         // ✗ still 302: plain text is not "API"

    app.MapGet("/api/ping-json", () => TypedResults.Ok("pong"))
       .RequireAuthorization();                         // ✓ 401: best, just return JSON

    app.MapGet("/api/ping-text", () => TypedResults.Text("pong"))
       .RequireAuthorization()
       .DisableCookieRedirect();                        // ✓ 401: must stay plain text

    // Slide 7, way 1: one endpoint that keeps the old redirect
    app.MapGet("/reports/summary", () => TypedResults.Ok(summary))
       .RequireAuthorization()
       .AllowCookieRedirect();                          // 302 to /login-page

    app.MapGet("/login-page", () => TypedResults.Content("<h1>Login page</h1>", "text/html"));
    app.MapGet("/forbidden-page", () => TypedResults.Content("<h1>Forbidden</h1>", "text/html"));

    return app;
}

public record Product(int Id, string Name, decimal Price);

public static class Policies
{
    public const string Admin = "admin";
}

public static class Roles
{
    public const string Admin = "admin";
}
