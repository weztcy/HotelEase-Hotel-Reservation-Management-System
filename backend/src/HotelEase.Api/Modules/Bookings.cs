using System.Text.Json;
using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public static class Bookings
{
    public sealed record ReasonInput(string Reason);

    public sealed record DecisionInput(bool Approve, string Reason);

    public sealed record CheckInInput(long[] RoomIds, string IdentityReference);

    public static async Task<Booking> Access(
        Database db,
        HttpContext c,
        long id,
        params string[] staffRoles
    )
    {
        var u = Security.Current(c);
        var b = await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id })
            ?? throw new ApiException(404, "Reservasi tidak ditemukan.");
        if (u.Id != b.UserId)
            await Security.HotelRole(
                db,
                c,
                b.HotelId,
                staffRoles.Length > 0 ? staffRoles : ["Manager", "FrontDesk"]
            );
        return b;
    }

    public static async Task<object> Detail(Database db, Booking b) =>
        new
        {
            booking = b,
            hotel = await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@HotelId", b),
            items = await db.Rows(
                "SELECT br.*,rt.Name,rt.Capacity FROM BookingRooms br JOIN RoomTypes rt ON rt.Id=br.RoomTypeId WHERE BookingId=@Id",
                b
            ),
            guests = await db.Rows(
                "SELECT g.* FROM Guests g JOIN BookingRooms br ON br.Id=g.BookingRoomId WHERE br.BookingId=@Id",
                b
            ),
            payments = await db.Rows("SELECT * FROM Payments WHERE BookingId=@Id", b),
            refunds = await db.Rows(
                "SELECT r.* FROM Refunds r JOIN Payments p ON p.Id=r.PaymentId WHERE p.BookingId=@Id",
                b
            ),
            changes = await db.Rows(
                "SELECT * FROM BookingChangeRequests WHERE BookingId=@Id ORDER BY Id DESC",
                b
            ),
            assignments = await db.Rows(
                "SELECT r.Id,r.Number,r.RoomTypeId FROM RoomAssignments a JOIN Rooms r ON r.Id=a.RoomId WHERE a.BookingId=@Id",
                b
            ),
        };

    public static void MapBookings(this WebApplication app)
    {
        app.MapPost(
            "/api/bookings",
            async (BookingInput r, HttpContext c, Database db, Inventory inv) =>
            {
                var u = Security.Current(c);
                var customerId = u.Id;
                if (r.CustomerId != null)
                {
                    await Security.HotelRole(db, c, r.HotelId, "Manager", "FrontDesk");
                    if (
                        await db.One<int>(
                            "SELECT COUNT(*) FROM Users WHERE Id=@id AND Active=TRUE AND Role='Customer'",
                            new { id = r.CustomerId }
                        ) != 1
                    )
                        throw new ApiException(400, "Pelanggan tidak ditemukan.");
                    customerId = r.CustomerId.Value;
                }
                Security.Text(r.GuestName, 120);
                Security.Email(r.Email);
                Security.Text(r.Phone, 40);
                if (r.Notes.Length > 2000)
                    throw new ApiException(400, "Catatan terlalu panjang.");
                await db.Begin(r.HotelId);
                await inv.Expire(r.HotelId);
                var quote = await inv.Quote(
                    new(
                        r.HotelId,
                        r.CheckIn,
                        r.CheckOut,
                        r.Adults,
                        r.Children,
                        r.Items.Select(x => new Selection(x.RoomTypeId, x.Quantity, x.RatePlanId))
                            .ToArray()
                    )
                );
                foreach (var item in r.Items)
                {
                    if (
                        item.Guests.Length != item.Quantity
                        || item.Guests.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 120)
                    )
                        throw new ApiException(400, "Isi satu nama tamu utama untuk setiap kamar.");
                }
                int hold = await db.One<int>(
                    "SELECT CAST(SettingValue AS SIGNED) FROM Settings WHERE SettingKey='HoldMinutes'"
                );
                var expires = DateTime.UtcNow.AddMinutes(hold);
                var id = await db.Insert(
                    "INSERT INTO Bookings(UserId,HotelId,CheckIn,CheckOut,Adults,Children,GuestName,Email,Phone,Notes,Status,Subtotal,Tax,Service,ExtraFee,Discount,Total,CancellationHours,ExpiresAt,CreatedAt,CancellationReason) VALUES(@customerId,@HotelId,@CheckIn,@CheckOut,@Adults,@Children,@GuestName,@Email,@Phone,@Notes,'Pending Payment',@Subtotal,@Tax,@Service,@ExtraFee,0,@Total,@CancellationHours,@expires,UTC_TIMESTAMP(6),'')",
                    new
                    {
                        customerId,
                        r.HotelId,
                        r.CheckIn,
                        r.CheckOut,
                        r.Adults,
                        r.Children,
                        r.GuestName,
                        r.Email,
                        r.Phone,
                        r.Notes,
                        quote.Subtotal,
                        quote.Tax,
                        quote.Service,
                        quote.ExtraFee,
                        quote.Total,
                        quote.CancellationHours,
                        expires,
                    }
                );
                foreach (var line in quote.Items)
                {
                    var lineId = await db.Insert(
                        "INSERT INTO BookingRooms(BookingId,RoomTypeId,Quantity,PriceSnapshot) VALUES(@id,@RoomTypeId,@Quantity,@snapshot)",
                        new
                        {
                            id,
                            line.RoomTypeId,
                            line.Quantity,
                            snapshot = JsonSerializer.Serialize(line),
                        }
                    );
                    foreach (
                        var guest in r.Items.Single(x => x.RoomTypeId == line.RoomTypeId).Guests
                    )
                        await db.Exec(
                            "INSERT INTO Guests(BookingRoomId,Name) VALUES(@lineId,@guest)",
                            new { lineId, guest }
                        );
                }
                await db.Notify(
                    customerId,
                    r.HotelId,
                    "Reservasi menunggu pembayaran",
                    $"Reservasi #{id}. Total Rp {quote.Total:N0}. Bayar sebelum {expires:O} (UTC)."
                );
                await db.Audit(u.Id, r.HotelId, "BookingCreated", "Booking", id, quote);
                await db.Commit();
                return Results.Created(
                    $"/api/bookings/{id}",
                    await Detail(
                        db,
                        (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!
                    )
                );
            }
        );
        app.MapGet("/api/account/bookings", async (HttpContext c, Database db) =>
            await db.Rows(
                "SELECT b.*,h.Name HotelName,h.City,h.Photos FROM Bookings b JOIN Hotels h ON h.Id=b.HotelId WHERE UserId=@Id ORDER BY b.Id DESC",
                new { Security.Current(c).Id }
            )
        );
        app.MapGet(
            "/api/bookings/{id:long}",
            async (long id, HttpContext c, Database db, Inventory inv) =>
            {
                var b = await Access(db, c, id);
                await db.Begin(b.HotelId);
                await inv.Expire(b.HotelId);
                await db.Commit();
                return Results.Ok(
                    await Detail(
                        db,
                        (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!
                    )
                );
            }
        );
        app.MapGet("/api/booking-code/{code}", async (string code, HttpContext c, Database db) =>
        {
            var b = await db.One<Booking>("SELECT * FROM Bookings WHERE Code=@code", new { code })
                ?? throw new ApiException(404, "Kode booking tidak ditemukan.");
            await Access(db, c, b.Id);
            return Results.Ok(await Detail(db, b));
        });
        app.MapPost(
            "/api/bookings/{id:long}/cancel",
            async (long id, ReasonInput r, HttpContext c, Database db) =>
            {
                var b = await Access(db, c, id);
                await db.Begin(b.HotelId);
                b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!;
                var h = (await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@HotelId", b))!;
                var reason = Security.Text(r.Reason, 2000);
                if (b.Status != "Pending Payment" && b.Status != "Confirmed")
                    throw new ApiException(
                        409,
                        "Reservasi tidak dapat dibatalkan pada status ini."
                    );
                if (
                    b.Status == "Confirmed"
                    && (
                        b.CancellationHours < 0
                        || Security.LocalNow(h)
                            > b.CheckIn.Add(TimeSpan.Parse(h.CheckInTime))
                                .AddHours(-b.CancellationHours)
                    )
                )
                    throw new ApiException(
                        400,
                        "Batas pembatalan gratis telah lewat. Hubungi hotel."
                    );
                var status = b.Status == "Pending Payment" ? "Cancelled" : "Cancellation Requested";
                await db.Exec(
                    "UPDATE Bookings SET Status=@status,CancellationReason=@reason WHERE Id=@id; UPDATE Payments SET Status='Failed' WHERE BookingId=@id AND Status='Pending'",
                    new
                    {
                        status,
                        reason,
                        id,
                    }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "CancellationRequested",
                    "Booking",
                    id,
                    new { reason, status }
                );
                await db.Notify(
                    b.UserId,
                    b.HotelId,
                    "Pembaruan pembatalan",
                    $"Reservasi #{id}: {status}."
                );
                await db.Commit();
                return Results.Ok(new { status });
            }
        );
        app.MapPost(
            "/api/manage/bookings/{id:long}/cancellation",
            async (long id, DecisionInput r, HttpContext c, Database db) =>
            {
                var b = await Access(db, c, id);
                await Security.HotelRole(db, c, b.HotelId, "Manager", "FrontDesk");
                await db.Begin(b.HotelId);
                b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!;
                if (b.Status != "Cancellation Requested")
                    throw new ApiException(409, "Tidak ada permintaan pembatalan.");
                var reason = Security.Text(r.Reason, 2000);
                var status = r.Approve ? "Cancelled" : "Confirmed";
                await db.Exec(
                    "UPDATE Bookings SET Status=@status WHERE Id=@id",
                    new { status, id }
                );
                if (r.Approve)
                {
                    var p = await db.One<Payment>(
                        "SELECT * FROM Payments WHERE BookingId=@id AND Status='Paid'",
                        new { id }
                    );
                    if (p != null)
                        await db.Exec(
                            "INSERT INTO Refunds(PaymentId,Amount,Status,Reference,Reason,CreatedAt) VALUES(@Id,@Amount,'Pending',@reference,@reason,UTC_TIMESTAMP(6))",
                            new
                            {
                                p.Id,
                                p.Amount,
                                reference = "RF-" + Security.Token()[..20],
                                reason,
                            }
                        );
                }
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "CancellationDecision",
                    "Booking",
                    id,
                    new { r.Approve, reason }
                );
                await db.Notify(
                    b.UserId,
                    b.HotelId,
                    "Keputusan pembatalan",
                    $"Reservasi #{id}: {status}. Refund diproses secara terpisah."
                );
                await db.Commit();
                return Results.Ok(new { status });
            }
        );
        app.MapPost(
            "/api/manage/bookings/{id:long}/check-in",
            async (long id, CheckInInput r, HttpContext c, Database db) =>
            {
                var b = await Access(db, c, id);
                await Security.HotelRole(db, c, b.HotelId, "Manager", "FrontDesk");
                await db.Begin(b.HotelId);
                b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!;
                var h = (await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@HotelId", b))!;
                if (
                    b.Status != "Confirmed"
                    || await db.One<int>(
                        "SELECT COUNT(*) FROM Payments WHERE BookingId=@id AND Status='Paid'",
                        new { id }
                    ) != 1
                )
                    throw new ApiException(
                        409,
                        "Check-in memerlukan reservasi terkonfirmasi dan pembayaran lunas."
                    );
                if (
                    Security.Today(h) != b.CheckIn.Date
                    || Security.LocalNow(h).TimeOfDay < TimeSpan.Parse(h.CheckInTime)
                )
                    throw new ApiException(
                        400,
                        "Check-in hanya pada tanggal kedatangan setelah jam check-in hotel."
                    );
                var identity = Security.Text(r.IdentityReference, 160);
                var lines = (
                    await db.Rows(
                        "SELECT RoomTypeId,Quantity FROM BookingRooms WHERE BookingId=@id",
                        new { id }
                    )
                ).ToArray();
                if (
                    r.RoomIds.Length != r.RoomIds.Distinct().Count()
                    || r.RoomIds.Length != lines.Sum(x => (int)x.Quantity)
                )
                    throw new ApiException(400, "Pilih unit unik untuk setiap kamar yang dipesan.");
                var rooms = (
                    await db.All<Room>(
                        "SELECT * FROM Rooms WHERE HotelId=@HotelId AND Id IN @ids",
                        new { b.HotelId, ids = r.RoomIds }
                    )
                ).ToArray();
                if (
                    rooms.Length != r.RoomIds.Length
                    || rooms.Any(x => x.Status != "Ready" || x.HousekeepingStatus != "Inspected")
                )
                    throw new ApiException(409, "Kamar belum siap atau belum lolos inspeksi.");
                foreach (var line in lines)
                    if (
                        rooms.Count(x => x.RoomTypeId == (long)line.RoomTypeId)
                        != (int)line.Quantity
                    )
                        throw new ApiException(400, "Unit tidak sesuai tipe kamar.");
                foreach (var room in rooms)
                {
                    if (
                        await db.One<int>(
                            "SELECT COUNT(*) FROM RoomAssignments a JOIN Bookings b ON b.Id=a.BookingId WHERE a.RoomId=@Id AND b.Status IN ('Confirmed','Checked-in') AND b.CheckIn<@CheckOut AND b.CheckOut>@CheckIn",
                            new
                            {
                                room.Id,
                                b.CheckIn,
                                b.CheckOut,
                            }
                        ) > 0
                    )
                        throw new ApiException(409, "Unit telah dialokasikan.");
                    await db.Exec(
                        "INSERT INTO RoomAssignments(BookingId,RoomId,AssignedAt) VALUES(@id,@roomId,UTC_TIMESTAMP(6)); UPDATE Rooms SET Status='Occupied' WHERE Id=@roomId",
                        new { id, roomId = room.Id }
                    );
                }
                await db.Exec(
                    "UPDATE Bookings SET Status='Checked-in',CheckedInAt=UTC_TIMESTAMP(6),IdentityReference=@identity WHERE Id=@id",
                    new { id, identity }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "CheckIn",
                    "Booking",
                    id,
                    new { r.RoomIds, identityVerified = true }
                );
                await db.Commit();
                return Results.Ok(new { message = "Check-in berhasil." });
            }
        );
        app.MapPost(
            "/api/manage/bookings/{id:long}/check-out",
            async (long id, HttpContext c, Database db) =>
            {
                var b = await Access(db, c, id);
                await Security.HotelRole(db, c, b.HotelId, "Manager", "FrontDesk");
                await db.Begin(b.HotelId);
                b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!;
                if (b.Status != "Checked-in")
                    throw new ApiException(409, "Reservasi belum check-in.");
                if (
                    await db.One<int>(
                        "SELECT COUNT(*) FROM Payments WHERE BookingId=@id AND Status='Paid'",
                        new { id }
                    ) != 1
                )
                    throw new ApiException(409, "Tagihan belum lunas.");
                foreach (
                    var roomId in await db.All<long>(
                        "SELECT RoomId FROM RoomAssignments WHERE BookingId=@id",
                        new { id }
                    )
                )
                {
                    await db.Exec(
                        "UPDATE Rooms SET Status='Cleaning',HousekeepingStatus='To Clean' WHERE Id=@roomId; INSERT INTO HousekeepingTasks(HotelId,RoomId,Status,Notes,CreatedAt,UpdatedAt) VALUES(@HotelId,@roomId,'To Clean','Pembersihan setelah check-out',UTC_TIMESTAMP(6),UTC_TIMESTAMP(6))",
                        new { b.HotelId, roomId }
                    );
                }
                await db.Exec(
                    "UPDATE Bookings SET Status='Checked-out',CheckedOutAt=UTC_TIMESTAMP(6) WHERE Id=@id",
                    new { id }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "CheckOut",
                    "Booking",
                    id,
                    new { }
                );
                await db.Commit();
                return Results.Ok(
                    new { message = "Check-out berhasil. Tugas housekeeping dibuat." }
                );
            }
        );
        app.MapPost(
            "/api/manage/bookings/{id:long}/no-show",
            async (long id, ReasonInput r, HttpContext c, Database db) =>
            {
                var b = await Access(db, c, id);
                await Security.HotelRole(db, c, b.HotelId, "Manager", "FrontDesk");
                await db.Begin(b.HotelId);
                b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!;
                var h = (await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@HotelId", b))!;
                if (b.Status != "Confirmed" || Security.Today(h) < b.CheckOut)
                    throw new ApiException(
                        409,
                        "No-show hanya setelah periode menginap reservasi terkonfirmasi berakhir."
                    );
                await db.Exec("UPDATE Bookings SET Status='No-show' WHERE Id=@id", new { id });
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "NoShow",
                    "Booking",
                    id,
                    new { reason = Security.Text(r.Reason, 2000) }
                );
                await db.Commit();
                return Results.Ok(new { message = "No-show dicatat." });
            }
        );
        app.MapPut(
            "/api/manage/bookings/{id:long}/dates",
            async (long id, ChangeDatesInput r, HttpContext c, Database db, Inventory inv) =>
            {
                var b = await Access(db, c, id);
                await Security.HotelRole(db, c, b.HotelId, "Manager");
                await db.Begin(b.HotelId);
                b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!;
                if (b.Status != "Confirmed")
                    throw new ApiException(409, "Hanya reservasi terkonfirmasi dapat diubah.");
                var items = (
                    await db.Rows(
                        "SELECT RoomTypeId,Quantity,PriceSnapshot FROM BookingRooms WHERE BookingId=@id",
                        new { id }
                    )
                )
                    .Select(x => new Selection(
                        (long)x.RoomTypeId,
                        (int)x.Quantity,
                        GetPlan((string)x.PriceSnapshot)
                    ))
                    .ToArray();
                var quote = await inv.Quote(
                    new(b.HotelId, r.CheckIn, r.CheckOut, b.Adults, b.Children, items),
                    id
                );
                if (quote.Total != b.Total)
                    throw new ApiException(
                        409,
                        "Perubahan menghasilkan harga berbeda; batalkan dan pesan ulang untuk menjaga konsistensi pembayaran."
                    );
                await db.Exec(
                    "UPDATE Bookings SET CheckIn=@CheckIn,CheckOut=@CheckOut WHERE Id=@id",
                    new
                    {
                        r.CheckIn,
                        r.CheckOut,
                        id,
                    }
                );
                foreach (var line in quote.Items)
                    await db.Exec(
                        "UPDATE BookingRooms SET PriceSnapshot=@snapshot WHERE BookingId=@id AND RoomTypeId=@RoomTypeId",
                        new
                        {
                            id,
                            line.RoomTypeId,
                            snapshot = JsonSerializer.Serialize(line),
                        }
                    );
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "BookingDatesChanged",
                    "Booking",
                    id,
                    new
                    {
                        r.CheckIn,
                        r.CheckOut,
                        reason = Security.Text(r.Reason, 2000),
                    }
                );
                await db.Commit();
                return Results.Ok(new { message = "Tanggal diperbarui." });
            }
        );
    }

    static long? GetPlan(string snapshot)
    {
        using var j = JsonDocument.Parse(snapshot);
        return
            j.RootElement.TryGetProperty("RatePlanId", out var id)
            && id.ValueKind == JsonValueKind.Number
            ? id.GetInt64()
            : null;
    }

    public sealed record ChangeDatesInput(DateTime CheckIn, DateTime CheckOut, string Reason);
}
