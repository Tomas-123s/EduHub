using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Text.Json;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/payments/paymob/webhook")]
public class PaymobWebhookController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly OfflineCouponService _couponService;
    private readonly CoursePaymentService _coursePaymentService;
    private readonly TeacherUsageStatementService _usageStatementService;
    private readonly PaymobWebhookVerifier _verifier;

    public PaymobWebhookController(
        DatabaseConnectionFactory connectionFactory,
        OfflineCouponService couponService,
        CoursePaymentService coursePaymentService,
        TeacherUsageStatementService usageStatementService,
        PaymobWebhookVerifier verifier)
    {
        _connectionFactory = connectionFactory;
        _couponService = couponService;
        _coursePaymentService = coursePaymentService;
        _usageStatementService = usageStatementService;
        _verifier = verifier;
    }

    [AllowAnonymous]
    [DisableRateLimiting]
    [HttpPost]
    public async Task<IActionResult> Process(CancellationToken cancellationToken)
    {
        using JsonDocument body = await JsonDocument.ParseAsync(Request.Body, cancellationToken: cancellationToken);
        if (body.RootElement.TryGetProperty("transactions", out JsonElement splitTransactions) &&
            splitTransactions.ValueKind == JsonValueKind.Array)
        {
            List<JsonElement> captured = new List<JsonElement>();
            foreach (JsonElement splitTransaction in splitTransactions.EnumerateArray())
            {
                string? transactionHmac = splitTransaction.TryGetProperty("hmac", out JsonElement hmacElement)
                    ? hmacElement.GetString()
                    : null;
                if (!_verifier.IsValidTransaction(splitTransaction, transactionHmac))
                    return Unauthorized(new { error = "Invalid Paymob split transaction signature." });
                if (!string.Equals(splitTransaction.GetProperty("currency").GetString(), "EGP", StringComparison.OrdinalIgnoreCase))
                    return BadRequest(new { error = "Only EGP payments are accepted." });
                if (IsSuccessfulCapture(splitTransaction)) captured.Add(splitTransaction);
            }

            foreach (IGrouping<long, JsonElement> group in captured.GroupBy(GetOrderId))
            {
                PaymobPaymentOrderLink link = await PaymobPaymentOrderLink.GetByPaymobOrderIdAsync(
                    _connectionFactory, group.Key, cancellationToken)
                    ?? throw new InvalidOperationException("Paymob split order is not linked to an EduHub payment.");
                if (link.PaymentType != "CoursePayment")
                    return BadRequest(new { error = "Unknown Paymob split order reference." });
                string transactionIds = string.Join(",", group.Select(item => item.GetProperty("id").GetInt64()).OrderBy(id => id));
                decimal paidAmount = group.Sum(item => item.GetProperty("amount_cents").GetInt64()) / 100m;
                await _coursePaymentService.ConfirmGatewayPaymentAsync(
                    _connectionFactory, link.InternalRecordId, "Paymob", transactionIds, paidAmount, cancellationToken);
            }
            return Ok();
        }

        if (!_verifier.IsValid(body.RootElement, Request.Query["hmac"].ToString()))
            return Unauthorized(new { error = "Invalid Paymob callback signature." });

        JsonElement transaction = body.RootElement.GetProperty("obj");
        if (!IsSuccessfulCapture(transaction)) return Ok();

        if (!string.Equals(transaction.GetProperty("currency").GetString(), "EGP", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Only EGP payments are accepted." });

        long orderId = GetOrderId(transaction);
        long transactionId = transaction.GetProperty("id").GetInt64();
        decimal amountPaid = transaction.GetProperty("amount_cents").GetInt64() / 100m;
        PaymobPaymentOrderLink paymentLink = await PaymobPaymentOrderLink.GetByPaymobOrderIdAsync(
            _connectionFactory, orderId, cancellationToken)
            ?? throw new KeyNotFoundException("Paymob order was not matched to a pending EduHub payment.");
        if (paymentLink.PaymentType == "OfflineCouponBatch")
        {
            await _couponService.ConfirmGatewayPurchaseAsync(
                _connectionFactory, paymentLink.InternalRecordId, "Paymob", transactionId.ToString(), amountPaid, cancellationToken);
        }
        else if (paymentLink.PaymentType == "CoursePayment")
        {
            await _coursePaymentService.ConfirmGatewayPaymentAsync(
                _connectionFactory, paymentLink.InternalRecordId, "Paymob", transactionId.ToString(), amountPaid, cancellationToken);
        }
        else if (paymentLink.PaymentType == "UsageStatement")
        {
            await _usageStatementService.ConfirmGatewayPaymentAsync(
                _connectionFactory, paymentLink.InternalRecordId, "Paymob", transactionId.ToString(), amountPaid, cancellationToken);
        }
        else return BadRequest(new { error = "Unknown Paymob order type." });
        return Ok();
    }

    private static bool IsSuccessfulCapture(JsonElement transaction) =>
        transaction.GetProperty("success").GetBoolean() &&
        !transaction.GetProperty("pending").GetBoolean() &&
        !transaction.GetProperty("is_refunded").GetBoolean() &&
        !transaction.GetProperty("is_voided").GetBoolean() &&
        (transaction.GetProperty("is_capture").GetBoolean() || transaction.GetProperty("is_standalone_payment").GetBoolean());

    private static long GetOrderId(JsonElement transaction) => transaction.GetProperty("order").GetProperty("id").GetInt64();
}
