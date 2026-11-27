using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dapper;
using HotelEase.Api.Domain;
using MySqlConnector;

namespace HotelEase.Api.Infrastructure;

public sealed class Database(IConfiguration config) : IAsyncDisposable
{
    public MySqlConnection Connection { get; } =
        new(
            config.GetConnectionString("MySql")
                ?? throw new InvalidOperationException("ConnectionStrings__MySql wajib diisi.")
        );
    public MySqlTransaction? Transaction { get; private set; }

    public async Task Open()
    {
        if (Connection.State != System.Data.ConnectionState.Open)
            await Connection.OpenAsync();
    }

    public async Task<int> Exec(string sql, object? args = null)
    {
        await Open();
        return await Connection.ExecuteAsync(sql, args, Transaction);
    }

    public async Task<IEnumerable<T>> All<T>(string sql, object? args = null)
    {
        await Open();
        return await Connection.QueryAsync<T>(sql, args, Transaction);
    }

    public async Task<IEnumerable<dynamic>> Rows(string sql, object? args = null)
    {
        await Open();
        return await Connection.QueryAsync(sql, args, Transaction);
    }

    public async Task<T?> One<T>(string sql, object? args = null)
    {
        await Open();
        return await Connection.QuerySingleOrDefaultAsync<T>(sql, args, Transaction);
    }

    public async Task<long> Insert(string sql, object? args = null)
    {
        await Open();
        return await Connection.ExecuteScalarAsync<long>(
            sql + "; SELECT LAST_INSERT_ID();",
            args,
            Transaction
        );
    }

    public async Task Begin(long hotelId)
    {
        await Open();
        Transaction = await Connection.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted
        );
        await Connection.ExecuteScalarAsync<long>(
            "SELECT Id FROM Hotels WHERE Id=@hotelId FOR UPDATE",
            new { hotelId },
            Transaction
        );
    }

    public async Task Commit()
    {
        if (Transaction != null)
        {
            await Transaction.CommitAsync();
            await Transaction.DisposeAsync();
            Transaction = null;
        }
    }

    public async Task Audit(
        long? actor,
        long? hotel,
        string action,
        string entity,
        long id,
        object detail
    ) =>
        await Exec(
            "INSERT INTO AuditLogs(ActorId,HotelId,Action,EntityType,EntityId,Detail,CreatedAt) VALUES(@actor,@hotel,@action,@entity,@id,@detail,UTC_TIMESTAMP(6))",
            new
            {
                actor,
                hotel,
                action,
                entity,
                id,
                detail = JsonSerializer.Serialize(detail),
            }
        );

    public async Task Notify(long user, long? hotel, string subject, string body) =>
        await Exec(
            "INSERT INTO Notifications(UserId,HotelId,Subject,Body,CreatedAt) VALUES(@user,@hotel,@subject,@body,UTC_TIMESTAMP(6))",
            new
            {
                user,
                hotel,
                subject,
                body,
            }
        );

    public async ValueTask DisposeAsync()
    {
        if (Transaction != null)
            await Transaction.DisposeAsync();
        await Connection.DisposeAsync();
    }
}

public static class Security
{
    public static string Token() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    public static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    public static string Password(string password)
    {
        ValidatePassword(password);
        var salt = RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(salt)
            + ":"
            + Convert.ToBase64String(
                Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32)
            );
    }

    public static bool Verify(string password, string hash)
    {
        try
        {
            var parts = hash.Split(':');
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromBase64String(parts[1]),
                Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    Convert.FromBase64String(parts[0]),
                    600000,
                    HashAlgorithmName.SHA256,
                    32
                )
            );
        }
        catch
        {
            return false;
        }
    }

    public static void ValidatePassword(string p)
    {
        if (p.Length < 10 || p.Length > 128)
            throw new ApiException(400, "Kata sandi harus 10–128 karakter.");
    }

    public static string Text(string value, int max = 190)
    {
        value = value.Trim();
        if (value.Length == 0 || value.Length > max)
            throw new ApiException(400, $"Isian wajib diisi, maksimal {max} karakter.");
        return value;
    }

    public static string Email(string value)
    {
        value = Text(value).ToLowerInvariant();
        if (
            !System.Net.Mail.MailAddress.TryCreate(value, out var address)
            || address.Address != value
        )
            throw new ApiException(400, "Email tidak valid.");
        return value;
    }

    public static User Current(HttpContext c) =>
        c.Items["user"] as User ?? throw new ApiException(401, "Silakan masuk terlebih dahulu.");

    public static User Admin(HttpContext c)
    {
        var u = Current(c);
        if (u.Role != "Admin")
            throw new ApiException(403, "Akses administrator diperlukan.");
        return u;
    }

    public static async Task<string> HotelRole(
        Database db,
        HttpContext c,
        long hotelId,
        params string[] allowed
    )
    {
        var u = Current(c);
        if (u.Role == "Admin")
            return "Admin";
        var role = await db.One<string>(
            "SELECT Role FROM HotelUsers WHERE UserId=@Id AND HotelId=@hotelId AND Active=TRUE",
            new { u.Id, hotelId }
        );
        if (role == null || (allowed.Length > 0 && !allowed.Contains(role)))
            throw new ApiException(403, "Anda tidak memiliki akses untuk hotel atau tindakan ini.");
        return role;
    }

    public static DateTime Today(Hotel h) =>
        TimeZoneInfo
            .ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(h.Timezone))
            .Date;

    public static DateTime LocalNow(Hotel h) =>
        TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById(h.Timezone)
        );
}
