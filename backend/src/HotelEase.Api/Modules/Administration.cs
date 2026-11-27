using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public static class Administration
{
    public sealed record StatusInput(string Status, string Reason);

    public sealed record ActiveInput(bool Active, string Reason);

    public sealed record SettingsInput(int HoldMinutes, string Reason);

    public static void MapAdministration(this WebApplication app)
    {
        app.MapGet("/api/admin/dashboard", async (HttpContext c, Database db) =>
        {
            Security.Admin(c);
            return Results.Ok(
                new
                {
                    hotels = await db.One<int>("SELECT COUNT(*) FROM Hotels"),
                    customers = await db.One<int>(
                        "SELECT COUNT(*) FROM Users WHERE Role='Customer'"
                    ),
                    bookings = await db.One<int>("SELECT COUNT(*) FROM Bookings"),
                    pendingHotels = await db.One<int>(
                        "SELECT COUNT(*) FROM Hotels WHERE Status='Pending Review'"
                    ),
                    netCollected = await db.One<decimal>(
                        "SELECT COALESCE((SELECT SUM(Amount) FROM Payments WHERE Status IN ('Paid','Refunded','Partially Refunded')),0)-COALESCE((SELECT SUM(Amount) FROM Refunds WHERE Status='Processed'),0)"
                    ),
                }
            );
        });
        app.MapGet("/api/admin/hotels", async (HttpContext c, Database db) =>
        {
            Security.Admin(c);
            return Results.Ok(await db.All<Hotel>("SELECT * FROM Hotels ORDER BY Id DESC"));
        });
        app.MapPut(
            "/api/admin/hotels/{id:long}/status",
            async (long id, StatusInput r, HttpContext c, Database db) =>
            {
                var u = Security.Admin(c);
                if (!new[] { "Active", "Rejected", "Suspended" }.Contains(r.Status))
                    throw new ApiException(400, "Status tidak valid.");
                var reason = Security.Text(r.Reason, 2000);
                await db.Begin(id);
                var before = await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@id", new { id })
                    ?? throw new ApiException(404, "Hotel tidak ditemukan.");
                if (r.Status == "Active")
                {
                    Management.ValidateHotel(before);
                    if (
                        await db.One<int>(
                            "SELECT COUNT(*) FROM Rooms WHERE HotelId=@id",
                            new { id }
                        ) == 0
                    )
                        throw new ApiException(400, "Hotel belum memiliki unit kamar.");
                }
                await db.Exec(
                    "UPDATE Hotels SET Status=@Status WHERE Id=@id",
                    new { r.Status, id }
                );
                await db.Audit(
                    u.Id,
                    id,
                    "HotelModerated",
                    "Hotel",
                    id,
                    new
                    {
                        before = before.Status,
                        after = r.Status,
                        reason,
                    }
                );
                await db.Commit();
                return Results.Ok(new { message = "Status publikasi diperbarui." });
            }
        );
        app.MapGet("/api/admin/users", async (string? q, HttpContext c, Database db) =>
        {
            Security.Admin(c);
            return Results.Ok(
                await db.All<User>(
                    "SELECT * FROM Users WHERE Name LIKE @q OR Email LIKE @q ORDER BY Id DESC LIMIT 500",
                    new { q = "%" + (q ?? "") + "%" }
                )
            );
        });
        app.MapPut(
            "/api/admin/users/{id:long}/status",
            async (long id, ActiveInput r, HttpContext c, Database db) =>
            {
                var u = Security.Admin(c);
                if (id == u.Id)
                    throw new ApiException(400, "Anda tidak dapat menonaktifkan akun sendiri.");
                var reason = Security.Text(r.Reason, 2000);
                var before = await db.One<User>("SELECT * FROM Users WHERE Id=@id", new { id })
                    ?? throw new ApiException(404, "Akun tidak ditemukan.");
                await db.Exec(
                    "UPDATE Users SET Active=@Active WHERE Id=@id; DELETE FROM Sessions WHERE UserId=@id",
                    new { r.Active, id }
                );
                await db.Audit(
                    u.Id,
                    null,
                    "UserStatusChanged",
                    "User",
                    id,
                    new
                    {
                        before = before.Active,
                        after = r.Active,
                        reason,
                    }
                );
                return Results.Ok(new { message = "Status akun diperbarui." });
            }
        );
        app.MapGet("/api/admin/managers", async (HttpContext c, Database db) =>
        {
            Security.Admin(c);
            return Results.Ok(
                await db.Rows(
                    "SELECT u.Id,u.Name,u.Email,h.Name HotelName,h.Id HotelId,hu.Role,hu.Active FROM HotelUsers hu JOIN Users u ON u.Id=hu.UserId JOIN Hotels h ON h.Id=hu.HotelId ORDER BY h.Id,u.Id"
                )
            );
        });
        app.MapGet("/api/admin/bookings", async (HttpContext c, Database db) =>
        {
            Security.Admin(c);
            return Results.Ok(
                await db.Rows(
                    "SELECT b.*,h.Name HotelName FROM Bookings b JOIN Hotels h ON h.Id=b.HotelId ORDER BY b.Id DESC LIMIT 500"
                )
            );
        });
        app.MapGet("/api/admin/payments", async (HttpContext c, Database db) =>
        {
            Security.Admin(c);
            return Results.Ok(
                new
                {
                    payments = await db.Rows(
                        "SELECT p.*,b.HotelId,b.Code FROM Payments p JOIN Bookings b ON b.Id=p.BookingId ORDER BY p.Id DESC LIMIT 500"
                    ),
                    refunds = await db.Rows(
                        "SELECT r.*,b.HotelId,b.Code FROM Refunds r JOIN Payments p ON p.Id=r.PaymentId JOIN Bookings b ON b.Id=p.BookingId ORDER BY r.Id DESC LIMIT 500"
                    ),
                }
            );
        });
        app.MapGet(
            "/api/admin/audit-logs",
            async (long? hotelId, string? action, HttpContext c, Database db) =>
            {
                Security.Admin(c);
                return Results.Ok(
                    await db.Rows(
                        "SELECT a.*,u.Name ActorName FROM AuditLogs a LEFT JOIN Users u ON u.Id=a.ActorId WHERE (@hotelId IS NULL OR a.HotelId=@hotelId) AND (@action='' OR a.Action LIKE @query) ORDER BY a.Id DESC LIMIT 500",
                        new
                        {
                            hotelId,
                            action = action ?? "",
                            query = "%" + (action ?? "") + "%",
                        }
                    )
                );
            }
        );
        app.MapGet("/api/admin/settings", async (HttpContext c, Database db) =>
        {
            Security.Admin(c);
            return Results.Ok(
                new
                {
                    holdMinutes = await db.One<int>(
                        "SELECT CAST(SettingValue AS SIGNED) FROM Settings WHERE SettingKey='HoldMinutes'"
                    ),
                }
            );
        });
        app.MapPut("/api/admin/settings", async (SettingsInput r, HttpContext c, Database db) =>
        {
            var u = Security.Admin(c);
            if (r.HoldMinutes < 5 || r.HoldMinutes > 60)
                throw new ApiException(400, "Batas pembayaran 5–60 menit.");
            var reason = Security.Text(r.Reason, 2000);
            var before = await db.One<string>(
                "SELECT SettingValue FROM Settings WHERE SettingKey='HoldMinutes'"
            );
            await db.Exec(
                "UPDATE Settings SET SettingValue=@value WHERE SettingKey='HoldMinutes'",
                new { value = r.HoldMinutes.ToString() }
            );
            await db.Audit(
                u.Id,
                null,
                "SettingsUpdated",
                "Settings",
                0,
                new
                {
                    before,
                    after = r.HoldMinutes,
                    reason,
                }
            );
            return Results.Ok(new { message = "Pengaturan disimpan." });
        });
    }
}
