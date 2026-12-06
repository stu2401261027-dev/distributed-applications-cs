using ApiaryManager.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Web.Data;

public class ApiaryDbContext : IdentityDbContext<ApplicationUser>
{
    public ApiaryDbContext(DbContextOptions<ApiaryDbContext> options) : base(options) { }

    public DbSet<Apiary> Apiaries => Set<Apiary>();
    public DbSet<Hive> Hives => Set<Hive>();
    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<HoneyHarvest> HoneyHarvests => Set<HoneyHarvest>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite не поддържа сортиране/агрегиране по decimal, затова пазим стойностите като REAL.
        if (Database.IsSqlite())
            configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Apiary>(e =>
        {
            e.HasIndex(a => a.Name).IsUnique();
            e.HasMany(a => a.Hives)
             .WithOne(h => h.Apiary!)
             .HasForeignKey(h => h.ApiaryId)
             .OnDelete(DeleteBehavior.Restrict); // пчелин с кошери не може да се изтрие
        });

        builder.Entity<Hive>(e =>
        {
            e.HasIndex(h => h.Code).IsUnique();
            e.HasMany(h => h.Inspections).WithOne(i => i.Hive!).HasForeignKey(i => i.HiveId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(h => h.Harvests).WithOne(x => x.Hive!).HasForeignKey(x => x.HiveId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Inspection>(e => e.HasIndex(i => i.InspectionDate));
        builder.Entity<HoneyHarvest>(e => e.HasIndex(x => x.HarvestDate));
    }
}
