using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public sealed class Inventory(Database db)
{
    public async Task<int> Available(
        long typeId,
        DateTime start,
        DateTime end,
        long? exclude = null
    )
    {
        int supply = await db.One<int>(
            "SELECT COUNT(*) FROM Rooms WHERE RoomTypeId=@typeId AND Status NOT IN ('Maintenance','Out of Order')",
            new { typeId }
        );
        int minimum = supply;
        for (var date = start.Date; date < end.Date; date = date.AddDays(1))
        {
            int held = await db.One<int>(
                "SELECT COALESCE(SUM(br.Quantity),0) FROM BookingRooms br JOIN Bookings b ON b.Id=br.BookingId WHERE br.RoomTypeId=@typeId AND b.CheckIn<=@date AND b.CheckOut>@date AND (@exclude IS NULL OR b.Id<>@exclude) AND (b.Status IN ('Confirmed','Checked-in','Cancellation Requested') OR (b.Status='Pending Payment' AND b.ExpiresAt>UTC_TIMESTAMP(6)))",
                new
                {
                    typeId,
                    date,
                    exclude,
                }
            );
            minimum = Math.Min(minimum, supply - held);
        }
        return Math.Max(0, minimum);
    }

    public static void Dates(DateTime start, DateTime end, Hotel hotel, bool allowPast = false)
    {
        if (
            start.TimeOfDay != TimeSpan.Zero
            || end.TimeOfDay != TimeSpan.Zero
            || end <= start
            || (end - start).Days > 365
            || (!allowPast && start.Date < Security.Today(hotel))
        )
            throw new ApiException(
                400,
                "Tanggal menginap tidak valid (1–365 malam, mulai hari ini). "
            );
    }

    public async Task<PriceQuote> Quote(QuoteInput q, long? exclude = null, bool allowPast = false)
    {
        var h = await db.One<Hotel>("SELECT * FROM Hotels WHERE Id=@HotelId", q)
            ?? throw new ApiException(404, "Hotel tidak ditemukan.");
        if (h.Status != "Active")
            throw new ApiException(409, "Hotel belum aktif.");
        Dates(q.CheckIn, q.CheckOut, h, allowPast);
        if (
            q.Items.Length == 0
            || q.Items.Length > 10
            || q.Items.Select(x => x.RoomTypeId).Distinct().Count() != q.Items.Length
            || q.Adults < 1
            || q.Children < 0
            || q.Adults + q.Children > 100
        )
            throw new ApiException(400, "Pilihan kamar atau tamu tidak valid.");
        var lines = new List<QuoteLine>();
        int capacity = 0;
        int cancellation = h.CancellationHours;
        foreach (var item in q.Items)
        {
            var t = await db.One<RoomType>(
                "SELECT * FROM RoomTypes WHERE Id=@RoomTypeId AND HotelId=@HotelId",
                new { item.RoomTypeId, q.HotelId }
            ) ?? throw new ApiException(400, "Tipe kamar tidak valid.");
            if (
                item.Quantity < 1
                || item.Quantity > 20
                || await Available(t.Id, q.CheckIn, q.CheckOut, exclude) < item.Quantity
            )
                throw new ApiException(409, $"Ketersediaan {t.Name} tidak mencukupi.");
            RatePlan? plan = null;
            if (item.RatePlanId != null)
            {
                plan = await db.One<RatePlan>(
                    "SELECT * FROM RatePlans WHERE Id=@id AND RoomTypeId=@typeId AND Active=TRUE",
                    new { id = item.RatePlanId, typeId = t.Id }
                ) ?? throw new ApiException(400, "Rate plan tidak valid.");
                if (!plan.Refundable)
                    cancellation = -1;
                else if (cancellation >= 0)
                    cancellation = Math.Max(cancellation, plan.CancellationHours);
            }
            var nights = new List<NightPrice>();
            for (var date = q.CheckIn.Date; date < q.CheckOut.Date; date = date.AddDays(1))
            {
                var rate = await db.One<decimal?>(
                    "SELECT Price FROM RateCalendar WHERE RoomTypeId=@Id AND StayDate=@date",
                    new { t.Id, date }
                );
                var price = rate
                    ?? (
                        (date.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday)
                            ? t.WeekendPrice ?? t.BasePrice
                            : t.BasePrice
                    );
                price = decimal.Round(
                    price * (100 + (plan?.AdjustmentPercent ?? 0)) / 100,
                    0,
                    MidpointRounding.AwayFromZero
                );
                nights.Add(new(date.ToString("yyyy-MM-dd"), price));
            }
            lines.Add(
                new(
                    t.Id,
                    t.Name,
                    item.Quantity,
                    t.Capacity,
                    nights,
                    nights.Sum(x => x.Price) * item.Quantity,
                    plan?.Id,
                    plan?.Name ?? "Standar"
                )
            );
            capacity += t.Capacity * item.Quantity;
        }
        if (q.Adults + q.Children > capacity)
            throw new ApiException(400, "Jumlah tamu melebihi kapasitas kamar.");
        var sub = lines.Sum(x => x.Subtotal);
        var tax = decimal.Round(sub * h.TaxPercent / 100, 0, MidpointRounding.AwayFromZero);
        var service = decimal.Round(sub * h.ServicePercent / 100, 0, MidpointRounding.AwayFromZero);
        return new(
            (q.CheckOut - q.CheckIn).Days,
            lines,
            sub,
            tax,
            service,
            h.ExtraFee,
            0,
            sub + tax + service + h.ExtraFee,
            cancellation
        );
    }

    public async Task Expire(long hotelId)
    {
        var ids = (
            await db.All<long>(
                "SELECT Id FROM Bookings WHERE HotelId=@hotelId AND Status='Pending Payment' AND ExpiresAt<=UTC_TIMESTAMP(6)",
                new { hotelId }
            )
        ).ToArray();
        foreach (var id in ids)
        {
            var b = await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id });
            if (b == null)
                continue;
            await db.Exec(
                "UPDATE Bookings SET Status='Expired' WHERE Id=@id; UPDATE Payments SET Status='Expired' WHERE BookingId=@id AND Status='Pending'",
                new { id }
            );
            await db.Notify(
                b.UserId,
                hotelId,
                "Pembayaran kedaluwarsa",
                $"Reservasi #{id} kedaluwarsa. Silakan pesan kembali."
            );
            await db.Audit(null, hotelId, "BookingExpired", "Booking", id, new { });
        }
    }
}
