#:package Bogus@35.6.5
#:property PublishAot=false
// PublishAot=false: file-based apps default to native AOT, which also turns off
// reflection-based JSON at run time (PostAsJsonAsync would throw).
// Seeds the Products API (src/EfCore10) with 20 fake products for tenant acme.
// The tenant comes from the token's tenant_id claim, never from a header the client chooses.
// Token: dotnet user-jwts create --project src/EfCore10 --claim tenant_id=acme
// Run:   set PRODUCTS_TOKEN=<token>   then   dotnet run seed.cs
using System.Net.Http.Json;
using Bogus;

var token = Environment.GetEnvironmentVariable("PRODUCTS_TOKEN")
    ?? throw new InvalidOperationException("Set PRODUCTS_TOKEN");
using var http = new HttpClient { BaseAddress = new("http://localhost:5086") };
http.DefaultRequestHeaders.Authorization = new("Bearer", token);

var faker = new Faker<CreateProduct>().CustomInstantiator(f => new(
    f.Commerce.ProductName(), f.Random.Int(0, 100), f.Random.Decimal(5, 500)));

foreach (var product in faker.Generate(20))
{
    var res = await http.PostAsJsonAsync("/products", product);
    Console.WriteLine($"{(int)res.StatusCode} {product.Name}");
}

record CreateProduct(string Name, int Quantity, decimal Price);
