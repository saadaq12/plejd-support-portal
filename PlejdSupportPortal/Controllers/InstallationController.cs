using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlejdSupportPortal.Data;
using PlejdSupportPortal.DTOs;
using PlejdSupportPortal.Models;

namespace PlejdSupportPortal.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InstallationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public InstallationsController(AppDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private string Role => User.FindFirstValue(ClaimTypes.Role)!;
    private int? CompanyId => int.TryParse(User.FindFirstValue("CompanyId"), out var id) ? id : null;

    [HttpGet("/api/products")]
    public async Task<IActionResult> GetProducts()
    {
        var products = await _db.ProductModels
            .OrderBy(p => p.Code)
            .Select(p => new { p.Id, p.Code, p.Name, p.IsUnderInvestigation })
            .ToListAsync();
        return Ok(products);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (Role == "Kvalitet")
            return StatusCode(403, new { message = "Kvalitetsrollen har inte direkt åtkomst till kundinstallationer." });

        var query = _db.Installations
            .Include(i => i.Company)
            .Include(i => i.UpdatedByUser)
            .Include(i => i.InstalledProducts)
                .ThenInclude(ip => ip.ProductModel)
            .AsQueryable();

        if (Role == "Elektriker")
        {
            if (!CompanyId.HasValue) return Forbid();
            query = query.Where(i => i.CompanyId == CompanyId.Value);
        }

        var list = await query
            .OrderBy(i => i.Alias)
            .Select(i => new
            {
                i.Id,
                i.ReferenceNumber,
                i.Alias,
                i.BuildingType,
                i.ApproximateAreaSqm,
                i.CompanyId,
                CompanyName = i.Company != null ? i.Company.Name : "",
                UpdatedBy = i.UpdatedByUser != null ? i.UpdatedByUser.FullName : null,
                i.UpdatedAtUtc,
                Products = i.InstalledProducts.Select(ip => new
                {
                    ip.Id,
                    ip.ProductModelId,
                    ModelCode = ip.ProductModel!.Code,
                    ModelName = ip.ProductModel.Name,
                    ip.ProductModel.IsUnderInvestigation,
                    ip.FirmwareVersion
                })
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpPost]
    [Authorize(Roles = "Elektriker")]
    public async Task<IActionResult> Create([FromBody] CreateInstallationRequest req)
    {
        if (!CompanyId.HasValue) return Forbid();

        if (req.Products is null || req.Products.Count == 0 || req.Products.Count > 50)
            return BadRequest(new { message = "En installation måste innehålla mellan 1 och 50 produkter." });

        var cleanAlias = req.Alias.Trim();
        var aliasExists = await _db.Installations
            .AnyAsync(i => i.CompanyId == CompanyId.Value && i.Alias.ToLower() == cleanAlias.ToLower());

        if (aliasExists)
            return Conflict(new { message = $"Aliaset '{cleanAlias}' används redan på ditt företag. Välj ett unikt namn." });

        var modelIds = req.Products.Select(p => p.ProductModelId).Distinct().ToList();
        var validCount = await _db.ProductModels.CountAsync(m => modelIds.Contains(m.Id));
        if (validCount != modelIds.Count)
            return BadRequest(new { message = "En eller flera valda produktmodeller saknas i katalogen." });

        var refNumber = $"INS-{DateTime.UtcNow.Year}-{Random.Shared.Next(1000, 9999)}";
        while (await _db.Installations.AnyAsync(i => i.ReferenceNumber == refNumber))
            refNumber = $"INS-{DateTime.UtcNow.Year}-{Random.Shared.Next(1000, 9999)}";

        var installation = new Installation
        {
            ReferenceNumber = refNumber,
            Alias = cleanAlias,
            BuildingType = req.BuildingType.Trim(),
            ApproximateAreaSqm = req.ApproximateAreaSqm,
            CompanyId = CompanyId.Value,
            UpdatedByUserId = UserId,
            UpdatedAtUtc = DateTime.UtcNow,
            InstalledProducts = req.Products.Select(p => new InstalledProduct
            {
                ProductModelId = p.ProductModelId,
                FirmwareVersion = p.FirmwareVersion.Trim()
            }).ToList()
        };

        _db.Installations.Add(installation);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { id = installation.Id }, new
        {
            installation.Id,
            installation.ReferenceNumber,
            installation.Alias
        });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Elektriker")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateInstallationRequest req)
    {
        if (!CompanyId.HasValue) return Forbid();

        if (req.Products is null || req.Products.Count == 0 || req.Products.Count > 50)
            return BadRequest(new { message = "En installation måste innehålla mellan 1 och 50 produkter." });

        var installation = await _db.Installations
            .Include(i => i.InstalledProducts)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (installation is null) return NotFound(new { message = "Installationen hittades inte." });
        if (installation.CompanyId != CompanyId.Value)
            return StatusCode(403, new { message = "Du har endast behörighet att ändra ditt eget företags installationer." });

        var modelIds = req.Products.Select(p => p.ProductModelId).Distinct().ToList();
        var validCount = await _db.ProductModels.CountAsync(m => modelIds.Contains(m.Id));
        if (validCount != modelIds.Count)
            return BadRequest(new { message = "En eller flera valda produktmodeller saknas i katalogen." });

        installation.BuildingType = req.BuildingType.Trim();
        installation.ApproximateAreaSqm = req.ApproximateAreaSqm;
        installation.UpdatedByUserId = UserId;
        installation.UpdatedAtUtc = DateTime.UtcNow;

        // Behåll befintliga rader om samma modell finns kvar så historiska pekare inte bryts i onödan
        _db.InstalledProducts.RemoveRange(installation.InstalledProducts);
        installation.InstalledProducts = req.Products.Select(p => new InstalledProduct
        {
            ProductModelId = p.ProductModelId,
            FirmwareVersion = p.FirmwareVersion.Trim()
        }).ToList();

        await _db.SaveChangesAsync();
        return Ok(new { message = "Installationen uppdaterades.", installation.UpdatedAtUtc });
    }
}