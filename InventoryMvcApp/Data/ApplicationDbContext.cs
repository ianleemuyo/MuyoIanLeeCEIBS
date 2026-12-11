using InventoryMvcApp.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<Borrower> Borrowers => Set<Borrower>();
    public DbSet<BorrowRecord> BorrowRecords => Set<BorrowRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // No two equipment can share an asset tag
        modelBuilder.Entity<Equipment>()
            .HasIndex(e => e.AssetTag)
            .IsUnique();

        // The database also rejects impossible stock values
        modelBuilder.Entity<Equipment>()
            .ToTable(t => t.HasCheckConstraint("CK_Equipment_Stock",
                "AvailableStock >= 0 AND AvailableStock <= TotalQuantity"));

        // One Category -> many Equipment
        modelBuilder.Entity<Equipment>()
            .HasOne(e => e.Category)
            .WithMany(c => c.Equipments)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // One Borrower -> many BorrowRecords
        modelBuilder.Entity<BorrowRecord>()
            .HasOne(r => r.Borrower)
            .WithMany(b => b.BorrowRecords)
            .HasForeignKey(r => r.BorrowerId)
            .OnDelete(DeleteBehavior.Restrict);

        // One Equipment -> many BorrowRecords
        modelBuilder.Entity<BorrowRecord>()
            .HasOne(r => r.Equipment)
            .WithMany(e => e.BorrowRecords)
            .HasForeignKey(r => r.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}