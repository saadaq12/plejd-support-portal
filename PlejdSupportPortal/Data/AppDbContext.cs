using Microsoft.EntityFrameworkCore;
using PlejdSupportPortal.Models;

namespace PlejdSupportPortal.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<InstallationCompany> Companies => Set<InstallationCompany>();
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<ProductModel> ProductModels => Set<ProductModel>();
    public DbSet<Installation> Installations => Set<Installation>();
    public DbSet<InstalledProduct> InstalledProducts => Set<InstalledProduct>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Installation>()
            .HasIndex(i => i.ReferenceNumber)
            .IsUnique();

        // Kundkrav 11 dec: Alias ska vara unikt inom varje installationsföretag
        modelBuilder.Entity<Installation>()
            .HasIndex(i => new { i.CompanyId, i.Alias })
            .IsUnique();

        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.CreatedByUser)
            .WithMany()
            .HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.AssignedSupportUser)
            .WithMany()
            .HasForeignKey(t => t.AssignedSupportUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.DiagnosedInstalledProduct)
            .WithMany()
            .HasForeignKey(t => t.DiagnosedInstalledProductId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}