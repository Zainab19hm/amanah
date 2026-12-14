using Amanah.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Amanah.Core.Data;

/// <summary>قاعدة بيانات SQLite المحلية عبر EF Core (التصميم 2.3).</summary>
public class AmanahDbContext : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Settings> Settings => Set<Settings>();

    public AmanahDbContext(DbContextOptions<AmanahDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Customer>(e =>
        {
            e.ToTable("Customers");
            e.Property(c => c.Name).IsRequired().HasMaxLength(200);
            e.Property(c => c.Phone).HasMaxLength(30);
            e.Property(c => c.Notes).HasMaxLength(1000);
            e.HasIndex(c => c.Name);
            e.HasIndex(c => c.Phone);
        });

        b.Entity<Transaction>(e =>
        {
            e.ToTable("Transactions");
            e.Property(t => t.Type).HasConversion<int>();
            e.Property(t => t.Note).HasMaxLength(500);
            e.HasOne(t => t.Customer)
             .WithMany(c => c.Transactions)
             .HasForeignKey(t => t.CustomerId)
             .OnDelete(DeleteBehavior.Cascade);

            // فهرس على CustomerId و DueDate (التصميم 2.3).
            e.HasIndex(t => t.CustomerId);
            e.HasIndex(t => t.DueDate);
        });

        b.Entity<Settings>(e =>
        {
            e.ToTable("Settings");
            e.Property(s => s.Id).ValueGeneratedNever();
            e.Property(s => s.ShopName).IsRequired().HasMaxLength(200);
            e.Property(s => s.Currency).IsRequired().HasMaxLength(20);
            e.Property(s => s.ReminderText).IsRequired().HasMaxLength(1000);
            e.HasData(new Settings());
        });
    }
}
