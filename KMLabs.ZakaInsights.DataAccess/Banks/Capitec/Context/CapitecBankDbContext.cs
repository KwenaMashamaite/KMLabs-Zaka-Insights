using Microsoft.EntityFrameworkCore;

public class CapitecBankDbContext : DbContext
{
    public CapitecBankDbContext(DbContextOptions<CapitecBankDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("capitec");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CapitecBankDbContext).Assembly);
    }
}