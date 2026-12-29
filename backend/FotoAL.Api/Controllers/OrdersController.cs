using System.Security.Claims;
using FotoAL.Api.Data;
using FotoAL.Api.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FotoAL.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly FotoALDbContext _db;

    public OrdersController(FotoALDbContext db)
    {
        _db = db;
    }

    public record OrderItemInput(Guid ProductVariantId, int Quantity, Guid? SourceFileAssetId);
    public record CreateOrderRequest(Guid StoreId, List<OrderItemInput> Items, string? Note);

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest req)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (req.Items == null || req.Items.Count == 0)
            return BadRequest(new { message = "Sipariş kalemi boş olamaz." });

        var variantIds = req.Items.Select(i => i.ProductVariantId).Distinct().ToList();
        var variants = await _db.ProductVariants
            .Include(v => v.Product)
            .Where(v => variantIds.Contains(v.Id) && v.Product.StoreId == req.StoreId && v.IsActive)
            .ToDictionaryAsync(v => v.Id);

        if (variants.Count != variantIds.Count)
            return BadRequest(new { message = "Geçersiz baskı ürünü seçimi." });

        var order = new Order
        {
            StoreId = req.StoreId,
            CustomerUserId = userId,
            OrderNumber = $"FA-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            Status = OrderStatus.Pending,
            PaymentStatus = PaymentStatus.Unpaid,
            Note = req.Note
        };

        decimal total = 0;
        foreach (var item in req.Items)
        {
            if (item.Quantity <= 0) return BadRequest(new { message = "Adet 1 veya daha büyük olmalıdır." });
            var v = variants[item.ProductVariantId];
            var lineTotal = v.UnitPrice * item.Quantity;
            total += lineTotal;
            order.Items.Add(new OrderItem
            {
                ProductVariantId = v.Id,
                Quantity = item.Quantity,
                UnitPrice = v.UnitPrice,
                LineTotal = lineTotal,
                SourceFileAssetId = item.SourceFileAssetId
            });
        }
        order.TotalAmount = total;

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return Ok(new { order.Id, order.OrderNumber, order.TotalAmount, Status = order.Status.ToString(), PaymentStatus = order.PaymentStatus.ToString() });
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> MyOrders()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var items = await _db.Orders
            .Where(o => o.CustomerUserId == userId)
            .Include(o => o.Store)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                StoreName = o.Store.Name,
                o.TotalAmount,
                Status = o.Status.ToString(),
                PaymentStatus = o.PaymentStatus.ToString(),
                o.CreatedAt
            })
            .ToListAsync();
        return Ok(items);
    }

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpGet("store/{storeId:guid}")]
    public async Task<IActionResult> StoreOrders(Guid storeId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isMember = await _db.StoreMemberships.AnyAsync(m => m.StoreId == storeId && m.UserId == userId && m.IsActive);
        if (!isMember) return Forbid();

        var items = await _db.Orders
            .Where(o => o.StoreId == storeId)
            .Include(o => o.CustomerUser)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                CustomerName = o.CustomerUser.FirstName + " " + o.CustomerUser.LastName,
                o.TotalAmount,
                Status = o.Status.ToString(),
                PaymentStatus = o.PaymentStatus.ToString(),
                o.CreatedAt
            })
            .ToListAsync();
        return Ok(items);
    }

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] OrderStatus status)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();

        var isMember = await _db.StoreMemberships.AnyAsync(m => m.StoreId == order.StoreId && m.UserId == userId && m.IsActive);
        if (!isMember) return Forbid();

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { order.Id, Status = order.Status.ToString() });
    }

    public record MockPayRequest(string IdempotencyKey);

    [Authorize]
    [HttpPost("{orderId:guid}/mock-pay")]
    public async Task<IActionResult> MockPay(Guid orderId, [FromBody] MockPayRequest req)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerUserId == userId);
        if (order == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(req.IdempotencyKey))
        {
            var existingPayment = await _db.Payments.FirstOrDefaultAsync(p => p.IdempotencyKey == req.IdempotencyKey);
            if (existingPayment != null)
                return Ok(new { message = "Ödeme zaten işlendi (Idempotent).", paymentId = existingPayment.Id, status = existingPayment.Status.ToString() });
        }

        var payment = new Payment
        {
            OrderId = order.Id,
            StoreId = order.StoreId,
            Provider = "MockSandbox",
            Amount = order.TotalAmount,
            Status = PaymentStatus.PaidOnlineMock,
            IdempotencyKey = req.IdempotencyKey,
            ExternalReference = $"MOCK-{Guid.NewGuid():N}"[..16]
        };

        order.PaymentStatus = PaymentStatus.PaidOnlineMock;
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Sandbox ödeme başarılı.", paymentId = payment.Id, status = payment.Status.ToString() });
    }
}
