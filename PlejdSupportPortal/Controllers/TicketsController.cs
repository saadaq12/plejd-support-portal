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
public class TicketsController : ControllerBase
{
    private readonly AppDbContext _db;

    public TicketsController(AppDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private string Role => User.FindFirstValue(ClaimTypes.Role)!;
    private int? CompanyId => int.TryParse(User.FindFirstValue("CompanyId"), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status = null)
    {
        var query = _db.Tickets
            .Include(t => t.Installation)
                .ThenInclude(i => i!.Company)
            .Include(t => t.Installation)
                .ThenInclude(i => i!.InstalledProducts)
                    .ThenInclude(ip => ip.ProductModel)
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedSupportUser)
            .AsQueryable();

        if (Role == "Elektriker")
        {
            if (!CompanyId.HasValue) return Forbid();
            query = query.Where(t => t.Installation!.CompanyId == CompanyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(t => t.Status == status);

        // Kundkrav: Support vill se äldsta öppna ärendet först
        var items = await query
            .OrderBy(t => t.Status == "Avslutad" ? 1 : 0)
            .ThenBy(t => t.CreatedAtUtc)
            .Select(t => new
            {
                t.Id,
                t.Symptom,
                t.Status,
                t.ResolutionOutcome,
                t.IsEndCustomerAffected,
                t.CreatedAtUtc,
                t.ClosedAtUtc,
                InstallationId = t.InstallationId,
                InstallationAlias = t.Installation!.Alias,
                InstallationRef = t.Installation.ReferenceNumber,
                CompanyName = t.Installation.Company!.Name,
                CreatedByName = t.CreatedByUser!.FullName,
                AssignedSupportId = t.AssignedSupportUserId,
                AssignedSupportName = t.AssignedSupportUser != null ? t.AssignedSupportUser.FullName : null,
                HasProductUnderInvestigation = t.Installation.InstalledProducts.Any(ip => ip.ProductModel!.IsUnderInvestigation)
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var ticket = await _db.Tickets
            .Include(t => t.Installation)
                .ThenInclude(i => i!.Company)
            .Include(t => t.Installation)
                .ThenInclude(i => i!.InstalledProducts)
                    .ThenInclude(ip => ip.ProductModel)
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedSupportUser)
            .Include(t => t.DiagnosedInstalledProduct)
                .ThenInclude(dp => dp!.ProductModel)
            .Include(t => t.Comments)
                .ThenInclude(c => c.AuthorUser)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (ticket is null) return NotFound(new { message = "Ärendet hittades inte." });

        // MB-1: IDOR-skydd för Elektriker (Kvalitet och Support har läsrätt på alla)
        if (Role == "Elektriker" && ticket.Installation!.CompanyId != CompanyId)
            return StatusCode(403, new { message = "Åtkomst nekad: ärendet tillhör ett annat installationsföretag." });

        return Ok(new
        {
            ticket.Id,
            ticket.Symptom,
            ticket.Description,
            ticket.ErrorStartedAt,
            ticket.IsEndCustomerAffected,
            ticket.Status,
            ticket.ResolutionOutcome,
            ticket.CreatedAtUtc,
            ticket.ClosedAtUtc,
            CreatedByName = ticket.CreatedByUser!.FullName,
            AssignedSupportId = ticket.AssignedSupportUserId,
            AssignedSupportName = ticket.AssignedSupportUser?.FullName,
            DiagnosedProduct = ticket.DiagnosedInstalledProduct == null ? null : new
            {
                ticket.DiagnosedInstalledProduct.Id,
                ModelCode = ticket.DiagnosedInstalledProduct.ProductModel!.Code,
                ModelName = ticket.DiagnosedInstalledProduct.ProductModel.Name,
                ticket.DiagnosedInstalledProduct.FirmwareVersion
            },
            Installation = new
            {
                ticket.Installation!.Id,
                ticket.Installation.ReferenceNumber,
                ticket.Installation.Alias,
                ticket.Installation.BuildingType,
                ticket.Installation.ApproximateAreaSqm,
                CompanyName = ticket.Installation.Company!.Name,
                Products = ticket.Installation.InstalledProducts.Select(ip => new
                {
                    ip.Id,
                    ModelCode = ip.ProductModel!.Code,
                    ModelName = ip.ProductModel.Name,
                    ip.ProductModel.IsUnderInvestigation,
                    ip.FirmwareVersion
                })
            },
            Comments = ticket.Comments.OrderBy(c => c.CreatedAtUtc).Select(c => new
            {
                c.Id,
                c.Content,
                c.CreatedAtUtc,
                AuthorName = c.AuthorUser!.FullName,
                AuthorRole = c.AuthorUser.Role
            })
        });
    }

    [HttpPost]
    [Authorize(Roles = "Elektriker")]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest req)
    {
        var installation = await _db.Installations.FirstOrDefaultAsync(i => i.Id == req.InstallationId);
        if (installation is null) return NotFound(new { message = "Installationen hittades inte." });

        if (installation.CompanyId != CompanyId)
            return StatusCode(403, new { message = "Du kan endast rapportera ärenden på ditt eget företags installationer." });

        var ticket = new Ticket
        {
            InstallationId = req.InstallationId,
            CreatedByUserId = UserId,
            Symptom = req.Symptom.Trim(),
            Description = req.Description.Trim(),
            ErrorStartedAt = req.ErrorStartedAt,
            IsEndCustomerAffected = req.IsEndCustomerAffected,
            Status = "Ny",
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, new { ticket.Id, ticket.Status });
    }

    // MB-3: Originalbeskrivningen får aldrig ändras
    [HttpPut("{id:int}")]
    public IActionResult RejectDirectEdit(int id)
        => StatusCode(405, new { message = "Originalbeskrivningen är skrivskyddad och kan inte ändras. Lägg till en kommentar i stället." });

    [HttpPost("{id:int}/comments")]
    [Authorize(Roles = "Elektriker,Support")]
    public async Task<IActionResult> AddComment(int id, [FromBody] AddCommentRequest req)
    {
        var ticket = await _db.Tickets.Include(t => t.Installation).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound(new { message = "Ärendet hittades inte." });

        if (Role == "Elektriker" && ticket.Installation!.CompanyId != CompanyId)
            return StatusCode(403, new { message = "Åtkomst nekad till annat företags ärende." });

        var comment = new TicketComment
        {
            TicketId = id,
            AuthorUserId = UserId,
            Content = req.Content.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.TicketComments.Add(comment);
        await _db.SaveChangesAsync();

        return Ok(new { comment.Id, comment.Content, comment.CreatedAtUtc });
    }

    [HttpGet("/api/support-agents")]
    [Authorize(Roles = "Support")]
    public async Task<IActionResult> GetSupportAgents()
    {
        var agents = await _db.Users
            .Where(u => u.Role == "Support" && u.IsActive)
            .Select(u => new { u.Id, u.FullName, u.Email })
            .ToListAsync();
        return Ok(agents);
    }

    [HttpPatch("{id:int}/assign")]
    [Authorize(Roles = "Support")]
    public async Task<IActionResult> Assign(int id, [FromBody] AssignTicketRequest req)
    {
        var ticket = await _db.Tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        var targetUserId = string.IsNullOrWhiteSpace(req.SupportUserId) ? UserId : req.SupportUserId;
        var agent = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetUserId && u.Role == "Support" && u.IsActive);
        if (agent is null) return BadRequest(new { message = "Ogiltig supportmedarbetare." });

        ticket.AssignedSupportUserId = agent.Id;
        if (ticket.Status == "Ny") ticket.Status = "Hanteras";

        await _db.SaveChangesAsync();
        return Ok(new { message = $"Ärendet tilldelades {agent.FullName}.", ticket.Status });
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Support")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest req)
    {
        var allowed = new[] { "Ny", "Hanteras", "Väntar på elektriker" };
        if (!allowed.Contains(req.Status))
            return BadRequest(new { message = "Ogiltig status. Använd /close för att avsluta ärendet." });

        var ticket = await _db.Tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        ticket.Status = req.Status;
        if (string.IsNullOrEmpty(ticket.AssignedSupportUserId))
            ticket.AssignedSupportUserId = UserId;

        await _db.SaveChangesAsync();
        return Ok(new { ticket.Id, ticket.Status });
    }

    [HttpPost("{id:int}/close")]
    [Authorize(Roles = "Support")]
    public async Task<IActionResult> Close(int id, [FromBody] CloseTicketRequest req)
    {
        var validOutcomes = new[] { "Löst på distans", "Återbesök behövs", "Produktbyte" };
        if (!validOutcomes.Contains(req.ResolutionOutcome))
            return BadRequest(new { message = "Välj ett giltigt utfall: Löst på distans, Återbesök behövs eller Produktbyte." });

        var ticket = await _db.Tickets
            .Include(t => t.Installation)
                .ThenInclude(i => i!.InstalledProducts)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (ticket is null) return NotFound();

        // Kundkrav 11 dec: Max 1 felande produkt, och fältet får vara tomt (null)
        if (req.DiagnosedInstalledProductId.HasValue)
        {
            var belongsToInstallation = ticket.Installation!.InstalledProducts
                .Any(ip => ip.Id == req.DiagnosedInstalledProductId.Value);
            if (!belongsToInstallation)
                return BadRequest(new { message = "Vald produkt tillhör inte den aktuella installationen." });
        }

        ticket.DiagnosedInstalledProductId = req.DiagnosedInstalledProductId;
        ticket.ResolutionOutcome = req.ResolutionOutcome;
        ticket.Status = "Avslutad";
        ticket.ClosedAtUtc = DateTime.UtcNow;
        if (string.IsNullOrEmpty(ticket.AssignedSupportUserId))
            ticket.AssignedSupportUserId = UserId;

        await _db.SaveChangesAsync();
        return Ok(new { message = "Ärendet är avslutat.", ticket.Status, ticket.ResolutionOutcome });
    }

    [HttpPost("{id:int}/reopen")]
    [Authorize(Roles = "Elektriker")]
    public async Task<IActionResult> Reopen(int id, [FromBody] ReopenTicketRequest req)
    {
        var ticket = await _db.Tickets.Include(t => t.Installation).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();

        if (ticket.Installation!.CompanyId != CompanyId)
            return StatusCode(403, new { message = "Åtkomst nekad till annat företags ärende." });

        if (ticket.Status != "Avslutad" || !ticket.ClosedAtUtc.HasValue)
            return BadRequest(new { message = "Endast avslutade ärenden kan återöppnas." });

        if ((DateTime.UtcNow - ticket.ClosedAtUtc.Value).TotalDays > 30)
            return BadRequest(new { message = "Ärendet avslutades för mer än 30 dagar sedan. Skapa ett nytt ärende." });

        ticket.Status = "Hanteras";
        ticket.ClosedAtUtc = null;
        ticket.ResolutionOutcome = null;

        _db.TicketComments.Add(new TicketComment
        {
            TicketId = id,
            AuthorUserId = UserId,
            Content = $"[ÅTERÖPPNAT AV ELEKTRIKER] {req.Comment.Trim()}",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return Ok(new { message = "Ärendet har återöppnats.", ticket.Status });
    }

    // Could-krav från Alex 7 dec: Markera "Jag behövde ändå åka ut" inom 7 dagar
    [HttpPost("{id:int}/revisit-needed")]
    [Authorize(Roles = "Elektriker")]
    public async Task<IActionResult> MarkRevisitNeeded(int id)
    {
        var ticket = await _db.Tickets.Include(t => t.Installation).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();

        if (ticket.Installation!.CompanyId != CompanyId)
            return StatusCode(403, new { message = "Åtkomst nekad." });

        if (ticket.Status != "Avslutad" || ticket.ResolutionOutcome != "Löst på distans" || !ticket.ClosedAtUtc.HasValue)
            return BadRequest(new { message = "Kan endast markeras på ärenden avslutade som 'Löst på distans'." });

        if ((DateTime.UtcNow - ticket.ClosedAtUtc.Value).TotalDays > 7)
            return BadRequest(new { message = "Tidsfönstret på 7 dagar för att rapportera återbesök har passerat." });

        ticket.ResolutionOutcome = "Återbesök behövs";
        _db.TicketComments.Add(new TicketComment
        {
            TicketId = id,
            AuthorUserId = UserId,
            Content = "[UPPDATERING FRÅN ELEKTRIKER] Jag behövde ändå åka ut på återbesök.",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return Ok(new { message = "Utfallet uppdaterades till 'Återbesök behövs'." });
    }
}