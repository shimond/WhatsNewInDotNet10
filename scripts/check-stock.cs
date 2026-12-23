#!/usr/bin/env -S dotnet --
#:property PublishAot=false
// Exercise solution: prints the products under a threshold and exits with 1 when there are any,
// so a CI step or a cron job fails and someone gets alerted.
// Run: dotnet run check-stock.cs -- 10        (Linux/macOS: chmod +x check-stock.cs, then ./check-stock.cs 10)
// Needs PRODUCTS_TOKEN (dotnet user-jwts create --project src/EfCore10 --claim tenant_id=acme).
// PublishAot=false keeps reflection-based JSON (GetFromJsonAsync) working, see seed.cs.
// PRODUCTS_API is optional (default http://localhost:5086).
using System.Net.Http.Json;

var api = Environment.GetEnvironmentVariable("PRODUCTS_API") ?? "http://localhost:5086";
var token = Environment.GetEnvironmentVariable("PRODUCTS_TOKEN")
    ?? throw new InvalidOperationException("Set PRODUCTS_TOKEN");
var threshold = args.Length > 0 ? int.Parse(args[0]) : 10;

using var http = new HttpClient { BaseAddress = new Uri(api) };
http.DefaultRequestHeaders.Authorization = new("Bearer", token);

var products = await http.GetFromJsonAsync<List<Product>>("/products") ?? [];
var low = products.Where(p => p.Quantity < threshold).ToList();

foreach (var p in low)
    Console.WriteLine($"LOW  {p.Name,-30} {p.Quantity,5}");

Console.WriteLine(low.Count == 0 ? "Stock OK" : $"{low.Count} product(s) under {threshold}");
return low.Count == 0 ? 0 : 1;

record Product(int Id, string Name, int Quantity);
