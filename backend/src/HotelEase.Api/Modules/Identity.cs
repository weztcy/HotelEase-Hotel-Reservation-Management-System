using HotelEase.Api.Domain;
using HotelEase.Api.Infrastructure;

namespace HotelEase.Api.Modules;

public static class Identity
{
    public sealed record RegisterInput(string Name, string Email, string Phone, string Password);

    public sealed record LoginInput(string Email, string Password);

    public sealed record ProfileInput(string Name, string Phone);

    public sealed record EmailInput(string Email);

    public sealed record ResetInput(string Token, string Password);

    public sealed record TokenInput(string Token);

    public static void MapIdentity(this WebApplication app)
    {
        app.MapPost("/api/auth/register", async (RegisterInput r, Database db) =>
            {
                var id = await db.Insert(
                    "INSERT INTO Users(Name,Email,Phone,PasswordHash) VALUES(@Name,@Email,@Phone,@PasswordHash)",
                    new
                    {
                        Name = Security.Text(r.Name, 120),
                        Email = Security.Email(r.Email),
                        Phone = Security.Text(r.Phone, 40),
                        PasswordHash = Security.Password(r.Password),
                    }
                );
                await db.Audit(id, null, "Register", "User", id, new { });
                return Results.Ok(await CreateSession(db, id));
            })
            .RequireRateLimiting("auth");
        app.MapPost("/api/auth/login", async (LoginInput r, Database db) =>
            {
                var u = await db.One<User>(
                    "SELECT * FROM Users WHERE Email=@email",
                    new { email = r.Email.Trim().ToLowerInvariant() }
                );
                if (u == null || !u.Active || !Security.Verify(r.Password, u.PasswordHash))
                    throw new ApiException(
                        401,
                        "Email atau kata sandi salah, atau akun tidak aktif."
                    );
                return Results.Ok(await CreateSession(db, u.Id));
            })
            .RequireRateLimiting("auth");
        app.MapGet("/api/auth/me", async (HttpContext c, Database db) =>
            new
            {
                User = Security.Current(c),
                Hotels = await db.Rows(
                    "SELECT h.Id,h.Name,hu.Role FROM HotelUsers hu JOIN Hotels h ON h.Id=hu.HotelId WHERE hu.UserId=@Id AND hu.Active=TRUE",
                    new { Security.Current(c).Id }
                ),
            }
        );
        app.MapPost("/api/auth/logout", async (HttpContext c, Database db) =>
        {
            await db.Exec(
                "DELETE FROM Sessions WHERE TokenHash=@hash",
                new
                {
                    hash = Security.Hash(
                        c.Request.Headers.Authorization.ToString().Replace("Bearer ", "")
                    ),
                }
            );
            return Results.NoContent();
        });
        app.MapPut("/api/account/profile", async (ProfileInput r, HttpContext c, Database db) =>
        {
            var u = Security.Current(c);
            await db.Exec(
                "UPDATE Users SET Name=@Name,Phone=@Phone WHERE Id=@Id",
                new
                {
                    Name = Security.Text(r.Name, 120),
                    Phone = Security.Text(r.Phone, 40),
                    u.Id,
                }
            );
            return Results.Ok(await db.One<User>("SELECT * FROM Users WHERE Id=@Id", new { u.Id }));
        });
        app.MapPost(
                "/api/auth/forgot-password",
                async (EmailInput r, Database db, IConfiguration cfg) =>
                {
                    var u = await db.One<User>(
                        "SELECT * FROM Users WHERE Email=@email AND Active=TRUE",
                        new { email = r.Email.Trim().ToLowerInvariant() }
                    );
                    if (u != null)
                        await SendToken(db, u, "Reset", cfg);
                    return Results.Ok(
                        new { message = "Jika email terdaftar, tautan pemulihan telah dikirim." }
                    );
                }
            )
            .RequireRateLimiting("auth");
        app.MapPost("/api/auth/reset-password", async (ResetInput r, Database db) =>
            {
                var hash = Security.Hash(r.Token);
                var uid = await db.One<long?>(
                    "SELECT UserId FROM AccountTokens WHERE TokenHash=@hash AND Purpose='Reset' AND Used=FALSE AND ExpiresAt>UTC_TIMESTAMP(6)",
                    new { hash }
                );
                if (uid == null)
                    throw new ApiException(400, "Tautan tidak valid atau kedaluwarsa.");
                await db.Open();
                using var tx = await db.Connection.BeginTransactionAsync();
                var changed = await Dapper.SqlMapper.ExecuteAsync(
                    db.Connection,
                    "UPDATE AccountTokens SET Used=TRUE WHERE TokenHash=@hash AND Used=FALSE",
                    new { hash },
                    tx
                );
                if (changed != 1)
                    throw new ApiException(409, "Token sudah digunakan.");
                await Dapper.SqlMapper.ExecuteAsync(
                    db.Connection,
                    "UPDATE Users SET PasswordHash=@password WHERE Id=@uid; DELETE FROM Sessions WHERE UserId=@uid",
                    new { password = Security.Password(r.Password), uid },
                    tx
                );
                await tx.CommitAsync();
                return Results.Ok(new { message = "Kata sandi diperbarui. Silakan masuk." });
            })
            .RequireRateLimiting("auth");
        app.MapPost(
            "/api/account/verification",
            async (HttpContext c, Database db, IConfiguration cfg) =>
            {
                await SendToken(db, Security.Current(c), "Verify", cfg);
                return Results.Ok(new { message = "Tautan verifikasi dikirim." });
            }
        );
        app.MapPost("/api/auth/verify", async (TokenInput r, Database db) =>
        {
            var hash = Security.Hash(r.Token);
            var id = await db.One<long?>(
                "SELECT UserId FROM AccountTokens WHERE TokenHash=@hash AND Purpose='Verify' AND Used=FALSE AND ExpiresAt>UTC_TIMESTAMP(6)",
                new { hash }
            );
            if (id == null)
                throw new ApiException(400, "Token tidak valid.");
            await db.Exec(
                "UPDATE Users SET Verified=TRUE WHERE Id=@id; UPDATE AccountTokens SET Used=TRUE WHERE TokenHash=@hash",
                new { id, hash }
            );
            return Results.Ok(new { message = "Email terverifikasi." });
        });
        app.MapGet("/api/account/notifications", async (HttpContext c, Database db) =>
            await db.Rows(
                "SELECT Id,Subject,Body,Status,CreatedAt FROM Notifications WHERE UserId=@Id ORDER BY Id DESC LIMIT 100",
                new { Security.Current(c).Id }
            )
        );
    }

