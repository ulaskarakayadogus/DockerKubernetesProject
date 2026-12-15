var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

var app = builder.Build();

var products = new List<Product>
{
    new(1, "Klavye", 750m),
    new(2, "Mouse", 350m),
    new(3, "Monitor", 5200m)
};

app.MapGet("/", (IConfiguration config) => new
{
    Message = config["App:Message"] ?? "Merhaba Docker & Kubernetes!",
    Pod = Environment.MachineName,
    Time = DateTime.UtcNow
});

app.MapGet("/api/products", () => products);

app.MapGet("/api/products/{id:int}", (int id) =>
    products.FirstOrDefault(p => p.Id == id) is { } product
        ? Results.Ok(product)
        : Results.NotFound());

app.MapPost("/api/products", (Product product) =>
{
    products.Add(product);
    return Results.Created($"/api/products/{product.Id}", product);
});

app.MapHealthChecks("/health");

app.Run();

public record Product(int Id, string Name, decimal Price);
