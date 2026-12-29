using EduHub.Business;
using EduHub.Data;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EduHub.Data.Models;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Authorize]
public class OfflineCouponsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly OfflineCouponService _couponService;
    private readonly ApiAccessHelper _accessHelper;
    private readonly PaymobIntentionService _paymob;

    public OfflineCouponsController(
        DatabaseConnectionFactory connectionFactory,
        OfflineCouponService couponService,
        ApiAccessHelper accessHelper,
        PaymobIntentionService paymob)
    {
        _connectionFactory = connectionFactory;
        _couponService = couponService;
        _accessHelper = accessHelper;
        _paymob = paymob;
    }

    [HttpPost("api/teacher-spaces/{teacherSpaceId:long}/offline-coupon-batches")]
    public async Task<IActionResult> CreateBatch(
        long teacherSpaceId,
        [FromBody] CreateOfflineCouponBatchRequest request,
        CancellationToken cancellationToken)
    {
        _paymob.EnsureConfigured();
        OfflineCouponService.EnsureEncryptionConfigured();
        var result = await _couponService.CreateBatchAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), request.CouponCount, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new
        {
            offlineCouponBatchId = result.BatchId,
            couponCount = request.CouponCount,
            totalAmount = result.TotalAmount,
            status = "Pending"
        });
    }

    [HttpPost("api/teacher-spaces/{teacherSpaceId:long}/offline-coupon-batches/{batchId:long}/checkout")]
    public async Task<IActionResult> CreateCheckout(
        long teacherSpaceId,
        long batchId,
        CancellationToken cancellationToken)
    {
        _paymob.EnsureConfigured();
        OfflineCouponService.EnsureEncryptionConfigured();
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        OfflineCouponBatch batch = await OfflineCouponBatch.GetByIdAsync(
            _connectionFactory, batchId, cancellationToken)
            ?? throw new KeyNotFoundException("Coupon batch was not found.");
        if (batch.TeacherSpaceIdSnapshot != teacherSpaceId)
            throw new UnauthorizedAccessException("Coupon batch belongs to another TeacherSpace.");
        if (batch.Status != "Pending")
            throw new InvalidOperationException("Only a pending coupon batch can start checkout.");
        TeacherSpace space = await TeacherSpace.GetByIdAsync(
            _connectionFactory, teacherSpaceId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("TeacherSpace was not found.");
        Person teacher = await Person.GetByIdAsync(
            _connectionFactory, space.OwnerPersonId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Teacher account was not found.");
        PaymobCheckout checkout = await _paymob.CreateCouponCheckoutAsync(
            batchId, batch.TotalAmountSnapshot, teacher.FullName, teacher.Phone, teacher.Email, cancellationToken);
        await PaymobPaymentOrderLink.SaveAsync(
            _connectionFactory, checkout.OrderId, "OfflineCouponBatch", batchId, cancellationToken);
        return Ok(new { offlineCouponBatchId = batchId, checkoutUrl = checkout.CheckoutUrl });
    }

    [HttpGet("api/teacher-spaces/{teacherSpaceId:long}/offline-coupon-batches/{batchId:long}/codes")]
    public async Task<IActionResult> GetAvailableCodes(
        long teacherSpaceId,
        long batchId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        List<string> codes = await _couponService.GetAvailableCodesAsync(
            _connectionFactory, teacherSpaceId, batchId, User.GetPersonId(), cancellationToken);
        return Ok(new { codes });
    }

    [HttpPost("api/offline-coupons/redeem")]
    public async Task<IActionResult> Redeem(
        [FromBody] RedeemOfflineCouponRequest request,
        CancellationToken cancellationToken)
    {
        long memberId = await _couponService.RedeemAsync(
            _connectionFactory, request.CouponCode, User.GetPersonId(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new { spaceMemberId = memberId });
    }
}
