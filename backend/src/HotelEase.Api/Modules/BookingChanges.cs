using System.Text.Json;
using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public static class BookingChanges
{
    public sealed record ChangeInput(
        DateTime CheckIn,
        DateTime CheckOut,
        Selection[] Items,
        string Reason
    );

    public sealed class ChangeRow
    {
        public long Id { get; set; }
        public long BookingId { get; set; }
        public string ProposedData { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public static void MapBookingChanges(this WebApplication app)
    {
        app.MapPost(
            "/api/bookings/{id:long}/change-requests",
            async (long id, ChangeInput r, HttpContext c, Database db, Inventory inv) =>
            {
                var b = await Bookings.Access(db, c, id);
                await db.Begin(b.HotelId);
                b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!;
                if (b.Status != "Confirmed" || b.CancellationHours < 0)
                    throw new ApiException(
                        409,
                        "Permintaan perubahan hanya untuk reservasi terkonfirmasi refundable."
                    );
                var reason = Security.Text(r.Reason, 2000);
                var old = (
                    await db.All<long>(
                        "SELECT RoomTypeId FROM BookingRooms WHERE BookingId=@id",
                        new { id }
                    )
                )
                    .Order()
                    .ToArray();
                if (!old.SequenceEqual(r.Items.Select(x => x.RoomTypeId).Order()))
                    throw new ApiException(
                        400,
                        "Perubahan hanya dapat memakai tipe kamar yang sama."
                    );
                var quote = await inv.Quote(
                    new(b.HotelId, r.CheckIn, r.CheckOut, b.Adults, b.Children, r.Items),
                    id
                );
                if (
                    await db.One<int>(
                        "SELECT COUNT(*) FROM BookingChangeRequests WHERE BookingId=@id AND Status='Pending'",
                        new { id }
                    ) > 0
                )
                    throw new ApiException(
                        409,
                        "Masih ada permintaan perubahan yang menunggu keputusan."
                    );
                var requestId = await db.Insert(
                    "INSERT INTO BookingChangeRequests(BookingId,ProposedData,Reason,Status,CreatedAt) VALUES(@id,@data,@reason,'Pending',UTC_TIMESTAMP(6))",
                    new
                    {
                        id,
                        data = JsonSerializer.Serialize(r),
                        reason,
                    }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "BookingChangeRequested",
                    "Booking",
                    id,
                    new
                    {
                        requestId,
                        proposal = r,
                        quote,
                    }
                );
                await db.Notify(
                    b.UserId,
                    b.HotelId,
                    "Permintaan perubahan reservasi",
                    $"Permintaan #{requestId} sedang ditinjau hotel. Reservasi asli tetap berlaku sampai disetujui."
                );
                await db.Commit();
                return Results.Ok(
                    new
                    {
                        id = requestId,
                        quote,
                        message = "Permintaan perubahan dikirim. Reservasi asli tetap berlaku.",
                    }
                );
            }
        );
        app.MapPost(
            "/api/manage/bookings/{id:long}/change-requests/{requestId:long}/decision",
            async (
                long id,
                long requestId,
                Bookings.DecisionInput r,
                HttpContext c,
                Database db,
                Inventory inv
            ) =>
            {
                var b = await Bookings.Access(db, c, id);
                await Security.HotelRole(db, c, b.HotelId, "Manager");
                await db.Begin(b.HotelId);
                b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!;
                var request = await db.One<ChangeRow>(
                    "SELECT * FROM BookingChangeRequests WHERE Id=@requestId AND BookingId=@id",
                    new { requestId, id }
                ) ?? throw new ApiException(404, "Permintaan tidak ditemukan.");
                if (request.Status != "Pending" || b.Status != "Confirmed")
                    throw new ApiException(409, "Permintaan tidak dapat diproses pada status ini.");
                var reason = Security.Text(r.Reason, 2000);
                if (r.Approve)
                {
                    var proposal = JsonSerializer.Deserialize<ChangeInput>(request.ProposedData)!;
                    var quote = await inv.Quote(
                        new(
                            b.HotelId,
                            proposal.CheckIn,
                            proposal.CheckOut,
                            b.Adults,
                            b.Children,
                            proposal.Items
                        ),
                        id
                    );
                    if (quote.Total != b.Total)
                        throw new ApiException(
                            409,
                            "Harga berbeda dari pembayaran tersimpan. Tolak perubahan dan arahkan pelanggan membatalkan/memesan ulang sesuai kebijakan."
                        );
                    foreach (var line in quote.Items)
                    {
                        var lineId = await db.One<long>(
                            "SELECT Id FROM BookingRooms WHERE BookingId=@id AND RoomTypeId=@RoomTypeId",
                            new { id, line.RoomTypeId }
                        );
                        await db.Exec(
                            "UPDATE BookingRooms SET Quantity=@Quantity,PriceSnapshot=@snapshot WHERE Id=@lineId",
                            new
                            {
                                line.Quantity,
                                snapshot = JsonSerializer.Serialize(line),
                                lineId,
                            }
                        );
                        var count = await db.One<int>(
                            "SELECT COUNT(*) FROM Guests WHERE BookingRoomId=@lineId",
                            new { lineId }
                        );
                        for (int n = count; n < line.Quantity; n++)
                            await db.Exec(
                                "INSERT INTO Guests(BookingRoomId,Name) VALUES(@lineId,@GuestName)",
                                new { lineId, b.GuestName }
                            );
                        if (count > line.Quantity)
                        {
                            var remove = (
                                await db.All<long>(
                                    "SELECT Id FROM Guests WHERE BookingRoomId=@lineId ORDER BY Id DESC LIMIT @limit",
                                    new { lineId, limit = count - line.Quantity }
                                )
                            ).ToArray();
                            await db.Exec("DELETE FROM Guests WHERE Id IN @remove", new { remove });
                        }
                    }
                    await db.Exec(
                        "UPDATE Bookings SET CheckIn=@CheckIn,CheckOut=@CheckOut,CancellationHours=@CancellationHours WHERE Id=@id",
                        new
                        {
                            proposal.CheckIn,
                            proposal.CheckOut,
                            quote.CancellationHours,
                            id,
                        }
                    );
                }
                var status = r.Approve ? "Approved" : "Rejected";
                await db.Exec(
                    "UPDATE BookingChangeRequests SET Status=@status,DecisionReason=@reason,DecidedBy=@actor,DecidedAt=UTC_TIMESTAMP(6) WHERE Id=@requestId",
                    new
                    {
                        status,
                        reason,
                        actor = Security.Current(c).Id,
                        requestId,
                    }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "BookingChangeDecision",
                    "Booking",
                    id,
                    new
                    {
                        requestId,
                        status,
                        reason,
                        before = b,
                    }
                );
                await db.Notify(
                    b.UserId,
                    b.HotelId,
                    "Keputusan perubahan reservasi",
                    $"Permintaan #{requestId}: {status}. {reason}"
                );
                await db.Commit();
                return Results.Ok(new { message = "Keputusan perubahan dicatat." });
            }
        );
    }
}
