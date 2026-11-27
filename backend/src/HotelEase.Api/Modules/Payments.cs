using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public sealed class Payment
{
    public long Id { get; set; }
    public long BookingId { get; set; }
    public string Reference { get; set; } = "";
    public string Provider { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
    public string? CheckoutUrl { get; set; }
}

public sealed class PaymentService(
    Database db,
    Inventory inv,
    IConfiguration cfg,
    IHttpClientFactory factory
)
{
    public bool Local =>
        cfg["Payment:Provider"] == "LocalSandbox" && cfg["ASPNETCORE_ENVIRONMENT"] == "Development";

    public HttpClient Gateway()
    {
        var client = factory.CreateClient();
        var key = cfg["Payment:ServerKey"];
        if (string.IsNullOrWhiteSpace(key))
            throw new ApiException(503, "MIDTRANS server key belum dikonfigurasi.");
        client.DefaultRequestHeaders.Authorization = new(
            "Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(key + ":"))
        );
        return client;
    }

    public async Task<Payment> Create(Booking b)
    {
        await db.Begin(b.HotelId);
        await inv.Expire(b.HotelId);
        b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@Id", b))!;
        if (b.Status != "Pending Payment")
            throw new ApiException(409, "Reservasi tidak menunggu pembayaran.");
        var p = await db.One<Payment>("SELECT * FROM Payments WHERE BookingId=@Id", b);
        if (p != null && p.CheckoutUrl != null)
        {
            await db.Commit();
            return p;
        }
        var reference = p?.Reference ?? "HE-" + b.Id + "-" + Security.Token()[..16];
        var provider = Local ? "LocalSandbox" : "Midtrans";
        if (p == null)
        {
            await db.Exec(
                "INSERT INTO Payments(BookingId,Reference,Provider,Amount,Status,CreatedAt) VALUES(@Id,@reference,@provider,@Total,'Pending',UTC_TIMESTAMP(6))",
                new
                {
                    b.Id,
                    reference,
                    provider,
                    b.Total,
                }
            );
        }
        string checkout;
        if (Local)
            checkout = $"/payment/{b.Id}";
        else
        {
            using var client = Gateway();
            var remaining = Math.Max(1, (int)(b.ExpiresAt - DateTime.UtcNow).TotalMinutes);
            var response = await client.PostAsJsonAsync(
                "https://app.sandbox.midtrans.com/snap/v1/transactions",
                new
                {
                    transaction_details = new { order_id = reference, gross_amount = b.Total },
                    customer_details = new
                    {
                        first_name = b.GuestName,
                        email = b.Email,
                        phone = b.Phone,
                    },
                    expiry = new { duration = remaining, unit = "minutes" },
                    callbacks = new { finish = $"{cfg["PublicUrl"]}/payment/{b.Id}" },
                }
            );
            if (!response.IsSuccessStatusCode)
                throw new ApiException(502, "Gateway belum dapat membuat transaksi. Coba lagi.");
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            checkout = json.GetProperty("redirect_url").GetString()!;
        }
        await db.Exec(
            "UPDATE Payments SET CheckoutUrl=@checkout WHERE Reference=@reference",
            new { checkout, reference }
        );
        await db.Audit(
            b.UserId,
            b.HotelId,
            "PaymentCreated",
            "Booking",
            b.Id,
            new { reference, provider }
        );
        await db.Commit();
        return (
            await db.One<Payment>(
                "SELECT * FROM Payments WHERE Reference=@reference",
                new { reference }
            )
        )!;
    }

    public async Task Apply(
        string reference,
        decimal amount,
        string status,
        string eventKey,
        object payload
    )
    {
        var p = await db.One<Payment>(
            "SELECT * FROM Payments WHERE Reference=@reference",
            new { reference }
        ) ?? throw new ApiException(404, "Transaksi tidak ditemukan.");
        var b = (
            await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@Id", new { Id = p.BookingId })
        )!;
        await db.Begin(b.HotelId);
        p = (await db.One<Payment>("SELECT * FROM Payments WHERE Id=@Id", p))!;
        b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@Id", b))!;
        if (amount != p.Amount)
            throw new ApiException(400, "Nominal pembayaran tidak sesuai.");
        if (
            await db.One<int>(
                "SELECT COUNT(*) FROM PaymentEvents WHERE EventKey=@eventKey",
                new { eventKey }
            ) > 0
        )
        {
            await db.Commit();
            return;
        }
        await db.Exec(
            "INSERT INTO PaymentEvents(EventKey,PaymentId,Payload,CreatedAt) VALUES(@eventKey,@Id,@payload,UTC_TIMESTAMP(6))",
            new
            {
                eventKey,
                p.Id,
                payload = JsonSerializer.Serialize(payload),
            }
        );
        if (p.Status is "Paid" or "Refunded" or "Partially Refunded")
        {
            await db.Commit();
            return;
        }
        if (status == "Paid")
        {
            // Late settlement is recorded as money received; cancelled/expired bookings never regain inventory.
            var lines = (
                await db.Rows("SELECT RoomTypeId,Quantity FROM BookingRooms WHERE BookingId=@Id", b)
            ).ToArray();
            bool canConfirm = b.Status == "Pending Payment" && b.ExpiresAt > DateTime.UtcNow;
            foreach (var l in lines)
                if (
                    await inv.Available((long)l.RoomTypeId, b.CheckIn, b.CheckOut, b.Id)
                    < (int)l.Quantity
                )
                    canConfirm = false;
            await db.Exec(
                "UPDATE Payments SET Status='Paid',PaidAt=UTC_TIMESTAMP(6) WHERE Id=@Id",
                p
            );
            if (canConfirm)
            {
                var code = "HE-" + Security.Token()[..16].ToUpperInvariant();
                await db.Exec(
                    "UPDATE Bookings SET Status='Confirmed',Code=@code WHERE Id=@Id",
                    new { code, b.Id }
                );
                await db.Notify(
                    b.UserId,
                    b.HotelId,
                    "Pembayaran berhasil • Booking terkonfirmasi",
                    $"Kode booking Anda: {code}. {b.CheckIn:yyyy-MM-dd} – {b.CheckOut:yyyy-MM-dd}. Total Rp {b.Total:N0}."
                );
            }
            else
            {
                if (b.Status == "Pending Payment")
                    await db.Exec("UPDATE Bookings SET Status='Expired' WHERE Id=@Id", b);
                await db.Exec(
                    "INSERT IGNORE INTO Refunds(PaymentId,Amount,Status,Reference,Reason,CreatedAt) VALUES(@Id,@Amount,'Pending',@reference,'Pembayaran diterima setelah inventaris dilepas',UTC_TIMESTAMP(6))",
                    new
                    {
                        p.Id,
                        p.Amount,
                        reference = "RF-" + Security.Token()[..20],
                    }
                );
                await db.Notify(
                    b.UserId,
                    b.HotelId,
                    "Pembayaran terlambat diterima",
                    $"Reservasi #{b.Id} tidak dikonfirmasi. Dana tercatat dan masuk antrean refund."
                );
            }
        }
        else if (status is "Failed" or "Expired")
        {
            await db.Exec("UPDATE Payments SET Status=@status WHERE Id=@Id", new { status, p.Id });
            if (b.Status == "Pending Payment")
                await db.Exec("UPDATE Bookings SET Status='Expired' WHERE Id=@Id", b);
            await db.Notify(
                b.UserId,
                b.HotelId,
                "Pembayaran tidak berhasil",
                $"Reservasi #{b.Id}: pembayaran {status}."
            );
        }
        await db.Audit(
            null,
            b.HotelId,
            "PaymentWebhook",
            "Payment",
            p.Id,
            new
            {
                status,
                reference,
                amount,
            }
        );
        await db.Commit();
    }

    public async Task MidtransEvent(JsonElement j)
    {
        string Str(string key) => j.TryGetProperty(key, out var v) ? v.ToString() : "";
        var reference = Str("order_id");
        var amountText = Str("gross_amount");
        var expected = Convert.ToHexString(
            SHA512.HashData(
                Encoding.UTF8.GetBytes(
                    reference + Str("status_code") + amountText + cfg["Payment:ServerKey"]
                )
            )
        );
        if (
            string.IsNullOrWhiteSpace(cfg["Payment:ServerKey"])
            || !SecurityCompare(expected, Str("signature_key"))
        )
            throw new ApiException(401, "Signature webhook tidak valid.");
        if (!decimal.TryParse(amountText, CultureInfo.InvariantCulture, out var amount))
            throw new ApiException(400, "Nominal tidak valid.");
        var state = Str("transaction_status").ToLowerInvariant();
        if (state is "refund" or "partial_refund")
        {
            await ApplyRefund(reference, amount, j);
            return;
        }
        var mapped = state switch
        {
            "settlement" => "Paid",
            "capture" when Str("fraud_status") == "accept" => "Paid",
            "deny" or "cancel" or "failure" => "Failed",
            "expire" => "Expired",
            _ => "Pending",
        };
        await Apply(
            reference,
            amount,
            mapped,
            Security.Hash(reference + state + Str("fraud_status")),
            j
        );
    }

    public async Task ApplyRefund(string reference, decimal amount, JsonElement payload)
    {
        var p = await db.One<Payment>(
            "SELECT * FROM Payments WHERE Reference=@reference AND Provider='Midtrans'",
            new { reference }
        ) ?? throw new ApiException(404, "Transaksi refund tidak ditemukan.");
        if (p.Amount != amount)
            throw new ApiException(400, "Nominal transaksi refund tidak sesuai.");
        var b = (
            await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@Id", new { Id = p.BookingId })
        )!;
        await db.Begin(b.HotelId);
        var eventKey = Security.Hash(reference + payload.GetRawText());
        if (
            await db.One<int>(
                "SELECT COUNT(*) FROM PaymentEvents WHERE EventKey=@eventKey",
                new { eventKey }
            ) > 0
        )
        {
            await db.Commit();
            return;
        }
        await db.Exec(
            "INSERT INTO PaymentEvents(EventKey,PaymentId,Payload,CreatedAt) VALUES(@eventKey,@Id,@payload,UTC_TIMESTAMP(6))",
            new
            {
                eventKey,
                p.Id,
                payload = payload.GetRawText(),
            }
        );
        if (payload.TryGetProperty("refunds", out var refunds))
            foreach (var refund in refunds.EnumerateArray())
            {
                if (!refund.TryGetProperty("refund_key", out var key))
                    continue;
                var local = await db.One<Payments.RefundRow>(
                    "SELECT * FROM Refunds WHERE PaymentId=@Id AND Reference=@key",
                    new { p.Id, key = key.ToString() }
                );
                if (local == null)
                    continue;
                if (
                    !refund.TryGetProperty("refund_amount", out var ra)
                    || !decimal.TryParse(
                        ra.ToString(),
                        CultureInfo.InvariantCulture,
                        out var refundAmount
                    )
                    || refundAmount != local.Amount
                )
                    throw new ApiException(400, "Nominal refund tidak sesuai permintaan.");
                bool confirmed =
                    refund.TryGetProperty("bank_confirmed_at", out var bank)
                    && !string.IsNullOrWhiteSpace(bank.ToString());
                if (confirmed)
                {
                    await db.Exec(
                        "UPDATE Refunds SET Status='Processed',ProcessedAt=COALESCE(ProcessedAt,UTC_TIMESTAMP(6)) WHERE Id=@Id",
                        local
                    );
                    await db.Audit(
                        null,
                        b.HotelId,
                        "RefundBankConfirmed",
                        "Refund",
                        local.Id,
                        new { key = key.ToString(), local.Amount }
                    );
                }
                else
                    await db.Exec(
                        "UPDATE Refunds SET Status='Processing' WHERE Id=@Id AND Status<>'Processed'",
                        local
                    );
            }
        var total = await db.One<decimal>(
            "SELECT COALESCE(SUM(Amount),0) FROM Refunds WHERE PaymentId=@Id AND Status='Processed'",
            p
        );
        if (total > 0)
            await db.Exec(
                "UPDATE Payments SET Status=@status WHERE Id=@Id",
                new { p.Id, status = total >= p.Amount ? "Refunded" : "Partially Refunded" }
            );
        await db.Notify(
            b.UserId,
            b.HotelId,
            "Pembaruan refund dari gateway",
            $"Reservasi #{b.Id}: refund terkonfirmasi Rp {total:N0}. Sisa permintaan menunggu konfirmasi penyedia pembayaran."
        );
        await db.Commit();
    }

    private static bool SecurityCompare(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(a.ToLowerInvariant()),
            Encoding.UTF8.GetBytes(b.ToLowerInvariant())
        );
}

public static class Payments
{
    public sealed record SandboxInput(string Result);

    public sealed record ManualInput(string Reference, string Reason);

    public static void MapPayments(this WebApplication app)
    {
        app.MapPost(
            "/api/bookings/{id:long}/payment",
            async (long id, HttpContext c, Database db, PaymentService service) =>
                Results.Ok(await service.Create(await Bookings.Access(db, c, id)))
        );
        app.MapPost(
            "/api/payments/midtrans/webhook",
            async (JsonElement payload, PaymentService service) =>
            {
                await service.MidtransEvent(payload);
                return Results.Ok(new { received = true });
            }
        );
        app.MapPost(
            "/api/bookings/{id:long}/sandbox-payment",
            async (long id, SandboxInput r, HttpContext c, Database db, PaymentService service) =>
            {
                if (!service.Local)
                    throw new ApiException(404, "Mode uji lokal tidak aktif.");
                await Bookings.Access(db, c, id);
                var p = await db.One<Payment>(
                    "SELECT * FROM Payments WHERE BookingId=@id AND Provider='LocalSandbox'",
                    new { id }
                ) ?? throw new ApiException(400, "Buat transaksi terlebih dahulu.");
                if (r.Result != "Paid" && r.Result != "Failed" && r.Result != "Expired")
                    throw new ApiException(400, "Hasil uji tidak valid.");
                await service.Apply(
                    p.Reference,
                    p.Amount,
                    r.Result,
                    Security.Hash(p.Reference + r.Result),
                    new { source = "LocalSandbox", r.Result }
                );
                return Results.Ok(new { message = "Hasil pembayaran sandbox diproses." });
            }
        );
        app.MapPost(
            "/api/manage/bookings/{id:long}/manual-payment",
            async (long id, ManualInput r, HttpContext c, Database db, PaymentService service) =>
            {
                var b = await Bookings.Access(db, c, id);
                await Security.HotelRole(db, c, b.HotelId, "Manager");
                var reason = Security.Text(r.Reason, 2000);
                var reference = Security.Text(r.Reference, 120);
                await db.Begin(b.HotelId);
                b = (await db.One<Booking>("SELECT * FROM Bookings WHERE Id=@id", new { id }))!;
                if (b.Status != "Pending Payment" || b.ExpiresAt <= DateTime.UtcNow)
                    throw new ApiException(409, "Reservasi tidak dapat dibayar.");
                if (
                    await db.One<int>(
                        "SELECT COUNT(*) FROM Payments WHERE BookingId=@id",
                        new { id }
                    ) > 0
                )
                    throw new ApiException(
                        409,
                        "Transaksi online telah dibuat. Gunakan transaksi tersebut."
                    );
                await db.Exec(
                    "INSERT INTO Payments(BookingId,Reference,Provider,Amount,Status,CreatedAt) VALUES(@id,@reference,'Manual',@Total,'Pending',UTC_TIMESTAMP(6))",
                    new
                    {
                        id,
                        reference,
                        b.Total,
                    }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "ManualPayment",
                    "Booking",
                    id,
                    new { reference, reason }
                );
                await db.Commit();
                await service.Apply(
                    reference,
                    b.Total,
                    "Paid",
                    Security.Hash(reference + "manual"),
                    new { reason, reference }
                );
                return Results.Ok(new { message = "Pembayaran manual tercatat." });
            }
        );
        app.MapPost(
            "/api/manage/payments/{id:long}/reconcile",
            async (long id, HttpContext c, Database db, PaymentService service) =>
            {
                var p = await db.One<Payment>("SELECT * FROM Payments WHERE Id=@id", new { id })
                    ?? throw new ApiException(404, "Transaksi tidak ditemukan.");
                var b = await Bookings.Access(db, c, p.BookingId);
                await Security.HotelRole(db, c, b.HotelId, "Manager");
                if (p.Provider != "Midtrans")
                    throw new ApiException(400, "Rekonsiliasi API hanya untuk Midtrans.");
                using var client = service.Gateway();
                var response = await client.GetAsync(
                    $"https://api.sandbox.midtrans.com/v2/{Uri.EscapeDataString(p.Reference)}/status"
                );
                if (!response.IsSuccessStatusCode)
                    throw new ApiException(502, "Status gateway belum tersedia.");
                var j = await response.Content.ReadFromJsonAsync<JsonElement>();
                await service.MidtransEvent(j);
                return Results.Ok(new { message = "Rekonsiliasi selesai." });
            }
        );
        app.MapPost(
            "/api/manage/refunds/{id:long}/process",
            async (long id, ManualInput r, HttpContext c, Database db, PaymentService service) =>
            {
                var refund = await db.One<RefundRow>(
                    "SELECT r.*,p.BookingId,p.Reference PaymentReference,p.Provider FROM Refunds r JOIN Payments p ON p.Id=r.PaymentId WHERE r.Id=@id",
                    new { id }
                ) ?? throw new ApiException(404, "Refund tidak ditemukan.");
                var b = await Bookings.Access(db, c, refund.BookingId);
                await Security.HotelRole(db, c, b.HotelId, "Manager");
                var reason = Security.Text(r.Reason, 2000);
                await db.Begin(b.HotelId);
                var status = await db.One<string>(
                    "SELECT Status FROM Refunds WHERE Id=@id",
                    new { id }
                );
                if (status == "Processed")
                {
                    await db.Commit();
                    return Results.Ok(new { message = "Refund telah diproses." });
                }
                if (status == "Processing")
                {
                    await db.Commit();
                    return Results.Ok(
                        new
                        {
                            message = "Refund sudah diajukan; menunggu konfirmasi bank. Gunakan rekonsiliasi untuk memeriksa status.",
                        }
                    );
                }
                string reference = Security.Text(r.Reference, 160);
                if (refund.Provider == "Midtrans")
                {
                    using var client = service.Gateway();
                    var response = await client.PostAsJsonAsync(
                        $"https://api.sandbox.midtrans.com/v2/{Uri.EscapeDataString(refund.PaymentReference)}/refund",
                        new
                        {
                            refund_key = refund.Reference,
                            amount = refund.Amount,
                            reason,
                        }
                    );
                    if (!response.IsSuccessStatusCode)
                        throw new ApiException(
                            502,
                            "Gateway belum mengonfirmasi refund. Status tetap menunggu."
                        );
                    var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                    if (
                        !result.TryGetProperty("status_code", out var sc)
                        || sc.GetString() != "200"
                    )
                        throw new ApiException(
                            502,
                            "Refund belum berhasil. Cek gateway dan rekonsiliasi."
                        );
                    await db.Exec(
                        "UPDATE Refunds SET Status='Processing' WHERE Id=@id",
                        new { id }
                    );
                    await db.Audit(
                        Security.Current(c).Id,
                        b.HotelId,
                        "RefundSubmittedToGateway",
                        "Refund",
                        id,
                        new
                        {
                            refund.Reference,
                            reason,
                            response = result,
                        }
                    );
                    await db.Notify(
                        b.UserId,
                        b.HotelId,
                        "Refund sedang diproses gateway",
                        $"Refund Rp {refund.Amount:N0} diajukan ke Midtrans dan menunggu konfirmasi bank."
                    );
                    await db.Commit();
                    return Results.Ok(
                        new
                        {
                            message = "Refund diajukan. Menunggu webhook konfirmasi bank; gunakan rekonsiliasi untuk memeriksa status.",
                        }
                    );
                }
                await db.Exec(
                    "UPDATE Refunds SET Status='Processed',Reference=@reference,ProcessedAt=UTC_TIMESTAMP(6) WHERE Id=@id; UPDATE Payments SET Status='Refunded' WHERE Id=@paymentId",
                    new
                    {
                        reference,
                        id,
                        paymentId = refund.PaymentId,
                    }
                );
                await db.Audit(
                    Security.Current(c).Id,
                    b.HotelId,
                    "RefundProcessed",
                    "Refund",
                    id,
                    new
                    {
                        reference,
                        reason,
                        refund.Amount,
                    }
                );
                await db.Notify(
                    b.UserId,
                    b.HotelId,
                    "Refund telah diproses",
                    $"Refund Rp {refund.Amount:N0}. Referensi: {reference}."
                );
                await db.Commit();
                return Results.Ok(new { message = "Refund tercatat berhasil." });
            }
        );
        app.MapGet("/api/bookings/{id:long}/receipt", async (long id, HttpContext c, Database db) =>
        {
            var b = await Bookings.Access(db, c, id);
            var p = await db.One<Payment>("SELECT * FROM Payments WHERE BookingId=@id", new { id })
                ?? throw new ApiException(404, "Belum ada pembayaran.");
            var content =
                $"HotelEase — Bukti transaksi\nReservasi: {b.Code ?? b.Id.ToString()}\nReferensi: {p.Reference}\nMetode: {p.Provider}\nStatus: {p.Status}\nKamar: IDR {b.Subtotal:0}\nPajak: IDR {b.Tax:0}\nLayanan: IDR {b.Service:0}\nBiaya tambahan: IDR {b.ExtraFee:0}\nTotal: IDR {b.Total:0}\n";
            return Results.File(Encoding.UTF8.GetBytes(content), "text/plain", $"receipt-{id}.txt");
        });
    }

    public sealed class RefundRow
    {
        public long Id { get; set; }
        public long PaymentId { get; set; }
        public long BookingId { get; set; }
        public decimal Amount { get; set; }
        public string Reference { get; set; } = "";
        public string PaymentReference { get; set; } = "";
        public string Provider { get; set; } = "";
    }
}
