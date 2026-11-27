using System.Net.Mail;
using HotelEase.Api.Domain;
using HotelEase.Api.Modules;

namespace HotelEase.Api.Infrastructure;

public sealed class OperationsWorker(
    IServiceScopeFactory scopes,
    IConfiguration cfg,
    ILogger<OperationsWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(20));
        do
        {
            try
            {
                await Tick();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Background operations failed; retrying next cycle.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    async Task Tick()
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Database>();
        var inv = scope.ServiceProvider.GetRequiredService<Inventory>();
        foreach (
            var id in await db.All<long>(
                "SELECT DISTINCT HotelId FROM Bookings WHERE Status='Pending Payment' AND ExpiresAt<=UTC_TIMESTAMP(6)"
            )
        )
        {
            await db.Begin(id);
            await inv.Expire(id);
            await db.Commit();
        }
        foreach (var h in await db.All<Hotel>("SELECT * FROM Hotels WHERE Status='Active'"))
        {
            var tomorrow = Security.Today(h).AddDays(1);
            var bookings = await db.All<Booking>(
                "SELECT * FROM Bookings WHERE HotelId=@Id AND CheckIn=@tomorrow AND Status='Confirmed' AND NOT EXISTS (SELECT 1 FROM Notifications n WHERE n.UserId=Bookings.UserId AND n.Subject=CONCAT('Pengingat check-in #',Bookings.Id))",
                new { h.Id, tomorrow }
            );
            foreach (var b in bookings)
                await db.Notify(
                    b.UserId,
                    h.Id,
                    $"Pengingat check-in #{b.Id}",
                    $"Besok Anda menginap di {h.Name}. Kode: {b.Code}. Check-in mulai {h.CheckInTime} ({h.Timezone})."
                );
        }
        var pending = await db.All<MailRow>(
            "SELECT n.*,u.Email FROM Notifications n JOIN Users u ON u.Id=n.UserId WHERE n.Status='Pending' AND n.Attempts<10 ORDER BY n.Id LIMIT 20"
        );
        foreach (var n in pending)
        {
            try
            {
                using var smtp = new SmtpClient(
                    cfg["Mail:Host"] ?? "mailpit",
                    int.Parse(cfg["Mail:Port"] ?? "1025")
                );
                smtp.EnableSsl = cfg["Mail:UseTls"] == "true";
                if (!string.IsNullOrEmpty(cfg["Mail:Username"]))
                    smtp.Credentials = new System.Net.NetworkCredential(
                        cfg["Mail:Username"],
                        cfg["Mail:Password"]
                    );
                using var mail = new MailMessage(
                    cfg["Mail:From"] ?? "noreply@hotelease.test",
                    n.Email,
                    n.Subject,
                    n.Body
                );
                await smtp.SendMailAsync(mail);
                await db.Exec(
                    "UPDATE Notifications SET Status='Sent',SentAt=UTC_TIMESTAMP(6),Attempts=Attempts+1 WHERE Id=@Id",
                    n
                );
            }
            catch (Exception ex)
            {
                logger.LogWarning("Notification {Id} pending: {Error}", n.Id, ex.Message);
                await db.Exec("UPDATE Notifications SET Attempts=Attempts+1 WHERE Id=@Id", n);
            }
        }
    }

    public sealed class MailRow
    {
        public long Id { get; set; }
        public string Email { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Body { get; set; } = "";
    }
}
