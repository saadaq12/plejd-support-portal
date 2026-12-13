using System.ComponentModel.DataAnnotations;

namespace PlejdSupportPortal.Models;

public class InstallationCompany
{
    public int Id { get; set; }
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;
    [Required, MaxLength(20)]
    public string OrgNumber { get; set; } = string.Empty;

    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
    public ICollection<Installation> Installations { get; set; } = new List<Installation>();
}

public class ApplicationUser
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;
    [Required, MaxLength(150)]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string PasswordHash { get; set; } = string.Empty;
    [Required, MaxLength(30)]
    public string Role { get; set; } = "Elektriker"; // Elektriker | Support | Kvalitet
    public bool IsActive { get; set; } = true;

    public int? CompanyId { get; set; }
    public InstallationCompany? Company { get; set; }

    // VG-säkerhet: Login-lockout efter 5 misslyckade försök
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
}

public class ProductModel
{
    public int Id { get; set; }
    [Required, MaxLength(30)]
    public string Code { get; set; } = string.Empty; // t.ex. DIM-01
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty; // t.ex. Universaldimmer 300W
    public bool IsUnderInvestigation { get; set; }
}

public class Installation
{
    public int Id { get; set; }
    [Required, MaxLength(30)]
    public string ReferenceNumber { get; set; } = string.Empty; // t.ex. INS-2026-1001
    [Required, MaxLength(100)]
    public string Alias { get; set; } = string.Empty; // Unikt inom CompanyId
    [Required, MaxLength(60)]
    public string BuildingType { get; set; } = string.Empty; // Villa, Lägenhet, Kontor
    public int ApproximateAreaSqm { get; set; }

    public int CompanyId { get; set; }
    public InstallationCompany? Company { get; set; }

    public string? UpdatedByUserId { get; set; }
    public ApplicationUser? UpdatedByUser { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<InstalledProduct> InstalledProducts { get; set; } = new List<InstalledProduct>();
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}

public class InstalledProduct
{
    public int Id { get; set; }
    public int InstallationId { get; set; }
    public Installation? Installation { get; set; }

    public int ProductModelId { get; set; }
    public ProductModel? ProductModel { get; set; }

    [Required, MaxLength(30)]
    public string FirmwareVersion { get; set; } = string.Empty; // t.ex. 2.14.1
}

public class Ticket
{
    public int Id { get; set; }
    public int InstallationId { get; set; }
    public Installation? Installation { get; set; }

    [Required]
    public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser? CreatedByUser { get; set; }

    public string? AssignedSupportUserId { get; set; }
    public ApplicationUser? AssignedSupportUser { get; set; }

    public int? DiagnosedInstalledProductId { get; set; }
    public InstalledProduct? DiagnosedInstalledProduct { get; set; }

    [Required, MaxLength(100)]
    public string Symptom { get; set; } = string.Empty; // Ett symtom per ärende
    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty; // Skrivskyddad efter skapande
    public DateTime ErrorStartedAt { get; set; }
    public bool IsEndCustomerAffected { get; set; }

    [Required, MaxLength(40)]
    public string Status { get; set; } = "Ny"; // Ny | Hanteras | Väntar på elektriker | Avslutad
    [MaxLength(40)]
    public string? ResolutionOutcome { get; set; } // Löst på distans | Återbesök behövs | Produktbyte

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }

    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
}

public class TicketComment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    [Required]
    public string AuthorUserId { get; set; } = string.Empty;
    public ApplicationUser? AuthorUser { get; set; }

    [Required, MaxLength(2000)]
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}