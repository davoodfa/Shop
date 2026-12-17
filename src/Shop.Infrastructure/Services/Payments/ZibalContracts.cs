using System.Text.Json.Serialization;

namespace Shop.Infrastructure.Services.Payments;

public class ZibalRequestPayload
{
    [JsonPropertyName("merchant")]
    public string Merchant { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public long Amount { get; set; } // in Rials

    [JsonPropertyName("callbackUrl")]
    public string CallbackUrl { get; set; } = string.Empty;

    [JsonPropertyName("orderId")]
    public string? OrderId { get; set; }

    [JsonPropertyName("mobile")]
    public string? Mobile { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

public class ZibalRequestResponse
{
    [JsonPropertyName("trackId")]
    public long? TrackId { get; set; }

    [JsonPropertyName("result")]
    public int Result { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }
}

public class ZibalVerifyPayload
{
    [JsonPropertyName("merchant")]
    public string Merchant { get; set; } = string.Empty;

    [JsonPropertyName("trackId")]
    public long TrackId { get; set; }
}

public class ZibalVerifyResponse
{
    [JsonPropertyName("result")]
    public int Result { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("amount")]
    public long? Amount { get; set; }

    [JsonPropertyName("orderId")]
    public string? OrderId { get; set; }

    [JsonPropertyName("paidAt")]
    public string? PaidAt { get; set; }

    [JsonPropertyName("refNumber")]
    public object? RefNumber { get; set; }

    [JsonPropertyName("cardNumber")]
    public string? CardNumber { get; set; }

    [JsonPropertyName("status")]
    public int? Status { get; set; }
}
