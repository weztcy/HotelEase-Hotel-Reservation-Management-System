using System.Text;
using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public static class Reporting
{
    public static async Task<object> Report(Database db, long hotelId, DateTime start, DateTime end)
    {
        if (end < start || (end - start).Days > 366)
            throw new ApiException(400, "Periode laporan maksimal 367 hari.");
        var until = end.Date.AddDays(1);
        start = start.Date;
        var args = new
        {
            hotelId,
            start,
            until,
        };
        var h = (await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@hotelId", args))!;
        var today = Security.Today(h);
        var gross = await db.One<decimal>(
            "SELECT COALESCE(SUM(Amount),0) FROM Payments p JOIN Bookings b ON b.Id=p.BookingId WHERE b.HotelId=@hotelId AND p.PaidAt>=@start AND p.PaidAt<@until AND p.Status IN ('Paid','Refunded','Partially Refunded')",
            args
        );
        var refunds = await db.One<decimal>(
            "SELECT COALESCE(SUM(r.Amount),0) FROM Refunds r JOIN Payments p ON p.Id=r.PaymentId JOIN Bookings b ON b.Id=p.BookingId WHERE b.HotelId=@hotelId AND r.Status='Processed' AND r.ProcessedAt>=@start AND r.ProcessedAt<@until",
            args
        );
        var sold = await db.One<int>(
            "SELECT COALESCE(SUM(br.Quantity * DATEDIFF(LEAST(b.CheckOut,@until),GREATEST(b.CheckIn,@start))),0) FROM Bookings b JOIN BookingRooms br ON br.BookingId=b.Id WHERE b.HotelId=@hotelId AND b.CheckIn<@until AND b.CheckOut>@start AND b.Status IN ('Checked-in','Checked-out')",
            args
        );
        var denom = 0;
        for(var date = start; date < until; date = date.AddDays(1))
            denom += await db.One<int>("SELECT COUNT(*) FROM Rooms r WHERE r.HotelId=@hotelId AND COALESCE((SELECT h.Sellable FROM RoomInventoryHistory h WHERE h.RoomId=r.Id AND h.EffectiveDate<=@date ORDER BY h.EffectiveDate DESC LIMIT 1),FALSE)=TRUE", new { hotelId, date });
        var daily = await db.Rows(
            "SELECT DATE(p.PaidAt) Date,SUM(p.Amount) Amount FROM Payments p JOIN Bookings b ON b.Id=p.BookingId WHERE b.HotelId=@hotelId AND p.PaidAt>=@start AND p.PaidAt<@until AND p.Status IN ('Paid','Refunded','Partially Refunded') GROUP BY DATE(p.PaidAt) ORDER BY DATE(p.PaidAt)",
            args
        );
        var summary = await db.One<SummaryRow>(
            "SELECT COUNT(*) Reservations,COALESCE(SUM(CheckIn=@today AND Status IN ('Confirmed','Checked-in')),0) Arrivals,COALESCE(SUM(CheckOut=@today AND Status='Checked-in'),0) Departures FROM Bookings WHERE HotelId=@hotelId AND CheckIn<@until AND CheckOut>@start",
            new
            {
                hotelId,
                start,
                until,
                today,
            }
        );
        return new
        {
            start,
            end,
            grossCollected = gross,
            refunds,
            netCollected = gross - refunds,
            roomNightsSold = sold,
            availableRoomNights = denom,
            occupancy = denom > 0 ? decimal.Round(sold * 100m / denom, 1) : 0,
            summary,
            occupied = await db.One<int>(
                "SELECT COUNT(*) FROM Rooms WHERE HotelId=@hotelId AND Status='Occupied'",
                args
            ),
            ready = await db.One<int>(
                "SELECT COUNT(*) FROM Rooms WHERE HotelId=@hotelId AND Status='Ready' AND HousekeepingStatus='Inspected'",
                args
            ),
            statuses = await db.Rows(
                "SELECT Status,COUNT(*) Count FROM Bookings WHERE HotelId=@hotelId AND CreatedAt>=@start AND CreatedAt<@until GROUP BY Status",
                args
            ),
            daily,
            roomTypes = await db.Rows(
                "SELECT rt.Name,COALESCE(SUM(CASE WHEN n.StayDate IS NOT NULL THEN br.Quantity ELSE 0 END),0) RoomNights,COALESCE(SUM(n.Price*br.Quantity),0) Revenue FROM RoomTypes rt LEFT JOIN BookingRooms br ON br.RoomTypeId=rt.Id LEFT JOIN Bookings b ON b.Id=br.BookingId AND b.Status IN ('Checked-in','Checked-out') LEFT JOIN JSON_TABLE(br.PriceSnapshot,'$.Nights[*]' COLUMNS(StayDate DATE PATH '$.Date',Price DECIMAL(18,0) PATH '$.Price')) n ON b.Id IS NOT NULL AND n.StayDate>=@start AND n.StayDate<@until WHERE rt.HotelId=@hotelId GROUP BY rt.Id,rt.Name",
                args
            ),
            payments = await db.Rows(
                "SELECT p.Provider,p.Status,COUNT(*) Count,SUM(p.Amount) Amount FROM Payments p JOIN Bookings b ON b.Id=p.BookingId WHERE b.HotelId=@hotelId AND p.CreatedAt>=@start AND p.CreatedAt<@until GROUP BY p.Provider,p.Status",
                args
            ),
            components = await db.Rows(
                "SELECT COALESCE(SUM(b.Subtotal),0) Subtotal,COALESCE(SUM(b.Tax),0) Tax,COALESCE(SUM(b.Service),0) Service,COALESCE(SUM(b.ExtraFee),0) ExtraFee FROM Bookings b JOIN Payments p ON p.BookingId=b.Id WHERE b.HotelId=@hotelId AND p.PaidAt>=@start AND p.PaidAt<@until AND p.Status IN ('Paid','Refunded','Partially Refunded')",
                args
            ),
        };
    }

    public sealed class SummaryRow
    {
        public int Reservations { get; set; }
        public int Arrivals { get; set; }
        public int Departures { get; set; }
    }

    public static void MapReporting(this WebApplication app)
    {
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/report",
            async (long hotelId, DateTime start, DateTime end, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                return Results.Ok(await Report(db, hotelId, start, end));
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/dashboard",
            async (long hotelId, HttpContext c, Database db) =>
            {
                var role = await Security.HotelRole(db, c, hotelId);
                var h = (
                    await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@hotelId", new { hotelId })
                )!;
                var today = Security.Today(h);
                return Results.Ok(
                    new
                    {
                        activities = await db.Rows(
                            "SELECT Action,EntityId,EntityType,CreatedAt FROM AuditLogs WHERE HotelId=@hotelId AND (@role<>'Housekeeping' OR EntityType='HousekeepingTask') AND Action IN ('BookingCreated','PaymentWebhook','CancellationRequested','CheckIn','CheckOut','HousekeepingUpdated') ORDER BY Id DESC LIMIT 5",
                            new { hotelId, role }
                        ),
                        date = today.ToString("yyyy-MM-dd"),
                        occupied = await db.One<int>(
                            "SELECT COUNT(*) FROM Rooms WHERE HotelId=@hotelId AND Status='Occupied'",
                            new { hotelId }
                        ),
                        ready = await db.One<int>(
                            "SELECT COUNT(*) FROM Rooms WHERE HotelId=@hotelId AND Status='Ready' AND HousekeepingStatus='Inspected'",
                            new { hotelId }
                        ),
                        arrivals = await db.One<int>(
                            "SELECT COUNT(*) FROM Bookings WHERE HotelId=@hotelId AND CheckIn=@today AND Status IN ('Confirmed','Checked-in')",
                            new { hotelId, today }
                        ),
                        departures = await db.One<int>(
                            "SELECT COUNT(*) FROM Bookings WHERE HotelId=@hotelId AND CheckOut=@today AND Status='Checked-in'",
                            new { hotelId, today }
                        ),
                        cleaning = await db.One<int>(
                            "SELECT COUNT(*) FROM HousekeepingTasks WHERE HotelId=@hotelId AND Status<>'Inspected'",
                            new { hotelId }
                        ),
                    }
                );
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/report.csv",
            async (long hotelId, DateTime start, DateTime end, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                var report = await Report(db, hotelId, start, end);
                using var json = System.Text.Json.JsonDocument.Parse(
                    System.Text.Json.JsonSerializer.Serialize(report)
                );
                var csv = new StringBuilder("Metric,Value\r\n");
                foreach (var prop in json.RootElement.EnumerateObject())
                    if (
                        prop.Value.ValueKind
                        is System.Text.Json.JsonValueKind.Number
                            or System.Text.Json.JsonValueKind.String
                    )
                        csv.Append('"')
                            .Append(prop.Name)
                            .Append("\",\"")
                            .Append(prop.Value.ToString().Replace("\"", "\"\""))
                            .Append("\"\r\n");
                return Results.File(
                    Encoding.UTF8.GetBytes("\uFEFF" + csv),
                    "text/csv",
                    $"hotelease-report-{hotelId}.csv"
                );
            }
        );
    }
}
