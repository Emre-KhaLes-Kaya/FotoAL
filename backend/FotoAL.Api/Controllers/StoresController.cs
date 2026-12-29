using System.Security.Claims;
using FotoAL.Api.Data;
using FotoAL.Api.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FotoAL.Api.Controllers;

[ApiController]
[Route("api/stores")]
public class StoresController : ControllerBase
{
    private readonly FotoALDbContext _db;

    public StoresController(FotoALDbContext db)
    {
        _db = db;
    }

    [HttpGet("cities")]
    public async Task<IActionResult> GetCities()
    {
        var cities = await _db.Cities
            .Include(c => c.Districts)
            .OrderBy(c => c.PlateCode)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.PlateCode,
                Districts = c.Districts.OrderBy(d => d.Name).Select(d => new { d.Id, d.Name })
            })
            .ToListAsync();
        return Ok(cities);
    }

    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] int? cityId,
        [FromQuery] int? districtId,
        [FromQuery] string? category,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12)
    {
        var query = _db.Stores
            .Include(s => s.City)
            .Include(s => s.District)
            .Include(s => s.Services)
            .Where(s => s.IsActive && s.IsApproved);

        if (cityId.HasValue) query = query.Where(s => s.CityId == cityId.Value);
        if (districtId.HasValue) query = query.Where(s => s.DistrictId == districtId.Value);
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(s => s.Services.Any(sv => sv.IsActive && sv.Category == category));
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(s => s.Name.Contains(q) || (s.Description != null && s.Description.Contains(q)));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(s => s.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Slug,
                s.Description,
                CityName = s.City.Name,
                DistrictName = s.District.Name,
                s.LogoUrl,
                s.CoverImageUrl,
                Categories = s.Services.Where(sv => sv.IsActive).Select(sv => sv.Category).Distinct()
            })
            .ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var store = await _db.Stores
            .Include(s => s.City)
            .Include(s => s.District)
            .Include(s => s.Services.Where(sv => sv.IsActive))
            .Include(s => s.Products.Where(p => p.IsActive)).ThenInclude(p => p.Variants.Where(v => v.IsActive))
            .Include(s => s.WorkingHours)
            .FirstOrDefaultAsync(s => s.Slug == slug && s.IsActive);

        if (store == null) return NotFound(new { message = "Mağaza bulunamadı." });

        return Ok(new
        {
            store.Id,
            store.Name,
            store.Slug,
            store.Description,
            City = store.City.Name,
            District = store.District.Name,
            store.Address,
            store.Phone,
            store.MapUrl,
            store.LogoUrl,
            store.CoverImageUrl,
            Services = store.Services.Select(sv => new { sv.Id, sv.Name, sv.Category, sv.Description, sv.Price, sv.DurationMinutes }),
            Products = store.Products.Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                Variants = p.Variants.Select(v => new { v.Id, v.Size, v.Finish, v.HasBorder, v.UnitPrice })
            }),
            WorkingHours = store.WorkingHours.OrderBy(w => w.DayOfWeek).Select(w => new { w.DayOfWeek, w.OpenTime, w.CloseTime, w.IsClosed })
        });
    }

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpGet("my")]
    public async Task<IActionResult> MyStores()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var stores = await _db.StoreMemberships
            .Where(m => m.UserId == userId && m.IsActive)
            .Include(m => m.Store).ThenInclude(s => s.City)
            .Include(m => m.Store).ThenInclude(s => s.District)
            .Select(m => new
            {
                m.Store.Id,
                m.Store.Name,
                m.Store.Slug,
                m.Store.Description,
                City = m.Store.City.Name,
                District = m.Store.District.Name,
                m.Store.IsActive,
                m.Store.IsApproved,
                Role = m.StoreRole.ToString()
            })
            .ToListAsync();
        return Ok(stores);
    }

    public record CreateStoreRequest(string Name, string Slug, string? Description, int CityId, int DistrictId, string? Address, string? Phone);

    [Authorize(Roles = "PhotographerOwner")]
    [HttpPost]
    public async Task<IActionResult> CreateStore([FromBody] CreateStoreRequest req)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var slug = req.Slug.Trim().ToLowerInvariant().Replace(" ", "-");
        if (await _db.Stores.AnyAsync(s => s.Slug == slug))
            return BadRequest(new { message = "Bu mağaza adresi (slug) zaten kullanılıyor." });

        var store = new Store
        {
            Name = req.Name.Trim(),
            Slug = slug,
            Description = req.Description,
            CityId = req.CityId,
            DistrictId = req.DistrictId,
            Address = req.Address,
            Phone = req.Phone
        };
        store.Memberships.Add(new StoreMembership { UserId = userId, StoreRole = StoreRole.Owner });

        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            store.WorkingHours.Add(new StoreWorkingHour
            {
                DayOfWeek = day,
                OpenTime = new TimeSpan(9, 0, 0),
                CloseTime = new TimeSpan(19, 0, 0),
                IsClosed = day == DayOfWeek.Sunday
            });
        }

        _db.Stores.Add(store);
        await _db.SaveChangesAsync();
        return Ok(new { store.Id, store.Name, store.Slug });
    }

    public record CreateServiceRequest(string Name, string Category, string? Description, decimal Price, int DurationMinutes);

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpPost("{storeId:guid}/services")]
    public async Task<IActionResult> AddService(Guid storeId, [FromBody] CreateServiceRequest req)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isMember = await _db.StoreMemberships.AnyAsync(m => m.StoreId == storeId && m.UserId == userId && m.IsActive);
        if (!isMember) return Forbid();

        var service = new StoreService
        {
            StoreId = storeId,
            Name = req.Name.Trim(),
            Category = req.Category,
            Description = req.Description,
            Price = req.Price,
            DurationMinutes = req.DurationMinutes > 0 ? req.DurationMinutes : 30
        };
        _db.StoreServices.Add(service);
        await _db.SaveChangesAsync();
        return Ok(service);
    }
}
