using System.Threading.RateLimiting;
using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;
using HotelEase.Api.Modules;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<Database>();
builder.Services.AddScoped<Inventory>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddHttpClient();
builder.Services.AddHostedService<OperationsWorker>();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("auth", c =>
        RateLimitPartition.GetFixedWindowLimiter(
            c.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }
        )
    );
});
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 6 * 1024 * 1024);
var app = builder.Build();
app.Use(
    async (c, next) =>
    {
        c.Response.Headers["X-Content-Type-Options"] = "nosniff";
        c.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        c.Response.Headers["X-Frame-Options"] = "DENY";
        try
        {
            await next();
        }
        catch (Exception ex)
        {
            if (c.Response.HasStarted)
                throw;
            var status = ex switch
            {
                ApiException a => a.Status,
                MySqlConnector.MySqlException m when m.Number == 1062 => 409,
                BadHttpRequestException => 400,
                System.Text.Json.JsonException => 400,
                _ => 500,
            };
            if (status == 500)
                app.Logger.LogError(ex, "Request failed {TraceId}", c.TraceIdentifier);
            c.Response.StatusCode = status;
            await c.Response.WriteAsJsonAsync(
                new
                {
                    message = ex is ApiException ? ex.Message
                    : status == 409 ? "Data sudah digunakan atau tindakan telah diproses."
                    : status == 400 ? "Format permintaan tidak valid."
                    : "Terjadi kesalahan server.",
                    traceId = c.TraceIdentifier,
                }
            );
        }
    }
);
app.UseRateLimiter();
app.Use(
    async (c, next) =>
    {
        var header = c.Request.Headers.Authorization.ToString();
        if (header.StartsWith("Bearer ", StringComparison.Ordinal))
        {
            var db = c.RequestServices.GetRequiredService<Database>();
            var u = await db.One<User>(
                "SELECT u.* FROM Sessions s JOIN Users u ON u.Id=s.UserId WHERE s.TokenHash=@hash AND s.ExpiresAt>UTC_TIMESTAMP(6) AND u.Active=TRUE",
                new { hash = Security.Hash(header[7..]) }
            );
            if (u != null)
                c.Items["user"] = u;
        }
        await next();
    }
);
var media = builder.Configuration["MediaPath"] ?? "/app/media";
Directory.CreateDirectory(media);
app.UseStaticFiles(
    new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(Path.GetFullPath(media)),
        RequestPath = "/media",
    }
);
app.MapGet("/api/health", async (Database db) =>
{
    await db.One<int>("SELECT 1");
    return Results.Ok(
        new
        {
            status = "healthy",
            service = "HotelEase API",
            utc = DateTime.UtcNow,
        }
    );
});
app.MapGet("/api/config", (PaymentService p) =>
    new { paymentProvider = p.Local ? "LocalSandbox" : "Midtrans Sandbox", currency = "IDR" }
);
app.MapIdentity();
app.MapCatalog();
app.MapBookings();
app.MapBookingChanges();
app.MapPayments();
app.MapManagement();
app.MapPricing();
app.MapReporting();
app.MapAdministration();
await Seed.Initialize(app);
await InventoryHistory.Initialize(app);
await app.RunAsync();
