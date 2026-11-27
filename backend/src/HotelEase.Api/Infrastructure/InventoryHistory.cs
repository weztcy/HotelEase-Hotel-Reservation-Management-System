using HotelEase.Api.Domain;
namespace HotelEase.Api.Infrastructure;

public static class InventoryHistory
{
    public static async Task Record(Database db, long hotelId, long roomId, bool sellable)
    {
        var hotel = await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@hotelId", new { hotelId }) ?? throw new ApiException(404, "Hotel tidak ditemukan.");
        await db.Exec("INSERT INTO RoomInventoryHistory(RoomId,EffectiveDate,Sellable) VALUES(@roomId,@date,@sellable) ON DUPLICATE KEY UPDATE Sellable=@sellable", new { roomId, date = Security.Today(hotel), sellable });
    }

    public static async Task Initialize(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Database>();
        foreach (var room in await db.All<Room>("SELECT r.* FROM Rooms r WHERE NOT EXISTS (SELECT 1 FROM RoomInventoryHistory h WHERE h.RoomId=r.Id)"))
            await Record(db, room.HotelId, room.Id, room.Status is not "Maintenance" and not "Out of Order");
    }
}
