using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EduHub.Presentation.Infrastructure;

/// <summary>Verifies Paymob transaction callback signatures using the documented field order.</summary>
public class PaymobWebhookVerifier
{
    private readonly IConfiguration _configuration;

    public PaymobWebhookVerifier(IConfiguration configuration) => _configuration = configuration;

    public bool IsValid(JsonElement root, string? suppliedHmac)
    {
        if (!root.TryGetProperty("obj", out JsonElement obj)) return false;
        return IsValidTransaction(obj, suppliedHmac);
    }

    public bool IsValidTransaction(JsonElement obj, string? suppliedHmac)
    {
        string? secret = _configuration["Paymob:HmacSecret"];
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(suppliedHmac) ||
            suppliedHmac.Length != 128)
            return false;

        try
        {
            string[] values =
            {
                Get(obj, "amount_cents"), Get(obj, "created_at"), Get(obj, "currency"),
                Get(obj, "error_occured"), Get(obj, "has_parent_transaction"), Get(obj, "id"),
                Get(obj, "integration_id"), Get(obj, "is_3d_secure"), Get(obj, "is_auth"),
                Get(obj, "is_capture"), Get(obj, "is_refunded"), Get(obj, "is_standalone_payment"),
                Get(obj, "is_voided"), Get(obj.GetProperty("order"), "id"), Get(obj, "owner"),
                Get(obj, "pending"), GetNested(obj, "source_data", "pan"),
                GetNested(obj, "source_data", "sub_type"), GetNested(obj, "source_data", "type"),
                Get(obj, "success")
            };
            byte[] message = Encoding.UTF8.GetBytes(string.Concat(values));
            byte[] key = Encoding.UTF8.GetBytes(secret);
            byte[] computed = HMACSHA512.HashData(key, message);
            byte[] supplied = Convert.FromHexString(suppliedHmac);
            return supplied.Length == computed.Length && CryptographicOperations.FixedTimeEquals(computed, supplied);
        }
        catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException or FormatException or ArgumentException)
        {
            return false;
        }
    }

    private static string Get(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out JsonElement value))
            throw new InvalidOperationException($"Paymob callback field {name} is missing.");
        if (value.ValueKind == JsonValueKind.Null) return string.Empty;
        return value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();
    }

    private static string GetNested(JsonElement element, string parent, string name)
    {
        if (!element.TryGetProperty(parent, out JsonElement nested) || nested.ValueKind == JsonValueKind.Null)
            return string.Empty;
        return Get(nested, name);
    }
}
