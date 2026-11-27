using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public static class Management
{
    public sealed record RoomInput(long RoomTypeId, string Number, string Status);

    public sealed record RateInput(long RoomTypeId, DateTime Start, DateTime End, decimal Price);

    public sealed record TaskInput(string Status, long? AssignedTo, string Notes);

    public sealed record StaffInput(
        string Name,
        string Email,
        string Phone,
        string Role,
        bool Active
    );

    public static void ValidateHotel(Hotel h)
    {
        Security.Text(h.Name, 160);
        Security.Text(h.City, 120);
        Security.Text(h.Address, 2000);
        Security.Email(h.Email);
        Security.Text(h.Phone, 40);
        Security.Text(h.Description, 10000);
        if (
            !System.Text.RegularExpressions.Regex.IsMatch(h.Slug, "^[a-z0-9]+(?:-[a-z0-9]+)*$")
            || h.Slug.Length > 180
        )
            throw new ApiException(400, "Slug hanya huruf kecil, angka, dan tanda hubung.");
        if (
            h.TaxPercent < 0
            || h.TaxPercent > 100
            || h.ServicePercent < 0
            || h.ServicePercent > 100
            || h.ExtraFee < 0
            || h.CancellationHours < 0
            || h.CancellationHours > 8760
        )
            throw new ApiException(400, "Pajak, biaya, atau kebijakan tidak valid.");
        if (
            !TimeOnly.TryParseExact(h.CheckInTime, "HH:mm", out _)
            || !TimeOnly.TryParseExact(h.CheckOutTime, "HH:mm", out _)
        )
            throw new ApiException(400, "Jam harus berformat HH:mm.");
        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(h.Timezone);
        }
        catch
        {
            throw new ApiException(400, "Zona waktu tidak dikenali.");
        }
        if (
            h.Photos.Length > 20000
            || h.Facilities.Length > 2000
            || h.Policies.Length > 10000
            || h.Latitude is < -90 or > 90
            || h.Longitude is < -180 or > 180
        )
            throw new ApiException(400, "Informasi hotel tidak valid.");
    }

    public static void ValidateType(RoomType t)
    {
        Security.Text(t.Name, 120);
        if (
            t.Capacity < 1
            || t.Capacity > 20
            || t.Size < 1
            || t.BasePrice < 1
            || t.BasePrice > 100000000
            || t.WeekendPrice < 1
            || t.WeekendPrice > 100000000
            || t.Description.Length > 10000
            || t.Photos.Length > 20000
            || t.Facilities.Length > 2000
        )
            throw new ApiException(400, "Data tipe kamar tidak valid.");
    }

    public static void MapManagement(this WebApplication app)
    {
        app.MapGet("/api/manage/hotels", async (HttpContext c, Database db) =>
        {
            var u = Security.Current(c);
            return Results.Ok(
                u.Role == "Admin"
                    ? await db.All<Hotel>("SELECT * FROM Hotels ORDER BY Id")
                    : await db.All<Hotel>(
                        "SELECT h.* FROM Hotels h JOIN HotelUsers hu ON hu.HotelId=h.Id WHERE hu.UserId=@Id AND hu.Active=TRUE",
                        new { u.Id }
                    )
            );
        });
        app.MapPost("/api/manage/hotels", async (Hotel h, HttpContext c, Database db) =>
        {
            var u = Security.Current(c);
            if (
                u.Role != "Admin"
                && await db.One<int>(
                    "SELECT COUNT(*) FROM HotelUsers WHERE UserId=@Id AND Role='Manager' AND Active=TRUE",
                    new { u.Id }
                ) == 0
            )
                throw new ApiException(403, "Akses manager diperlukan.");
            ValidateHotel(h);
            await db.Begin(0);
            var id = await db.Insert(
                "INSERT INTO Hotels(Name,Slug,City,Address,Description,Phone,Email,Facilities,Photos,Policies,Timezone,CheckInTime,CheckOutTime,CancellationHours,TaxPercent,ServicePercent,ExtraFee,Latitude,Longitude) VALUES(@Name,@Slug,@City,@Address,@Description,@Phone,@Email,@Facilities,@Photos,@Policies,@Timezone,@CheckInTime,@CheckOutTime,@CancellationHours,@TaxPercent,@ServicePercent,@ExtraFee,@Latitude,@Longitude)",
                h
            );
            await db.Exec(
                "INSERT INTO HotelUsers(UserId,HotelId,Role) VALUES(@userId,@hotelId,'Manager')",
                new { userId = u.Id, hotelId = id }
            );
            await db.Audit(u.Id, id, "HotelCreated", "Hotel", id, new { h.Name });
            await db.Commit();
            return Results.Ok(new { id });
        });
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager", "FrontDesk");
                return Results.Ok(
                    await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@hotelId", new { hotelId })
                );
            }
        );
        app.MapPut(
            "/api/manage/hotels/{hotelId:long}",
            async (long hotelId, Hotel h, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                ValidateHotel(h);
                h.Id = hotelId;
                await db.Begin(hotelId);
                var before = await db.One<Hotel>(
                    "SELECT * FROM Hotels WHERE Id=@hotelId",
                    new { hotelId }
                );
                await db.Exec(
                    "UPDATE Hotels SET Name=@Name,Slug=@Slug,City=@City,Address=@Address,Description=@Description,Phone=@Phone,Email=@Email,Facilities=@Facilities,Photos=@Photos,Policies=@Policies,Timezone=@Timezone,CheckInTime=@CheckInTime,CheckOutTime=@CheckOutTime,CancellationHours=@CancellationHours,TaxPercent=@TaxPercent,ServicePercent=@ServicePercent,ExtraFee=@ExtraFee,Latitude=@Latitude,Longitude=@Longitude WHERE Id=@Id",
                    h
                );
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "HotelUpdated",
                    "Hotel",
                    hotelId,
                    new { before, after = h }
                );
                await db.Commit();
                return Results.Ok(new { message = "Profil hotel disimpan." });
            }
        );
        app.MapPost(
            "/api/manage/hotels/{hotelId:long}/submit",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                await db.Begin(hotelId);
                var h = await db.One<Hotel>(
                    "SELECT * FROM Hotels WHERE Id=@hotelId",
                    new { hotelId }
                ) ?? throw new ApiException(404, "Hotel tidak ditemukan.");
                if (h.Status != "Draft" && h.Status != "Rejected")
                    throw new ApiException(409, "Hotel tidak dapat diajukan pada status ini.");
                ValidateHotel(h);
                if (
                    await db.One<int>(
                        "SELECT COUNT(*) FROM Rooms WHERE HotelId=@hotelId",
                        new { hotelId }
                    ) == 0
                )
                    throw new ApiException(400, "Tambahkan kamar sebelum mengajukan hotel.");
                await db.Exec(
                    "UPDATE Hotels SET Status='Pending Review' WHERE Id=@hotelId",
                    new { hotelId }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "HotelSubmitted",
                    "Hotel",
                    hotelId,
                    new { }
                );
                await db.Commit();
                return Results.Ok(new { message = "Hotel diajukan untuk ditinjau." });
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/room-types",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId);
                return Results.Ok(
                    await db.All<RoomType>(
                        "SELECT * FROM RoomTypes WHERE HotelId=@hotelId",
                        new { hotelId }
                    )
                );
            }
        );
        app.MapPost(
            "/api/manage/hotels/{hotelId:long}/room-types",
            async (long hotelId, RoomType t, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                ValidateType(t);
                t.HotelId = hotelId;
                var id = await db.Insert(
                    "INSERT INTO RoomTypes(HotelId,Name,Description,Capacity,Size,BasePrice,WeekendPrice,Facilities,Photos) VALUES(@HotelId,@Name,@Description,@Capacity,@Size,@BasePrice,@WeekendPrice,@Facilities,@Photos)",
                    t
                );
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "RoomTypeCreated",
                    "RoomType",
                    id,
                    t
                );
                return Results.Ok(new { id });
            }
        );
        app.MapPut(
            "/api/manage/hotels/{hotelId:long}/room-types/{id:long}",
            async (long hotelId, long id, RoomType t, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                ValidateType(t);
                await db.Begin(hotelId);
                t.Id = id;
                t.HotelId = hotelId;
                var before = await db.One<RoomType>(
                    "SELECT * FROM RoomTypes WHERE Id=@id AND HotelId=@hotelId",
                    new { id, hotelId }
                ) ?? throw new ApiException(404, "Tipe tidak ditemukan.");
                if (
                    t.Capacity < before.Capacity
                    && await db.One<int>(
                        "SELECT COUNT(*) FROM BookingRooms br JOIN Bookings b ON b.Id=br.BookingId WHERE br.RoomTypeId=@id AND b.Status IN ('Pending Payment','Confirmed','Checked-in','Cancellation Requested')",
                        new { id }
                    ) > 0
                )
                    throw new ApiException(
                        409,
                        "Kapasitas tidak dapat dikurangi selama ada reservasi aktif."
                    );
                await db.Exec(
                    "UPDATE RoomTypes SET Name=@Name,Description=@Description,Capacity=@Capacity,Size=@Size,BasePrice=@BasePrice,WeekendPrice=@WeekendPrice,Facilities=@Facilities,Photos=@Photos WHERE Id=@Id AND HotelId=@HotelId",
                    t
                );
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "RoomTypeUpdated",
                    "RoomType",
                    id,
                    new { before, after = t }
                );
                await db.Commit();
                return Results.Ok(new { message = "Tipe kamar disimpan." });
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/rooms",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId);
                return Results.Ok(
                    await db.Rows(
                        "SELECT r.*,t.Name RoomTypeName FROM Rooms r JOIN RoomTypes t ON t.Id=r.RoomTypeId WHERE r.HotelId=@hotelId ORDER BY r.Number",
                        new { hotelId }
                    )
                );
            }
        );
        app.MapPost(
            "/api/manage/hotels/{hotelId:long}/rooms",
            async (long hotelId, RoomInput r, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                if (
                    await db.One<int>(
                        "SELECT COUNT(*) FROM RoomTypes WHERE Id=@RoomTypeId AND HotelId=@hotelId",
                        new { r.RoomTypeId, hotelId }
                    ) != 1
                )
                    throw new ApiException(400, "Tipe kamar tidak valid.");
                await db.Begin(hotelId);
                var id = await db.Insert(
                    "INSERT INTO Rooms(HotelId,RoomTypeId,Number) VALUES(@hotelId,@RoomTypeId,@number)",
                    new
                    {
                        hotelId,
                        r.RoomTypeId,
                        number = Security.Text(r.Number, 30),
                    }
                );
                await InventoryHistory.Record(db, hotelId, id, true);
                await db.Audit(Security.Current(c).Id, hotelId, "RoomCreated", "Room", id, r);
                await db.Commit();
                return Results.Ok(new { id });
            }
        );
        app.MapPut(
            "/api/manage/hotels/{hotelId:long}/rooms/{id:long}",
            async (long hotelId, long id, RoomInput r, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                if (!new[] { "Ready", "Maintenance", "Out of Order" }.Contains(r.Status))
                    throw new ApiException(400, "Status inventaris tidak valid.");
                await db.Begin(hotelId);
                var room = await db.One<Room>(
                    "SELECT * FROM Rooms WHERE Id=@id AND HotelId=@hotelId",
                    new { id, hotelId }
                ) ?? throw new ApiException(404, "Kamar tidak ditemukan.");
                if (room.RoomTypeId != r.RoomTypeId)
                    throw new ApiException(400, "Tipe unit tidak dapat dipindah; buat unit baru.");
                if (
                    room.Status == "Occupied"
                    || room.Status == "Cleaning"
                    || room.HousekeepingStatus != "Inspected"
                )
                    throw new ApiException(
                        409,
                        "Selesaikan okupansi/housekeeping sebelum mengubah inventaris."
                    );
                await db.Exec(
                    "UPDATE Rooms SET Status=@Status,Number=@number WHERE Id=@id",
                    new
                    {
                        r.Status,
                        number = Security.Text(r.Number, 30),
                        id,
                    }
                );
                // Compare supply against the peak hold on every future date affected by existing bookings.
                if (r.Status != "Ready")
                {
                    int supply = await db.One<int>(
                        "SELECT COUNT(*) FROM Rooms WHERE RoomTypeId=@RoomTypeId AND Status NOT IN ('Maintenance','Out of Order')",
                        room
                    );
                    var dates = await db.All<DateTime>(
                        "SELECT DISTINCT b.CheckIn FROM Bookings b JOIN BookingRooms br ON br.BookingId=b.Id WHERE br.RoomTypeId=@RoomTypeId AND b.CheckOut>=UTC_DATE() AND (b.Status IN ('Confirmed','Checked-in','Cancellation Requested') OR (b.Status='Pending Payment' AND b.ExpiresAt>UTC_TIMESTAMP(6)))",
                        room
                    );
                    foreach (var date in dates)
                    {
                        int held = await db.One<int>(
                            "SELECT COALESCE(SUM(br.Quantity),0) FROM BookingRooms br JOIN Bookings b ON b.Id=br.BookingId WHERE br.RoomTypeId=@RoomTypeId AND b.CheckIn<=@date AND b.CheckOut>@date AND (b.Status IN ('Confirmed','Checked-in','Cancellation Requested') OR (b.Status='Pending Payment' AND b.ExpiresAt>UTC_TIMESTAMP(6)))",
                            new { room.RoomTypeId, date }
                        );
                        if (held > supply)
                            throw new ApiException(
                                409,
                                "Pemblokiran menyebabkan inventaris tidak mencukupi reservasi aktif."
                            );
                    }
                }
                await InventoryHistory.Record(db, hotelId, id, r.Status == "Ready");
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "RoomUpdated",
                    "Room",
                    id,
                    new { before = room, after = r }
                );
                await db.Commit();
                return Results.Ok(new { message = "Unit kamar disimpan." });
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/availability",
            async (
                long hotelId,
                DateTime start,
                DateTime end,
                HttpContext c,
                Database db,
                Inventory inv
            ) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager", "FrontDesk");
                var h = (
                    await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@hotelId", new { hotelId })
                )!;
                Inventory.Dates(start, end, h, true);
                if ((end - start).Days > 62)
                    throw new ApiException(400, "Kalender maksimal 62 hari.");
                var result = new List<object>();
                foreach (
                    var t in await db.All<RoomType>(
                        "SELECT * FROM RoomTypes WHERE HotelId=@hotelId",
                        new { hotelId }
                    )
                )
                    for (var date = start; date < end; date = date.AddDays(1))
                        result.Add(
                            new
                            {
                                t.Id,
                                t.Name,
                                date = date.ToString("yyyy-MM-dd"),
                                available = await inv.Available(t.Id, date, date.AddDays(1)),
                            }
                        );
                return Results.Ok(result);
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/rates",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager", "FrontDesk");
                return Results.Ok(
                    await db.Rows(
                        "SELECT rc.*,rt.Name FROM RateCalendar rc JOIN RoomTypes rt ON rt.Id=rc.RoomTypeId WHERE rt.HotelId=@hotelId ORDER BY StayDate DESC LIMIT 1000",
                        new { hotelId }
                    )
                );
            }
        );
        app.MapPost(
            "/api/manage/hotels/{hotelId:long}/rates",
            async (long hotelId, RateInput r, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                if (
                    r.End < r.Start
                    || (r.End - r.Start).Days > 365
                    || r.Price < 1
                    || r.Price > 100000000
                    || await db.One<int>(
                        "SELECT COUNT(*) FROM RoomTypes WHERE Id=@RoomTypeId AND HotelId=@hotelId",
                        new { r.RoomTypeId, hotelId }
                    ) != 1
                )
                    throw new ApiException(400, "Tarif tidak valid.");
                await db.Begin(hotelId);
                var before = await db.Rows(
                    "SELECT * FROM RateCalendar WHERE RoomTypeId=@RoomTypeId AND StayDate BETWEEN @Start AND @End",
                    r
                );
                for (var date = r.Start.Date; date <= r.End.Date; date = date.AddDays(1))
                    await db.Exec(
                        "INSERT INTO RateCalendar(RoomTypeId,StayDate,Price) VALUES(@RoomTypeId,@date,@Price) ON DUPLICATE KEY UPDATE Price=@Price",
                        new
                        {
                            r.RoomTypeId,
                            date,
                            r.Price,
                        }
                    );
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "RateCalendarUpdated",
                    "RoomType",
                    r.RoomTypeId,
                    new { before, after = r }
                );
                await db.Commit();
                return Results.Ok(new { message = "Tarif kalender disimpan." });
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/bookings",
            async (
                long hotelId,
                string? q,
                string? status,
                DateTime? arrival,
                DateTime? departure,
                HttpContext c,
                Database db
            ) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager", "FrontDesk");
                return Results.Ok(
                    await db.Rows(
                        "SELECT b.*,p.Status PaymentStatus FROM Bookings b LEFT JOIN Payments p ON p.BookingId=b.Id WHERE b.HotelId=@hotelId AND (@q='' OR b.Code LIKE @search OR b.GuestName LIKE @search OR CAST(b.Id AS CHAR)=@q) AND (@status='' OR b.Status=@status) AND (@arrival IS NULL OR b.CheckIn=@arrival) AND (@departure IS NULL OR b.CheckOut=@departure) ORDER BY b.Id DESC LIMIT 500",
                        new
                        {
                            hotelId,
                            q = q ?? "",
                            search = "%" + (q ?? "") + "%",
                            status = status ?? "",
                            arrival,
                            departure,
                        }
                    )
                );
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/guests",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager", "FrontDesk");
                return Results.Ok(
                    await db.Rows(
                        "SELECT g.Name,b.Code,b.CheckIn,b.CheckOut,b.Status,b.Phone,b.Email FROM Guests g JOIN BookingRooms br ON br.Id=g.BookingRoomId JOIN Bookings b ON b.Id=br.BookingId WHERE b.HotelId=@hotelId ORDER BY b.CheckIn DESC LIMIT 500",
                        new { hotelId }
                    )
                );
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/payments",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                return Results.Ok(
                    new
                    {
                        payments = await db.Rows(
                            "SELECT p.*,b.Code,b.GuestName FROM Payments p JOIN Bookings b ON b.Id=p.BookingId WHERE b.HotelId=@hotelId ORDER BY p.Id DESC LIMIT 500",
                            new { hotelId }
                        ),
                        refunds = await db.Rows(
                            "SELECT r.*,b.Code,p.Provider FROM Refunds r JOIN Payments p ON p.Id=r.PaymentId JOIN Bookings b ON b.Id=p.BookingId WHERE b.HotelId=@hotelId ORDER BY r.Id DESC LIMIT 500",
                            new { hotelId }
                        ),
                    }
                );
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/housekeeping",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId);
                return Results.Ok(
                    await db.Rows(
                        "SELECT t.*,r.Number,u.Name AssignedName FROM HousekeepingTasks t JOIN Rooms r ON r.Id=t.RoomId LEFT JOIN Users u ON u.Id=t.AssignedTo WHERE t.HotelId=@hotelId ORDER BY t.Id DESC LIMIT 300",
                        new { hotelId }
                    )
                );
            }
        );
        app.MapPut(
            "/api/manage/hotels/{hotelId:long}/housekeeping/{id:long}",
            async (long hotelId, long id, TaskInput r, HttpContext c, Database db) =>
            {
                var role = await Security.HotelRole(db, c, hotelId, "Manager", "Housekeeping");
                await db.Begin(hotelId);
                var task = await db.One<TaskRow>(
                    "SELECT * FROM HousekeepingTasks WHERE Id=@id AND HotelId=@hotelId",
                    new { id, hotelId }
                ) ?? throw new ApiException(404, "Tugas tidak ditemukan.");
                var transitions = new Dictionary<string, string>
                {
                    { "To Clean", "Cleaning" },
                    { "Cleaning", "Clean" },
                    { "Clean", "Inspected" },
                };
                if (
                    task.Status != r.Status
                    && (!transitions.TryGetValue(task.Status, out var next) || next != r.Status)
                )
                    throw new ApiException(
                        409,
                        "Urutan status: To Clean → Cleaning → Clean → Inspected."
                    );
                if (r.Notes.Length > 2000)
                    throw new ApiException(400, "Catatan terlalu panjang.");
                if (task.AssignedTo != r.AssignedTo && role is not "Manager" and not "Admin")
                    throw new ApiException(403, "Penugasan hanya oleh manager.");
                if (
                    r.AssignedTo != null
                    && await db.One<int>(
                        "SELECT COUNT(*) FROM HotelUsers WHERE HotelId=@hotelId AND UserId=@id AND Active=TRUE AND Role IN ('Manager','Housekeeping')",
                        new { hotelId, id = r.AssignedTo }
                    ) != 1
                )
                    throw new ApiException(400, "Petugas tidak valid.");
                var room = await db.One<Room>("SELECT * FROM Rooms WHERE Id=@RoomId", task);
                if (room?.Status == "Occupied")
                    throw new ApiException(409, "Kamar masih ditempati.");
                await db.Exec(
                    "UPDATE HousekeepingTasks SET Status=@Status,AssignedTo=@AssignedTo,Notes=@Notes,UpdatedAt=UTC_TIMESTAMP(6) WHERE Id=@id; UPDATE Rooms SET HousekeepingStatus=@Status,Status=@roomStatus WHERE Id=@roomId",
                    new
                    {
                        r.Status,
                        r.AssignedTo,
                        r.Notes,
                        id,
                        roomId = task.RoomId,
                        roomStatus = r.Status == "Inspected" ? "Ready" : "Cleaning",
                    }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "HousekeepingUpdated",
                    "HousekeepingTask",
                    id,
                    new { before = task, after = r }
                );
                await db.Commit();
                return Results.Ok(new { message = "Status kebersihan diperbarui." });
            }
        );
        app.MapGet(
            "/api/manage/hotels/{hotelId:long}/staff",
            async (long hotelId, HttpContext c, Database db) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                return Results.Ok(
                    await db.Rows(
                        "SELECT u.Id,u.Name,u.Email,u.Phone,u.Active AccountActive,hu.Role,hu.Active FROM HotelUsers hu JOIN Users u ON u.Id=hu.UserId WHERE hu.HotelId=@hotelId",
                        new { hotelId }
                    )
                );
            }
        );
        app.MapPost(
            "/api/manage/hotels/{hotelId:long}/staff",
            async (long hotelId, StaffInput r, HttpContext c, Database db, IConfiguration cfg) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager");
                if (!new[] { "Manager", "FrontDesk", "Housekeeping" }.Contains(r.Role))
                    throw new ApiException(400, "Peran staf tidak valid.");
                var email = Security.Email(r.Email);
                var u = await db.One<User>("SELECT * FROM Users WHERE Email=@email", new { email });
                bool created = u == null;
                if (u == null)
                {
                    var id = await db.Insert(
                        "INSERT INTO Users(Name,Email,Phone,PasswordHash,Role) VALUES(@name,@email,@phone,@password,'Staff')",
                        new
                        {
                            name = Security.Text(r.Name, 120),
                            email,
                            phone = Security.Text(r.Phone, 40),
                            password = Security.Password(Security.Token()),
                        }
                    );
                    u = (await db.One<User>("SELECT * FROM Users WHERE Id=@id", new { id }))!;
                }
                await db.Begin(hotelId);
                if (u.Id == Security.Current(c).Id && (!r.Active || r.Role != "Manager"))
                    throw new ApiException(
                        400,
                        "Anda tidak dapat menonaktifkan atau menurunkan peran sendiri."
                    );
                await db.Exec(
                    "INSERT INTO HotelUsers(UserId,HotelId,Role,Active) VALUES(@Id,@hotelId,@Role,@Active) ON DUPLICATE KEY UPDATE Role=@Role,Active=@Active",
                    new
                    {
                        u.Id,
                        hotelId,
                        r.Role,
                        r.Active,
                    }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "StaffMembershipUpdated",
                    "User",
                    u.Id,
                    new { r.Role, r.Active }
                );
                if (created)
                    await Identity.SendToken(db, u, "Reset", cfg);
                await db.Commit();
                return Results.Ok(
                    new
                    {
                        message = created
                            ? "Undangan dan tautan pengaturan kata sandi dikirim."
                            : "Peran staf diperbarui.",
                    }
                );
            }
        );
        app.MapPost(
            "/api/manage/hotels/{hotelId:long}/customers",
            async (
                long hotelId,
                Identity.RegisterInput r,
                HttpContext c,
                Database db,
                IConfiguration cfg
            ) =>
            {
                await Security.HotelRole(db, c, hotelId, "Manager", "FrontDesk");
                var email = Security.Email(r.Email);
                var u = await db.One<User>("SELECT * FROM Users WHERE Email=@email", new { email });
                if (u != null)
                {
                    if (!u.Active || u.Role != "Customer")
                        throw new ApiException(400, "Email bukan akun pelanggan aktif.");
                    return Results.Ok(new { id = u.Id });
                }
                var id = await db.Insert(
                    "INSERT INTO Users(Name,Email,Phone,PasswordHash) VALUES(@name,@email,@phone,@hash)",
                    new
                    {
                        name = Security.Text(r.Name, 120),
                        email,
                        phone = Security.Text(r.Phone, 40),
                        hash = Security.Password(Security.Token()),
                    }
                );
                u = (await db.One<User>("SELECT * FROM Users WHERE Id=@id", new { id }))!;
                await Identity.SendToken(db, u, "Reset", cfg);
                await db.Audit(
                    Security.Current(c).Id,
                    hotelId,
                    "WalkInCustomerCreated",
                    "User",
                    id,
                    new { email }
                );
                return Results.Ok(new { id });
            }
        );
        MapMedia(app);
    }

    public sealed class TaskRow
    {
        public long Id { get; set; }
        public long RoomId { get; set; }
        public long? AssignedTo { get; set; }
        public string Status { get; set; } = "";
        public string Notes { get; set; } = "";
    }

    static void MapMedia(WebApplication app)
    {
        app.MapPost(
                "/api/manage/hotels/{hotelId:long}/media",
                async (long hotelId, HttpContext c, Database db, IConfiguration cfg) =>
                {
                    await Security.HotelRole(db, c, hotelId, "Manager");
                    if (!c.Request.HasFormContentType)
                        throw new ApiException(400, "Gunakan multipart form.");
                    var form = await c.Request.ReadFormAsync();
                    var file = form.Files.GetFile("file")
                        ?? throw new ApiException(400, "Pilih foto.");
                    if (file.Length < 12 || file.Length > 5 * 1024 * 1024)
                        throw new ApiException(400, "Ukuran foto maksimal 5 MB.");
                    await using var input = file.OpenReadStream();
                    var head = new byte[12];
                    await input.ReadExactlyAsync(head);
                    var ext =
                        head[0] == 0xff && head[1] == 0xd8 ? ".jpg"
                        : head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4e && head[3] == 0x47
                            ? ".png"
                        : EncodingAscii(head[..4]) == "RIFF" && EncodingAscii(head[8..12]) == "WEBP"
                            ? ".webp"
                        : throw new ApiException(400, "Hanya JPEG, PNG, dan WebP.");
                    var root = cfg["MediaPath"] ?? "/app/media";
                    var dir = Path.Combine(root, hotelId.ToString());
                    Directory.CreateDirectory(dir);
                    var name = Security.Token() + ext;
                    await using var output = File.Create(Path.Combine(dir, name));
                    await output.WriteAsync(head);
                    await input.CopyToAsync(output);
                    await db.Audit(
                        Security.Current(c).Id,
                        hotelId,
                        "PhotoUploaded",
                        "Hotel",
                        hotelId,
                        new { name }
                    );
                    return Results.Ok(new { url = $"/media/{hotelId}/{name}" });
                }
            )
            .DisableAntiforgery();
    }

    static string EncodingAscii(byte[] x) => System.Text.Encoding.ASCII.GetString(x);
}
