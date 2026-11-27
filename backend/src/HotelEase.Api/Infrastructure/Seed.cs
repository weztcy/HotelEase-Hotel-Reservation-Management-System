using HotelEase.Api.Domain;

namespace HotelEase.Api.Infrastructure;

public static class Seed
{
    public static async Task Initialize(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Database>();
        var schema = await File.ReadAllTextAsync(
            Path.Combine(app.Environment.ContentRootPath, "Infrastructure/schema.sql")
        );
        await db.Exec(schema);
        await Migrations.Apply(db);
        if (app.Configuration["Seed:Enabled"] != "true")
            return;
        var password = app.Configuration["Seed:Password"]
            ?? throw new InvalidOperationException("Seed__Password wajib diisi.");
        foreach (
            var (email, name, role) in new[]
            {
                ("admin@hotelease.test", "Administrator", "Admin"),
                ("manager@hotelease.test", "Nadia Putri", "Staff"),
                ("frontdesk@hotelease.test", "Raka Pratama", "Staff"),
                ("housekeeping@hotelease.test", "Sari Dewi", "Staff"),
                ("customer@hotelease.test", "Dimas Saputra", "Customer"),
                ("othermanager@hotelease.test", "Manager Ubud", "Staff"),
            }
        )
        {
            if (
                await db.One<int>("SELECT COUNT(*) FROM Users WHERE Email=@email", new { email })
                == 0
            )
                await db.Exec(
                    "INSERT INTO Users(Name,Email,Phone,PasswordHash,Role,Verified) VALUES(@name,@email,'081234567890',@hash,@role,TRUE)",
                    new
                    {
                        name,
                        email,
                        hash = Security.Password(password),
                        role,
                    }
                );
        }
        if (await db.One<int>("SELECT COUNT(*) FROM Hotels") > 0)
            return;
        var photo1 =
            "https://images.unsplash.com/photo-1571896349842-33c89424de2d?auto=format&fit=crop&w=1600&q=85";
        var photo2 =
            "https://images.unsplash.com/photo-1611892440504-42a792e24d32?auto=format&fit=crop&w=1200&q=85";
        var hotels = new[]
        {
            new Hotel
            {
                Name = "The Haven Seminyak",
                Slug = "the-haven-seminyak",
                City = "Bali",
                Address = "Jl. Raya Seminyak No. 500, Badung, Bali",
                Description =
                    "Temukan jeda yang Anda cari di tengah taman tropis Seminyak. Suite yang lapang, kolam yang tenang, dan keramahan khas Bali menemani setiap momen menginap Anda.",
                Phone = "0361738500",
                Email = "stay@haven.test",
                Facilities = "Wi-Fi,Kolam renang,Sarapan,Parkir,Restoran,Spa",
                Photos = photo1 + "\n" + photo2,
                Policies =
                    "Anak-anak diperbolehkan. Hewan peliharaan tidak diperbolehkan. Dilarang merokok di dalam kamar. Pembatalan gratis hingga 24 jam sebelum check-in.",
                Status = "Active",
                Timezone = "Asia/Makassar",
                Latitude = -8.6972m,
                Longitude = 115.1689m,
            },
            new Hotel
            {
                Name = "Arunika Ubud Retreat",
                Slug = "arunika-ubud-retreat",
                City = "Bali",
                Address = "Jl. Raya Campuhan, Ubud, Gianyar, Bali",
                Description =
                    "Retreat yang hangat di antara hijaunya Ubud. Nikmati pagi yang perlahan dengan pemandangan taman dan sentuhan desain lokal.",
                Phone = "0361982000",
                Email = "stay@arunika.test",
                Facilities = "Wi-Fi,Kolam renang,Sarapan,Spa",
                Photos =
                    "https://images.unsplash.com/photo-1540541338287-41700207dee6?auto=format&fit=crop&w=1600&q=85",
                Policies = "Bebas asap rokok. Pembatalan gratis 24 jam sebelum check-in.",
                Status = "Active",
                Timezone = "Asia/Makassar",
                Latitude = -8.5069m,
                Longitude = 115.255m,
            },
            new Hotel
            {
                Name = "Sora Heritage Yogyakarta",
                Slug = "sora-heritage-yogyakarta",
                City = "Yogyakarta",
                Address = "Jl. Prawirotaman No. 12, Yogyakarta",
                Description =
                    "Ruang istirahat bernuansa heritage di jantung kota budaya. Dekat dengan kuliner lokal dan kawasan seni Prawirotaman.",
                Phone = "0274384000",
                Email = "hello@sora.test",
                Facilities = "Wi-Fi,Sarapan,Parkir,Restoran",
                Photos =
                    "https://images.unsplash.com/photo-1566073771259-6a8506099945?auto=format&fit=crop&w=1600&q=85",
                Policies = "Tidak menerima hewan peliharaan. Jam tenang mulai 22:00.",
                Status = "Active",
                Latitude = -7.819m,
                Longitude = 110.369m,
            },
        };
        for (int n = 0; n < hotels.Length; n++)
        {
            var h = hotels[n];
            h.Id = await db.Insert(
                "INSERT INTO Hotels(Name,Slug,City,Address,Description,Phone,Email,Status,Facilities,Photos,Policies,Timezone,Latitude,Longitude) VALUES(@Name,@Slug,@City,@Address,@Description,@Phone,@Email,@Status,@Facilities,@Photos,@Policies,@Timezone,@Latitude,@Longitude)",
                h
            );
            var emails =
                n == 1
                    ? new[] { ("othermanager@hotelease.test", "Manager") }
                    : new[]
                    {
                        ("manager@hotelease.test", "Manager"),
                        ("frontdesk@hotelease.test", "FrontDesk"),
                        ("housekeeping@hotelease.test", "Housekeeping"),
                    };
            foreach (var (email, role) in emails)
                await db.Exec(
                    "INSERT INTO HotelUsers(UserId,HotelId,Role) SELECT Id,@id,@role FROM Users WHERE Email=@email",
                    new
                    {
                        id = h.Id,
                        role,
                        email,
                    }
                );
            foreach (
                var (name, capacity, price, index) in new[]
                {
                    ("Deluxe Garden", 2, 650000m + n * 100000m, 1),
                    ("Premier Pool Suite", 3, 1150000m + n * 100000m, 2),
                }
            )
            {
                var tid = await db.Insert(
                    "INSERT INTO RoomTypes(HotelId,Name,Description,Capacity,Size,BasePrice,WeekendPrice,Facilities,Photos) VALUES(@id,@name,'Kamar terang dengan tempat tidur nyaman, balkon pribadi, dan kamar mandi modern.',@capacity,@size,@price,@weekend,'AC,Wi-Fi,TV,Shower,Balkon',@photo2)",
                    new
                    {
                        id = h.Id,
                        name,
                        capacity,
                        size = index == 1 ? 32 : 52,
                        price,
                        weekend = price + 150000m,
                        photo2,
                    }
                );
                for (int i = 1; i <= 4; i++)
                    await db.Exec(
                        "INSERT INTO Rooms(HotelId,RoomTypeId,Number) VALUES(@id,@tid,@number)",
                        new
                        {
                            id = h.Id,
                            tid,
                            number = $"{index}0{i}",
                        }
                    );
            }
        }
    }
}
