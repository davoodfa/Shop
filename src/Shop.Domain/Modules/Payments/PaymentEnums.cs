using System.Text.Json.Serialization;

namespace Shop.Domain.Modules.Payments;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentStatus
{
    Pending = 1,
    Authorized = 2,
    Succeeded = 3,
    Failed = 4,
    Cancelled = 5,
    PartiallyRefunded = 6,
    Refunded = 7
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentTransactionType
{
    Initiation = 1,
    Authorization = 2,
    Capture = 3,
    Verification = 4,
    Refund = 5,
    Void = 6
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentTransactionStatus
{
    Success = 1,
    Failed = 2,
    Pending = 3
}
