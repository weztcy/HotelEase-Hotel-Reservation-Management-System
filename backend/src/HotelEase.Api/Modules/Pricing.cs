using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public sealed class RatePlan
{
    public long Id { get; set; }
    public long RoomTypeId { get; set; }
    public string Name { get; set; } = "";
    public int CancellationHours { get; set; } = 24;
    public decimal AdjustmentPercent { get; set; }
    public bool Refundable { get; set; } = true;
    public bool Active { get; set; } = true;
}

public static class Pricing
{
    public static void MapPricing(this WebApplication app)
    {
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/rate-plans",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager", "FrontDesk");
                return Results.Ok(
                    await db.Rows(
                        "SELECT p.*,t.Name RoomTypeName FROM RatePlans p JOIN RoomTypes t ON t.Id=p.RoomTypeId WHERE t.HotelId=@hotelId ORDER BY p.Id",
                        new { hotelId }
                    )
                );
            }
        );
        app.MapPost(
            "/api/manage/hotels/{hotelId:long}/rate-plans",
            async (long hotelId, RatePlan p, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                Validate(p);
                if (
                    await db.One<int>(
                        "SELECT COUNT(*) FROM RoomTypes WHERE Id=@RoomTypeId AND HotelId=@hotelId",
                        new { p.RoomTypeId, hotelId }
                    ) != 1
                )
                    throw new ApiException(400, "Tipe kamar tidak valid.");
                var id = await db.Insert(
                    "INSERT INTO RatePlans(RoomTypeId,Name,CancellationHours,AdjustmentPercent,Refundable,Active) VALUES(@RoomTypeId,@Name,@CancellationHours,@AdjustmentPercent,@Refundable,@Active)",
                    p
                );
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "RatePlanCreated",
                    "RatePlan",
                    id,
                    p
                );
                return Results.Ok(new { id });
            }
        );
        app.MapPut(
            "/api/manage/hotels/{hotelId:long}/rate-plans/{id:long}",
            async (long hotelId, long id, RatePlan p, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                Validate(p);
                await db.Begin(hotelId);
                var before = await db.One<RatePlan>(
                    "SELECT p.* FROM RatePlans p JOIN RoomTypes t ON t.Id=p.RoomTypeId WHERE p.Id=@id AND t.HotelId=@hotelId",
                    new { id, hotelId }
                ) ?? throw new ApiException(404, "Rate plan tidak ditemukan.");
                if (p.RoomTypeId != before.RoomTypeId)
                    throw new ApiException(
                        400,
                        "Tipe kamar pada rate plan tidak dapat dipindahkan."
                    );
                p.Id = id;
                await db.Exec(
                    "UPDATE RatePlans SET Name=@Name,CancellationHours=@CancellationHours,AdjustmentPercent=@AdjustmentPercent,Refundable=@Refundable,Active=@Active WHERE Id=@Id",
                    p
                );
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "RatePlanUpdated",
                    "RatePlan",
                    id,
                    new { before, after = p }
                );
                await db.Commit();
                return Results.Ok(new { message = "Rate plan disimpan." });
            }
        );
    }

    static void Validate(RatePlan p)
    {
        Security.Text(p.Name, 100);
        if (
            p.CancellationHours < 0
            || p.CancellationHours > 8760
            || p.AdjustmentPercent < -90
            || p.AdjustmentPercent > 200
        )
            throw new ApiException(
                400,
                "Penyesuaian harga -90% hingga 200%; batas pembatalan 0–8760 jam."
            );
    }
}
