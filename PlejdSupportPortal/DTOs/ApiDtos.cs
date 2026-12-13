using System.ComponentModel.DataAnnotations;

namespace PlejdSupportPortal.DTOs;

public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);

public record LoginResponse(
    string Token,
    string UserId,
    string FullName,
    string Email,
    string Role,
    int? CompanyId,
    string? CompanyName
);

public record InstalledProductInput(int ProductModelId, [Required, MaxLength(30)] string FirmwareVersion);

public record CreateInstallationRequest(
    [Required, MaxLength(100)] string Alias,
    [Required, MaxLength(60)] string BuildingType,
    [Range(1, 100000)] int ApproximateAreaSqm,
    [Required] List<InstalledProductInput> Products
);

public record UpdateInstallationRequest(
    [Required, MaxLength(60)] string BuildingType,
    [Range(1, 100000)] int ApproximateAreaSqm,
    [Required] List<InstalledProductInput> Products
);

public record CreateTicketRequest(
    int InstallationId,
    [Required, MaxLength(100)] string Symptom,
    [Required, MaxLength(2000)] string Description,
    DateTime ErrorStartedAt,
    bool IsEndCustomerAffected
);

public record AddCommentRequest([Required, MaxLength(2000)] string Content);

public record AssignTicketRequest(string? SupportUserId);

public record UpdateStatusRequest([Required] string Status);

public record CloseTicketRequest(
    int? DiagnosedInstalledProductId,
    [Required] string ResolutionOutcome
);

public record ReopenTicketRequest([Required, MaxLength(2000)] string Comment);