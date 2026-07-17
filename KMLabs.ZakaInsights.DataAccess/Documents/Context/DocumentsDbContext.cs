using KMLabs.ZakaInsights.DataAccess.Documents.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Documents.Context
{
    /// <summary>
    /// Provides access to stored document metadata.
    /// </summary>
    public sealed class DocumentsDbContext : DbContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocumentsDbContext"/> class.
        /// </summary>
        /// <param name="options">The context options.</param>
        public DocumentsDbContext(DbContextOptions<DocumentsDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Gets stored document metadata.
        /// </summary>
        public DbSet<Document> Documents => Set<Document>();

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("documents");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(DocumentsDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Documents"));

            base.OnModelCreating(modelBuilder);
        }
    }
}
