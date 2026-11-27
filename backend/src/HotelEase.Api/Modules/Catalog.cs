using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public static class Catalog
{
    public static void MapCatalog(this WebApplication app)
    {
        app.MapGet(
            "/api/hotels",
            async (
                string? q,
                string? checkIn,
                string? checkOut,
                int? adults,
                int? children,
                int? rooms,
                string? facility,
                string? sort,
                string? roomType,
                Database db,
                Inventory inventory
            ) =>
            {
                var hotels = await db.All<Hotel>(
                    "SELECT * FROM Hotels WHERE Status='Active' AND (@q='' OR Name LIKE @search OR City LIKE @search OR Address LIKE @search)",
                    new { q = q ?? "", search = "%" + (q ?? "") + "%" }
                );
                var results = new List<object>();
                foreach (var h in hotels)
                {
                    var start = DateTime.TryParse(checkIn, out var si)
                        ? si.Date
                        : Security.Today(h);
                    var end = DateTime.TryParse(checkOut, out var so) ? so.Date : start.AddDays(1);
                    Inventory.Dates(start, end, h);
                    var guestCount = (adults ?? 2) + (children ?? 0);
                    var quantity = rooms ?? 1;
                    if (guestCount < 1 || quantity < 1 || quantity > 20)
                        throw new ApiException(400, "Jumlah tamu/kamar tidak valid.");
                    if (
                        !string.IsNullOrWhiteSpace(facility)
                        && !facility
                            .Split(',')
                            .All(f => h.Facilities.Contains(f, StringComparison.OrdinalIgnoreCase))
                    )
                        continue;
                    var types = await db.All<RoomType>(
                        "SELECT * FROM RoomTypes WHERE HotelId=@Id AND Capacity*@quantity>=@guestCount",
                        new
                        {
                            h.Id,
                            quantity,
                            guestCount,
                        }
                    );
                    decimal? min = null;
                    int available = 0;
                    foreach (var t in types)
                    {
                        if (
                            !string.IsNullOrEmpty(roomType)
                            && !t.Name.Contains(roomType, StringComparison.OrdinalIgnoreCase)
                        )
                            continue;
                        var count = await inventory.Available(t.Id, start, end);
                        if (count < quantity)
                            continue;
                        var quote = await inventory.Quote(
                            new(h.Id, start, end, adults ?? 2, children ?? 0, [new(t.Id, quantity)])
                        );
                        min = min == null ? quote.Total : Math.Min(min.Value, quote.Total);
                        available += count;
                    }
                    if (min != null)
                    {
                        var rating = await db.One<decimal?>(
                            "SELECT AVG(Rating) FROM Reviews WHERE HotelId=@Id",
                            new { h.Id }
                        );
                        var popularity = await db.One<int>(
                            "SELECT COUNT(*) FROM Bookings WHERE HotelId=@Id AND Status IN ('Confirmed','Checked-in','Checked-out')",
                            new { h.Id }
                        );
                        results.Add(
                            new
                            {
                                hotel = h,
                                price = min.Value,
                                available,
                                rating,
                                popularity,
                            }
                        );
                    }
                }
                return Results.Ok(
                    sort switch
                    {
                        "price-desc" => results.OrderByDescending(x => ((dynamic)x).price),
                        "rating" => results.OrderByDescending(x => ((dynamic)x).rating),
                        "popular" => results.OrderByDescending(x => ((dynamic)x).popularity),
                        _ => results.OrderBy(x => ((dynamic)x).price),
                    }
                );
            }
        );
        app.MapGet(
            "/api/hotels/{slug}",
            async (string slug, string? checkIn, string? checkOut, Database db, Inventory inv) =>
            {
                var h = await db.One<Hotel>(
                    "SELECT * FROM Hotels WHERE Slug=@slug AND Status='Active'",
                    new { slug }
                ) ?? throw new ApiException(404, "Hotel tidak ditemukan.");
                var start = DateTime.TryParse(checkIn, out var si) ? si.Date : Security.Today(h);
                var end = DateTime.TryParse(checkOut, out var so) ? so.Date : start.AddDays(1);
                Inventory.Dates(start, end, h);
                var list = new List<object>();
                foreach (
                    var t in await db.All<RoomType>(
                        "SELECT * FROM RoomTypes WHERE HotelId=@Id",
                        new { h.Id }
                    )
                )
                {
                    var available = await inv.Available(t.Id, start, end);
                    PriceQuote? quote =
                        available > 0
                            ? await inv.Quote(new(h.Id, start, end, 1, 0, [new(t.Id, 1)]))
                            : null;
                    list.Add(
                        new
                        {
                            roomType = t,
                            available,
                            quote,
                            ratePlans = await db.All<RatePlan>(
                                "SELECT * FROM RatePlans WHERE RoomTypeId=@Id AND Active=TRUE",
                                new { t.Id }
                            ),
                        }
                    );
                }
                return Results.Ok(
                    new
                    {
                        hotel = h,
                        roomTypes = list,
                        reviews = await db.Rows(
                            "SELECT r.Rating,r.Comment,r.CreatedAt,u.Name FROM Reviews r JOIN Users u ON u.Id=r.UserId WHERE HotelId=@Id ORDER BY r.Id DESC LIMIT 50",
                            new { h.Id }
                        ),
                    }
                );
            }
        );
        app.MapPost("/api/quotes", async (QuoteInput q, Inventory inv) =>
            Results.Ok(await inv.Quote(q))
        );
        app.MapPost(
            "/api/reviews/{bookingId:long}",
            async (long bookingId, ReviewInput r, HttpContext c, Database db) =>
            {
                var u = Security.Current(c);
                var b = await db.One<Booking>(
                    "SELECT * FROM Bookings WHERE Id=@bookingId AND UserId=@Id AND Status='Checked-out'",
                    new { bookingId, u.Id }
                ) ?? throw new ApiException(403, "Ulasan hanya tersedia setelah Anda menginap.");
                if (r.Rating < 1 || r.Rating > 5)
                    throw new ApiException(400, "Rating 1–5.");
                await db.Exec(
                    "INSERT INTO Reviews(BookingId,UserId,HotelId,Rating,Comment,CreatedAt) VALUES(@bookingId,@Id,@HotelId,@Rating,@Comment,UTC_TIMESTAMP(6))",
                    new
                    {
                        bookingId,
                        u.Id,
                        b.HotelId,
                        r.Rating,
                        Comment = Security.Text(r.Comment, 2000),
                    }
                );
                return Results.Ok(new { message = "Terima kasih atas ulasan Anda." });
            }
        );
    }

    public sealed record ReviewInput(int Rating, string Comment);
}
