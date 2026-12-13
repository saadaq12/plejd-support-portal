using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlejdSupportPortal.Data;

namespace PlejdSupportPortal.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class QualityController : ControllerBase
{
    private readonly AppDbContext _db;

    public QualityController(AppDbContext db) => _db = db;

    [HttpGet("stats")]
    [Authorize(Roles = "Kvalitet,Support")]
    public async Task<IActionResult> GetStats(
        [FromQuery] string? modelCode = null,
        [FromQuery] string? firmware = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null)
    {
        var tickets = await _db.Tickets
            .Include(t => t.DiagnosedInstalledProduct)
                .ThenInclude(dp => dp!.ProductModel)
            .Include(t => t.Installation)
                .ThenInclude(i => i!.InstalledProducts)
                    .ThenInclude(ip => ip.ProductModel)
            .Where(t => (!from.HasValue || t.CreatedAtUtc >= from.Value) &&
                        (!to.HasValue || t.CreatedAtUtc <= to.Value))
            .ToListAsync();

        // Använd utpekad felkälla om satt, annars produkterna som sitter i installationen
        var rows = new List<(int TicketId, string ModelCode, string ModelName, bool IsUnderInvestigation, string Firmware, string Month)>();

        foreach (var t in tickets)
        {
            var month = t.CreatedAtUtc.ToString("yyyy-MM");
            if (t.DiagnosedInstalledProduct != null)
            {
                var pm = t.DiagnosedInstalledProduct.ProductModel!;
                rows.Add((t.Id, pm.Code, pm.Name, pm.IsUnderInvestigation, t.DiagnosedInstalledProduct.FirmwareVersion, month));
            }
            else
            {
                var distinctProducts = t.Installation!.InstalledProducts
                    .GroupBy(ip => new { ip.ProductModel!.Code, ip.ProductModel.Name, ip.ProductModel.IsUnderInvestigation, ip.FirmwareVersion })
                    .Select(g => g.Key);

                foreach (var p in distinctProducts)
                    rows.Add((t.Id, p.Code, p.Name, p.IsUnderInvestigation, p.FirmwareVersion, month));
            }
        }

        if (!string.IsNullOrWhiteSpace(modelCode))
            rows = rows.Where(r => r.ModelCode.Equals(modelCode.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        if (!string.IsNullOrWhiteSpace(firmware))
            rows = rows.Where(r => r.Firmware.Contains(firmware.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        var grouped = rows
            .GroupBy(r => new { r.ModelCode, r.ModelName, r.IsUnderInvestigation, r.Firmware, r.Month })
            .Select(g => new
            {
                g.Key.ModelCode,
                g.Key.ModelName,
                g.Key.IsUnderInvestigation,
                g.Key.Firmware,
                g.Key.Month,
                TicketCount = g.Select(x => x.TicketId).Distinct().Count(),
                TicketIds = g.Select(x => x.TicketId).Distinct().OrderBy(id => id).ToList()
            })
            .OrderByDescending(x => x.Month)
            .ThenByDescending(x => x.TicketCount)
            .ToList();

        return Ok(grouped);
    }

    // MB-4: Endast Kvalitet får flagga/avflagga produktmodell
    [HttpPatch("products/{id:int}/investigate")]
    [Authorize(Roles = "Kvalitet")]
    public async Task<IActionResult> ToggleInvestigation(int id, [FromQuery] bool underInvestigation)
    {
        var model = await _db.ProductModels.FindAsync(id);
        if (model is null) return NotFound(new { message = "Produktmodellen hittades inte." });

        model.IsUnderInvestigation = underInvestigation;
        await _db.SaveChangesAsync();

        return Ok(new
        {
            model.Id,
            model.Code,
            model.Name,
            model.IsUnderInvestigation
        });
    }

    // VG-mätvärden enligt kundens svar 7 & 11 dec
    [HttpGet("/api/metrics")]
    [Authorize(Roles = "Support,Kvalitet")]
    public async Task<IActionResult> GetMetrics()
    {
        var closedTickets = await _db.Tickets.Where(t => t.Status == "Avslutad").ToListAsync();
        var solvedRemotely = closedTickets.Count(t => t.ResolutionOutcome == "Löst på distans");
        var avoidedRevisitRate = closedTickets.Count == 0
            ? 0
            : Math.Round((double)solvedRemotely / closedTickets.Count * 100, 1);

        var allTickets = await _db.Tickets
            .Include(t => t.DiagnosedInstalledProduct)
                .ThenInclude(dp => dp!.ProductModel)
            .Include(t => t.Installation)
                .ThenInclude(i => i!.InstalledProducts)
                    .ThenInclude(ip => ip.ProductModel)
            .ToListAsync();

        var monthlyBreakdown = allTickets
            .SelectMany(t =>
            {
                var month = t.CreatedAtUtc.ToString("yyyy-MM");
                if (t.DiagnosedInstalledProduct != null)
                    return new[] { (t.Id, t.DiagnosedInstalledProduct.ProductModel!.Code, t.DiagnosedInstalledProduct.FirmwareVersion, month) };

                return t.Installation!.InstalledProducts
                    .Select(ip => (t.Id, ip.ProductModel!.Code, ip.FirmwareVersion, month))
                    .Distinct();
            })
            .GroupBy(x => new { x.Code, x.FirmwareVersion, x.month })
            .Select(g => new
            {
                ModelCode = g.Key.Code,
                Firmware = g.Key.FirmwareVersion,
                Month = g.Key.month,
                TicketCount = g.Select(x => x.Id).Distinct().Count()
            })
            .OrderByDescending(x => x.Month)
            .ThenByDescending(x => x.TicketCount)
            .ToList();

        return Ok(new
        {
            Metric1_AvoidedRevisits = new
            {
                SolvedRemotelyCount = solvedRemotely,
                TotalClosedCount = closedTickets.Count,
                AvoidedRevisitPercentage = avoidedRevisitRate
            },
            Metric2_TicketsPerModelFirmwarePerMonth = monthlyBreakdown
        });
    }
}