    public static async Task<object> CreateSession(Database db, long id)
    {
        var token = Security.Token();
        await db.Exec(
            "INSERT INTO Sessions(TokenHash,UserId,ExpiresAt) VALUES(@hash,@id,DATE_ADD(UTC_TIMESTAMP(6),INTERVAL 8 HOUR))",
            new { hash = Security.Hash(token), id }
        );
        return new
        {
            token,
            user = await db.One<User>("SELECT * FROM Users WHERE Id=@id", new { id }),
        };
    }

    public static async Task SendToken(Database db, User user, string purpose, IConfiguration cfg)
    {
        var token = Security.Token();
        await db.Exec(
            "INSERT INTO AccountTokens(TokenHash,UserId,Purpose,ExpiresAt) VALUES(@hash,@id,@purpose,DATE_ADD(UTC_TIMESTAMP(6),INTERVAL 1 HOUR))",
            new
            {
                hash = Security.Hash(token),
                id = user.Id,
                purpose,
            }
        );
        var path = purpose == "Reset" ? "reset-password" : "verify-email";
        await db.Notify(
            user.Id,
            null,
            purpose == "Reset" ? "Pulihkan kata sandi HotelEase" : "Verifikasi email HotelEase",
            $"Buka {cfg["PublicUrl"]}/{path}?token={token}\nTautan berlaku 1 jam."
        );
    }
}
