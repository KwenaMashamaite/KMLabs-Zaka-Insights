using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using Microsoft.EntityFrameworkCore;

public class CapitecBankDbContext : DbContext
{
    public CapitecBankDbContext(DbContextOptions<CapitecBankDbContext> options)
        : base(options)
    {
    }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountType> AccountTypes => Set<AccountType>();
    public DbSet<Statement> Statements => Set<Statement>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<TransactionCategoryOverrideRule> TransactionCategoryOverrideRules => Set<TransactionCategoryOverrideRule>();
    public DbSet<Classification> Classifications => Set<Classification>();
    public DbSet<SummaryGroup> SummaryGroups => Set<SummaryGroup>();
    public DbSet<StatementIssuedSummary> StatementIssuedSummaries => Set<StatementIssuedSummary>();
    public DbSet<StatementIssuedSummaryItem> StatementIssuedSummaryItems => Set<StatementIssuedSummaryItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("capitec");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CapitecBankDbContext).Assembly,
                t => t.Namespace != null && t.Namespace.Contains("Capitec"));

        base.OnModelCreating(modelBuilder);
    }
}
