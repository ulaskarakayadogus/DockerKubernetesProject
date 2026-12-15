using DockerKubernetesProject;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database", tags: ["ready"]);

var app = builder.Build();

await EnsureDatabaseAsync(app);

app.UseHttpMetrics();

app.MapGet("/", (IConfiguration config) => new
{
    Message = config["App:Message"] ?? "Merhaba Docker & Kubernetes!",
    Pod = Environment.MachineName,
    Time = DateTime.UtcNow
});

app.MapGet("/api/products", async (AppDbContext db) =>
    await db.Products.AsNoTracking().OrderBy(p => p.Id).ToListAsync());

app.MapGet("/api/products/{id:int}", async (int id, AppDbContext db) =>
    await db.Products.FindAsync(id) is { } product
        ? Results.Ok(product)
        : Results.NotFound());

app.MapPost("/api/products", async (Product product, AppDbContext db) =>
{
    product.Id = 0;
    db.Products.Add(product);
    await db.SaveChangesAsync();
    return Results.Created($"/api/products/{product.Id}", product);
});

app.MapDelete("/api/products/{id:int}", async (int id, AppDbContext db) =>
    await db.Products.Where(p => p.Id == id).ExecuteDeleteAsync() > 0
        ? Results.NoContent()
        : Results.NotFound());

// HPA demosu için CPU yükü üretir
app.MapGet("/api/stress", (int? ms) =>
{
    var duration = TimeSpan.FromMilliseconds(Math.Clamp(ms ?? 200, 1, 2000));
    var sw = System.Diagnostics.Stopwatch.StartNew();
    double x = 0;
    while (sw.Elapsed < duration)
        x += Math.Sqrt(x + 1);
    return Results.Ok(new { Pod = Environment.MachineName, sw.ElapsedMilliseconds });
});

// Liveness: sadece uygulamanın ayakta olduğunu kontrol eder
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
// Readiness: veritabanı bağlantısını da kontrol eder
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

app.MapMetrics("/metrics");

app.Run();

static async Task EnsureDatabaseAsync(WebApplication app)
{
    var logger = app.Logger;
    for (var attempt = 1; attempt <= 10; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();
            return;
        }
        catch (Exception ex) when (attempt < 10)
        {
            logger.LogWarning(ex, "Veritabanına bağlanılamadı (deneme {Attempt}/10), 3 sn sonra tekrar denenecek", attempt);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}
