using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

// dotnet run -- --verify : runs every scenario of the lesson against a real Kestrel on 127.0.0.1
// and writes the results to verify.log. No browser, no database.
public static class Verify
{
    static readonly List<string> Log = [];
    static int _failed;

    public static async Task RunAsync(Func<string[], WebApplication> buildApp)
    {
        var counts = new ConcurrentDictionary<string, long>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name.StartsWith("Microsoft.AspNetCore.Authentication") ||
                instrument.Meter.Name.StartsWith("Microsoft.AspNetCore.Authorization"))
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((i, v, tags, _) => Count(counts, i, v, tags));
        listener.SetMeasurementEventCallback<double>((i, _, tags, _) => Count(counts, i, 1, tags));
        listener.Start();

        Write($"Security lesson verification, {DateTime.Now:yyyy-MM-dd HH:mm}");

        // 1. Default app: host-only __Host- cookie
        await using (var app = Start(buildApp, []))
        {
            await app.StartAsync();
            var http = Client(app);
            Write("");
            Write("== Cookie auth: API endpoints answer 401 / 403 (slides 3, 5)");
            await Expect(http, "GET /api/products, not signed in", "/api/products", null, 401);

            var alice = await SignIn(http, "alice");
            var admin = await SignIn(http, "admin1");
            await Expect(http, "GET /api/products as alice", "/api/products", alice, 200);
            await Expect(http, "GET /api/admin/report as alice (not admin)", "/api/admin/report", alice, 403);
            await Expect(http, "GET /api/admin/report as admin1", "/api/admin/report", admin, 200);

            Write("");
            Write("== Only JSON endpoints count as API (slide 5)");
            await Expect(http, "GET /api/ping (plain text)", "/api/ping", null, 302);
            await Expect(http, "GET /api/ping-json (TypedResults.Ok)", "/api/ping-json", null, 401);
            await Expect(http, "GET /api/ping-text (.DisableCookieRedirect)", "/api/ping-text", null, 401);
            await Expect(http, "GET /api/ping with X-Requested-With", "/api/ping", null, 401, xhr: true);

            Write("");
            Write("== Restore the redirect for one endpoint (slide 7)");
            await Expect(http, "GET /reports/summary (.AllowCookieRedirect)", "/reports/summary", null, 302);
            await app.StopAsync();
        }

        // 2. Shared cookie: Cookie:Domain from configuration (slide 13)
        await using (var app = Start(buildApp, ["--Cookie:Domain=dev.localhost"]))
        {
            await app.StartAsync();
            var http = Client(app);
            Write("");
            Write("== Cookie:Domain = dev.localhost (slide 13)");
            var res = await http.PostAsync("/login?user=alice", null);
            var setCookie = res.Headers.GetValues("Set-Cookie").First();
            Write($"   Set-Cookie: {setCookie.Split(';')[0].Split('=')[0]}; {string.Join(";", setCookie.Split(';').Skip(1)).Trim()}");
            Check("cookie is written on domain=dev.localhost", setCookie.Contains("domain=dev.localhost", StringComparison.OrdinalIgnoreCase));
            Check("a shared cookie does not use the __Host- prefix", !setCookie.StartsWith("__Host-"));
            await app.StopAsync();
        }

        Write("");
        Write("== Metrics recorded by ASP.NET Core 10 (slides 8, 9)");
        foreach (var (name, value) in counts.OrderBy(c => c.Key))
            Write($"   {name,-75} {value}");
        Check("aspnetcore.authentication.sign_ins was recorded", counts.Keys.Any(k => k.StartsWith("aspnetcore.authentication.sign_ins")));
        Check("aspnetcore.authentication.challenges was recorded", counts.Keys.Any(k => k.StartsWith("aspnetcore.authentication.challenges")));
        Check("aspnetcore.authentication.forbids was recorded", counts.Keys.Any(k => k.StartsWith("aspnetcore.authentication.forbids")));
        Check("aspnetcore.authorization.attempts has failures", counts.Keys.Any(k => k.StartsWith("aspnetcore.authorization.attempts") && k.Contains("failure")));

        Write("");
        Write(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
        await File.WriteAllLinesAsync("verify.log", Log);
        Environment.ExitCode = _failed == 0 ? 0 : 1;
    }

    static void Count(ConcurrentDictionary<string, long> counts, Instrument i, long v, ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        var result = "";
        foreach (var t in tags)
            if (t.Key.EndsWith(".result")) result = $" [{t.Key.Split('.').Last()}={t.Value}]";
        counts.AddOrUpdate(i.Name + result, v, (_, old) => old + v);
    }

    static WebApplication Start(Func<string[], WebApplication> buildApp, string[] extra)
    {
        var app = buildApp(["--verify", "--Logging:LogLevel:Default=Warning", "--Logging:LogLevel:Microsoft=Warning", .. extra]);
        app.Urls.Clear();
        app.Urls.Add("http://127.0.0.1:0");   // any free port, loopback only
        return app;
    }

    static HttpClient Client(WebApplication app)
    {
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { BaseAddress = new Uri(address) };
    }

    static async Task<string> SignIn(HttpClient http, string user)
    {
        var res = await http.PostAsync($"/login?user={user}", null);
        var setCookie = res.Headers.GetValues("Set-Cookie").First();
        if (user == "alice")
        {
            Write($"   POST /login?user=alice -> {(int)res.StatusCode}, Set-Cookie: {setCookie.Split('=')[0]}=…; {string.Join(";", setCookie.Split(';').Skip(1)).Trim()}");
            Check("cookie name has the __Host- prefix", setCookie.StartsWith("__Host-products="));
            Check("cookie is httponly", setCookie.Contains("httponly", StringComparison.OrdinalIgnoreCase));
            Check("cookie is secure", setCookie.Contains("secure", StringComparison.OrdinalIgnoreCase));
            Check("cookie is samesite=strict", setCookie.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));
        }
        return setCookie.Split(';')[0];
    }

    static async Task Expect(HttpClient http, string label, string url, string? cookie, int expected, bool xhr = false)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        if (cookie is not null) req.Headers.Add("Cookie", cookie);
        if (xhr) req.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var res = await http.SendAsync(req);
        var location = (int)res.StatusCode is >= 300 and < 400 && res.Headers.Location is { } l ? $" -> {l.AbsolutePath}" : "";
        Check($"{label}: {(int)res.StatusCode}{location}", (int)res.StatusCode == expected, $"expected {expected}");
    }

    static void Check(string label, bool ok, string? why = null)
    {
        if (!ok) _failed++;
        Write($"   {(ok ? "PASS" : "FAIL")}  {label}{(ok || why is null ? "" : $"  ({why})")}");
    }

    static void Write(string line)
    {
        Console.WriteLine(line);
        Log.Add(line);
    }
}
