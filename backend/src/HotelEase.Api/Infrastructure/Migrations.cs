namespace HotelEase.Api.Infrastructure;

public static class Migrations
{
    public static async Task Apply(Database db)
    {
        if (
            await db.One<int>(
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='RatePlans' AND COLUMN_NAME='AdjustmentPercent'"
            ) == 0
        )
            await db.Exec(
                "ALTER TABLE RatePlans ADD AdjustmentPercent DECIMAL(6,2) NOT NULL DEFAULT 0, ADD Refundable BOOLEAN NOT NULL DEFAULT TRUE, ADD Active BOOLEAN NOT NULL DEFAULT TRUE"
            );
    }
}
