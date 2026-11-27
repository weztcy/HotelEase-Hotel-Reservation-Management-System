namespace HotelEase.Api.Domain;

public sealed class User
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";

    [System.Text.Json.Serialization.JsonIgnore]
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "Customer";
    public bool Active { get; set; } = true;
    public bool Verified { get; set; }
}

public sealed class Hotel
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string City { get; set; } = "";
    public string Address { get; set; } = "";
    public string Description { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public string Facilities { get; set; } = "Wi-Fi";
    public string Photos { get; set; } = "";
    public string Policies { get; set; } = "";
    public string Timezone { get; set; } = "Asia/Jakarta";
    public string CheckInTime { get; set; } = "14:00";
    public string CheckOutTime { get; set; } = "12:00";
    public int CancellationHours { get; set; } = 24;
    public decimal TaxPercent { get; set; } = 10;
    public decimal ServicePercent { get; set; } = 5;
    public decimal ExtraFee { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
}

public sealed class RoomType
{
    public long Id { get; set; }
    public long HotelId { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Capacity { get; set; } = 2;
    public int Size { get; set; } = 28;
    public decimal BasePrice { get; set; }
    public decimal? WeekendPrice { get; set; }
    public string Facilities { get; set; } = "";
    public string Photos { get; set; } = "";
}

public sealed class Room
{
    public long Id { get; set; }
    public long HotelId { get; set; }
    public long RoomTypeId { get; set; }
    public string Number { get; set; } = "";
    public string Status { get; set; } = "Ready";
    public string HousekeepingStatus { get; set; } = "Inspected";
}

public sealed class Booking
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long HotelId { get; set; }
    public string? Code { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public string GuestName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Notes { get; set; } = "";
    public string Status { get; set; } = "Pending Payment";
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Service { get; set; }
    public decimal ExtraFee { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public int CancellationHours { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public DateTime? CheckedOutAt { get; set; }
    public string CancellationReason { get; set; } = "";
    public string? IdentityReference { get; set; }
}

public sealed record BookingItemInput(
    long RoomTypeId,
    int Quantity,
    string[] Guests,
    long? RatePlanId = null
);

public sealed record BookingInput(
    long HotelId,
    DateTime CheckIn,
    DateTime CheckOut,
    int Adults,
    int Children,
    string GuestName,
    string Email,
    string Phone,
    string Notes,
    BookingItemInput[] Items,
    long? CustomerId = null
);

public sealed record Selection(long RoomTypeId, int Quantity, long? RatePlanId = null);

public sealed record QuoteInput(
    long HotelId,
    DateTime CheckIn,
    DateTime CheckOut,
    int Adults,
    int Children,
    Selection[] Items
);

public sealed record NightPrice(string Date, decimal Price);

public sealed record QuoteLine(
    long RoomTypeId,
    string Name,
    int Quantity,
    int Capacity,
    List<NightPrice> Nights,
    decimal Subtotal,
    long? RatePlanId = null,
    string RatePlanName = "Standar"
);

public sealed record PriceQuote(
    int Nights,
    List<QuoteLine> Items,
    decimal Subtotal,
    decimal Tax,
    decimal Service,
    decimal ExtraFee,
    decimal Discount,
    decimal Total,
    int CancellationHours
);

public sealed class ApiException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
