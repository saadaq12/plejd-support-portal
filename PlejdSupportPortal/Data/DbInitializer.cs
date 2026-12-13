using System.Security.Cryptography;
using System.Text;
using PlejdSupportPortal.Models;

namespace PlejdSupportPortal.Data;

public static class DbInitializer
{
    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes("PLEJD_SALT_2026_" + password));
        return Convert.ToBase64String(bytes);
    }

    public static void Seed(AppDbContext db)
    {
        db.Database.EnsureCreated();

        if (db.Companies.Any()) return;

        var companyA = new InstallationCompany { Name = "Mölndals El & Teknik AB", OrgNumber = "556712-4410" };
        var companyB = new InstallationCompany { Name = "Västkustens Elinstallationer AB", OrgNumber = "556890-1122" };
        db.Companies.AddRange(companyA, companyB);
        db.SaveChanges();

        var markus = new ApplicationUser
        {
            Id = "user-el-1",
            FullName = "Markus Lindqvist",
            Email = "elektriker@molndalsel.se",
            PasswordHash = HashPassword("Test1234!"),
            Role = "Elektriker",
            IsActive = true,
            CompanyId = companyA.Id
        };
        var johan = new ApplicationUser
        {
            Id = "user-el-2",
            FullName = "Johan Ekström (Kollega)",
            Email = "johan@molndalsel.se",
            PasswordHash = HashPassword("Test1234!"),
            Role = "Elektriker",
            IsActive = true,
            CompanyId = companyA.Id
        };
        var anna = new ApplicationUser
        {
            Id = "user-el-3",
            FullName = "Anna Bergström",
            Email = "elektriker@vastkustel.se",
            PasswordHash = HashPassword("Test1234!"),
            Role = "Elektriker",
            IsActive = true,
            CompanyId = companyB.Id
        };
        var sara = new ApplicationUser
        {
            Id = "user-sup-1",
            FullName = "Sara Holm",
            Email = "support@plejd.se",
            PasswordHash = HashPassword("Test1234!"),
            Role = "Support",
            IsActive = true
        };
        var henrik = new ApplicationUser
        {
            Id = "user-qual-1",
            FullName = "Henrik Berg",
            Email = "kvalitet@plejd.se",
            PasswordHash = HashPassword("Test1234!"),
            Role = "Kvalitet",
            IsActive = true
        };
        db.Users.AddRange(markus, johan, anna, sara, henrik);

        var dim01 = new ProductModel { Code = "DIM-01", Name = "Universaldimmer 300W", IsUnderInvestigation = true };
        var dim02 = new ProductModel { Code = "DIM-02", Name = "Dubbeldimmer 2x100W", IsUnderInvestigation = false };
        var rel01 = new ProductModel { Code = "REL-01", Name = "Relä 16A", IsUnderInvestigation = false };
        var wph01 = new ProductModel { Code = "WPH-01", Name = "Trådlös tryckknapp", IsUnderInvestigation = false };
        var gwy01 = new ProductModel { Code = "GWY-01", Name = "Gateway", IsUnderInvestigation = false };
        db.ProductModels.AddRange(dim01, dim02, rel01, wph01, gwy01);
        db.SaveChanges();

        var inst1 = new Installation
        {
            ReferenceNumber = "INS-2026-1001",
            Alias = "Villa Ekbacken",
            BuildingType = "Villa",
            ApproximateAreaSqm = 165,
            CompanyId = companyA.Id,
            InstalledProducts = new List<InstalledProduct>
            {
                new() { ProductModelId = dim01.Id, FirmwareVersion = "2.14.1" },
                new() { ProductModelId = dim01.Id, FirmwareVersion = "2.14.1" },
                new() { ProductModelId = gwy01.Id, FirmwareVersion = "1.9.0" }
            }
        };

        var inst2 = new Installation
        {
            ReferenceNumber = "INS-2026-1002",
            Alias = "Brf Sjöutsikten Lgh 1204",
            BuildingType = "Lägenhet",
            ApproximateAreaSqm = 84,
            CompanyId = companyA.Id,
            InstalledProducts = new List<InstalledProduct>
            {
                new() { ProductModelId = dim02.Id, FirmwareVersion = "2.12.0" },
                new() { ProductModelId = wph01.Id, FirmwareVersion = "1.4.2" }
            }
        };

        var inst3 = new Installation
        {
            ReferenceNumber = "INS-2026-2001",
            Alias = "Kontorshotellet Hamnen",
            BuildingType = "Kontor",
            ApproximateAreaSqm = 420,
            CompanyId = companyB.Id,
            InstalledProducts = new List<InstalledProduct>
            {
                new() { ProductModelId = dim01.Id, FirmwareVersion = "2.14.1" },
                new() { ProductModelId = rel01.Id, FirmwareVersion = "2.10.5" }
            }
        };

        db.Installations.AddRange(inst1, inst2, inst3);
        db.SaveChanges();

        var pDim1 = inst1.InstalledProducts.First();
        var pDim2 = inst2.InstalledProducts.First();
        var pDim3 = inst3.InstalledProducts.First();

        var t1 = new Ticket
        {
            InstallationId = inst1.Id,
            CreatedByUserId = markus.Id,
            Symptom = "Belysning flimrar vid låg dimringsnivå",
            Description = "Kundens LED-spotlights i vardagsrummet flimrar kraftigt under 20 % dimring efter uppdatering till 2.14.1.",
            ErrorStartedAt = DateTime.UtcNow.AddDays(-3),
            IsEndCustomerAffected = true,
            Status = "Ny",
            CreatedAtUtc = DateTime.UtcNow.AddDays(-2)
        };

        var t2 = new Ticket
        {
            InstallationId = inst3.Id,
            CreatedByUserId = anna.Id,
            AssignedSupportUserId = sara.Id,
            DiagnosedInstalledProductId = pDim3.Id,
            Symptom = "Enhet tappar kontakt i Bluetooth Mesh",
            Description = "DIM-01 i konferensrummet hoppar ur meshen varje morgon och svarar inte på tryckknapp.",
            ErrorStartedAt = DateTime.UtcNow.AddDays(-6),
            IsEndCustomerAffected = false,
            Status = "Avslutad",
            ResolutionOutcome = "Löst på distans",
            CreatedAtUtc = DateTime.UtcNow.AddDays(-5),
            ClosedAtUtc = DateTime.UtcNow.AddDays(-4)
        };
        t2.Comments.Add(new TicketComment
        {
            AuthorUserId = sara.Id,
            Content = "Vi pushade en mesh-omkonfigurering och justerade min-nivån. Bekräfta gärna att den svarar nu.",
            CreatedAtUtc = DateTime.UtcNow.AddDays(-4).AddHours(-2)
        });

        var t3 = new Ticket
        {
            InstallationId = inst2.Id,
            CreatedByUserId = johan.Id,
            AssignedSupportUserId = sara.Id,
            DiagnosedInstalledProductId = pDim2.Id,
            Symptom = "Går ej att tända via Plejd-appen",
            Description = "Kanal 2 på DIM-02 slutade svara helt efter strömavbrott.",
            ErrorStartedAt = DateTime.UtcNow.AddDays(-10),
            IsEndCustomerAffected = true,
            Status = "Avslutad",
            ResolutionOutcome = "Produktbyte",
            CreatedAtUtc = DateTime.UtcNow.AddDays(-9),
            ClosedAtUtc = DateTime.UtcNow.AddDays(-8)
        };

        db.Tickets.AddRange(t1, t2, t3);
        db.SaveChanges();
    }
}