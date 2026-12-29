using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Globalization;

namespace EduHub.Presentation.Infrastructure;

public record PaymobCheckout(string CheckoutUrl, long OrderId);

/// <summary>Creates a Paymob Unified Checkout intention without exposing the secret key.</summary>
public class PaymobIntentionService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public PaymobIntentionService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public void EnsureConfigured()
    {
        _ = RequiredSetting("Paymob:SecretKey");
        _ = RequiredSetting("Paymob:PublicKey");
        _ = RequiredSetting("Paymob:NotificationUrl");
        _ = RequiredSetting("Paymob:ReturnUrl");
        _ = RequiredSetting("Paymob:CourseReturnUrl");
        _ = RequiredSetting("Paymob:UsageReturnUrl");
        if ((_configuration.GetSection("Paymob:PaymentMethodIds").Get<int[]>() ?? Array.Empty<int>()).Length == 0)
            throw new InvalidOperationException("Paymob:PaymentMethodIds must contain at least one configured integration ID.");
    }

    public string GetPlatformMerchantId() => RequiredSetting("Paymob:PlatformMerchantId");

    public async Task<PaymobCheckout> CreateCouponCheckoutAsync(
        long batchId,
        decimal amountEgp,
        string teacherName,
        string teacherPhone,
        string? teacherEmail,
        CancellationToken cancellationToken = default)
    {
        EnsureConfigured();
        string secretKey = RequiredSetting("Paymob:SecretKey");
        string publicKey = RequiredSetting("Paymob:PublicKey");
        string notificationUrl = RequiredSetting("Paymob:NotificationUrl");
        string returnUrl = RequiredSetting("Paymob:ReturnUrl");
        UriBuilder returnUri = new UriBuilder(returnUrl);
        string existingQuery = returnUri.Query.TrimStart('?');
        returnUri.Query = string.IsNullOrEmpty(existingQuery)
            ? $"batchId={batchId}"
            : $"{existingQuery}&batchId={batchId}";
        int[] paymentMethodIds = _configuration.GetSection("Paymob:PaymentMethodIds").Get<int[]>() ?? Array.Empty<int>();

        int amountCents = checked((int)decimal.Round(amountEgp * 100m, 0, MidpointRounding.AwayFromZero));
        string[] names = teacherName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        string firstName = names.Length == 0 ? "Teacher" : names[0];
        string lastName = names.Length < 2 ? firstName : names[1];
        var payload = new
        {
            amount = amountCents,
            currency = "EGP",
            payment_methods = paymentMethodIds,
            items = new[] { new { name = $"Offline coupons batch {batchId}", amount = amountCents, description = "One-month TeacherSpace access coupons", quantity = 1 } },
            billing_data = new
            {
                apartment = "NA", first_name = firstName, last_name = lastName,
                street = "NA", building = "NA", phone_number = teacherPhone,
                city = "Cairo", country = "EG", email = string.IsNullOrWhiteSpace(teacherEmail) ? "no-reply@eduhub.local" : teacherEmail,
                floor = "NA", state = "Cairo", postal_code = "NA"
            },
            special_reference = $"EduHub:OfflineCoupon:{batchId}",
            notification_url = notificationUrl,
            redirection_url = returnUri.Uri.ToString()
        };

        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://accept.paymob.com/v1/intention/");
        request.Headers.Authorization = new AuthenticationHeaderValue("Token", secretKey);
        request.Content = JsonContent.Create(payload);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Paymob did not create the checkout intention (HTTP {(int)response.StatusCode}).");

        return ParseCheckout(responseBody, publicKey);
    }

    public async Task<PaymobCheckout> CreateCourseCheckoutAsync(
        long paymentId,
        string courseTitle,
        decimal totalAmountEgp,
        decimal platformFeeEgp,
        string platformMerchantId,
        string teacherMerchantId,
        string studentName,
        string studentPhone,
        string? studentEmail,
        CancellationToken cancellationToken = default)
    {
        EnsureConfigured();
        string secretKey = RequiredSetting("Paymob:SecretKey");
        string publicKey = RequiredSetting("Paymob:PublicKey");
        string notificationUrl = RequiredSetting("Paymob:NotificationUrl");
        string returnUrl = RequiredSetting("Paymob:CourseReturnUrl");
        if (!long.TryParse(platformMerchantId, NumberStyles.None, CultureInfo.InvariantCulture, out long platformMid) || platformMid <= 0 ||
            !long.TryParse(teacherMerchantId, NumberStyles.None, CultureInfo.InvariantCulture, out long teacherMid) || teacherMid <= 0)
            throw new InvalidOperationException("Paymob split recipient merchant IDs must be positive numeric IDs.");
        string[] names = studentName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        string firstName = names.Length == 0 ? "Student" : names[0];
        string lastName = names.Length < 2 ? firstName : names[1];
        int totalCents = ToCents(totalAmountEgp);
        int platformCents = ToCents(platformFeeEgp);
        int teacherCents = totalCents - platformCents;
        if (platformCents < 0 || teacherCents < 0)
            throw new InvalidOperationException("The saved payment split is invalid.");

        var splits = new List<object>();
        if (platformCents > 0) splits.Add(new { mid = platformMid, amount_cents = platformCents, description = "EduHub platform fee" });
        if (teacherCents > 0) splits.Add(new { mid = teacherMid, amount_cents = teacherCents, description = "Teacher course payment" });
        UriBuilder returnUri = new UriBuilder(returnUrl);
        string existingQuery = returnUri.Query.TrimStart('?');
        string paymentQuery = $"coursePaymentId={paymentId}";
        returnUri.Query = string.IsNullOrEmpty(existingQuery) ? paymentQuery : $"{existingQuery}&{paymentQuery}";

        var payload = new
        {
            amount = totalCents,
            currency = "EGP",
            payment_methods = _configuration.GetSection("Paymob:PaymentMethodIds").Get<int[]>() ?? Array.Empty<int>(),
            split_amounts = splits,
            items = new[] { new { name = courseTitle, amount = totalCents, description = $"Course payment {paymentId}", quantity = 1 } },
            billing_data = new
            {
                apartment = "NA", first_name = firstName, last_name = lastName,
                street = "NA", building = "NA", phone_number = studentPhone,
                city = "Cairo", country = "EG", email = string.IsNullOrWhiteSpace(studentEmail) ? "no-reply@eduhub.local" : studentEmail,
                floor = "NA", state = "Cairo", postal_code = "NA"
            },
            special_reference = $"EduHub:CoursePayment:{paymentId}",
            notification_url = notificationUrl,
            redirection_url = returnUri.Uri.ToString()
        };

        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://accept.paymob.com/v1/intention/");
        request.Headers.Authorization = new AuthenticationHeaderValue("Token", secretKey);
        request.Content = JsonContent.Create(payload);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Paymob did not create the course checkout intention (HTTP {(int)response.StatusCode}).");
        return ParseCheckout(responseBody, publicKey);
    }

    public async Task<PaymobCheckout> CreateUsageStatementCheckoutAsync(
        long statementId,
        decimal amountEgp,
        string teacherName,
        string teacherPhone,
        string? teacherEmail,
        CancellationToken cancellationToken = default)
    {
        EnsureConfigured();
        string secretKey = RequiredSetting("Paymob:SecretKey");
        string publicKey = RequiredSetting("Paymob:PublicKey");
        string notificationUrl = RequiredSetting("Paymob:NotificationUrl");
        string returnUrl = RequiredSetting("Paymob:UsageReturnUrl");
        UriBuilder returnUri = new UriBuilder(returnUrl);
        string query = returnUri.Query.TrimStart('?');
        string statementQuery = $"statementId={statementId}";
        returnUri.Query = string.IsNullOrEmpty(query) ? statementQuery : $"{query}&{statementQuery}";
        int amountCents = ToCents(amountEgp);
        string[] names = teacherName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        string firstName = names.Length == 0 ? "Teacher" : names[0];
        string lastName = names.Length < 2 ? firstName : names[1];
        var payload = new
        {
            amount = amountCents,
            currency = "EGP",
            payment_methods = _configuration.GetSection("Paymob:PaymentMethodIds").Get<int[]>() ?? Array.Empty<int>(),
            items = new[] { new { name = $"Teacher video usage statement {statementId}", amount = amountCents, description = "Platform video upload fees", quantity = 1 } },
            billing_data = new
            {
                apartment = "NA", first_name = firstName, last_name = lastName,
                street = "NA", building = "NA", phone_number = teacherPhone,
                city = "Cairo", country = "EG", email = string.IsNullOrWhiteSpace(teacherEmail) ? "no-reply@eduhub.local" : teacherEmail,
                floor = "NA", state = "Cairo", postal_code = "NA"
            },
            special_reference = $"EduHub:UsageStatement:{statementId}",
            notification_url = notificationUrl,
            redirection_url = returnUri.Uri.ToString()
        };
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://accept.paymob.com/v1/intention/");
        request.Headers.Authorization = new AuthenticationHeaderValue("Token", secretKey);
        request.Content = JsonContent.Create(payload);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Paymob did not create the usage statement checkout (HTTP {(int)response.StatusCode}).");
        return ParseCheckout(responseBody, publicKey);
    }

    private static int ToCents(decimal amountEgp) =>
        checked((int)decimal.Round(amountEgp * 100m, 0, MidpointRounding.AwayFromZero));

    private static PaymobCheckout ParseCheckout(string responseBody, string publicKey)
    {
        using JsonDocument document = JsonDocument.Parse(responseBody);
        JsonElement root = document.RootElement;
        if (!root.TryGetProperty("client_secret", out JsonElement clientSecretElement) ||
            string.IsNullOrWhiteSpace(clientSecretElement.GetString()))
            throw new InvalidOperationException("Paymob response did not include a checkout client secret.");
        long orderId;
        if (root.TryGetProperty("intention_order_id", out JsonElement intentionOrderElement) && intentionOrderElement.TryGetInt64(out long intentionOrderId))
            orderId = intentionOrderId;
        else if (root.TryGetProperty("order_id", out JsonElement orderIdElement) && orderIdElement.TryGetInt64(out long directOrderId))
            orderId = directOrderId;
        else if (root.TryGetProperty("order", out JsonElement orderElement) &&
                 orderElement.TryGetProperty("id", out JsonElement nestedOrderId) && nestedOrderId.TryGetInt64(out long parsedOrderId))
            orderId = parsedOrderId;
        else
            throw new InvalidOperationException("Paymob response did not include an order ID for callback matching.");

        string clientSecret = Uri.EscapeDataString(clientSecretElement.GetString()!);
        string checkoutUrl = $"https://accept.paymob.com/unifiedcheckout/?publicKey={Uri.EscapeDataString(publicKey)}&clientSecret={clientSecret}";
        return new PaymobCheckout(checkoutUrl, orderId);
    }

    private string RequiredSetting(string key)
    {
        string? value = _configuration[key];
        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"Set {key} in User Secrets or environment variables before using Paymob.")
            : value;
    }
}
