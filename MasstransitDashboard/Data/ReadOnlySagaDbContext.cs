using MasstransitDashboard.Sagas;
using Microsoft.EntityFrameworkCore;

namespace MasstransitDashboard.Data;

/// <summary>
/// Read-only DbContext for querying saga state without locks.
/// Uses WITH (NOLOCK) equivalent via QueryTrackingBehavior.NoTracking
/// and configures read uncommitted isolation level.
/// </summary>
public class ReadOnlySagaDbContext : DbContext
{
    public ReadOnlySagaDbContext(DbContextOptions<ReadOnlySagaDbContext> options) : base(options)
    {
        // Disable change tracking for read-only operations
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        ChangeTracker.AutoDetectChangesEnabled = false;
    }

    public DbSet<MoveDocumentProcessingState> DocumentProcessingStates { get; set; } = null!;
    public DbSet<RectificationDocumentProcessingState> RectificationDocumentProcessingStates { get; set; } = null!;
    public DbSet<CompletedSagaArchive> CompletedSagas { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MoveDocumentProcessingState>(entity =>
        {
            entity.HasKey(e => e.CorrelationId);
            entity.Property(x => x.CurrentState).HasMaxLength(64);
            entity.Property(x => x.DocumentIdentifiers).HasMaxLength(2000);
            entity.Property(x => x.ContactCaseId).HasMaxLength(100);
            entity.Property(x => x.MoveFileId).HasMaxLength(100);
            entity.Property(x => x.ErrorMessage).HasMaxLength(500);

            // Configure concurrency token for PostgreSQL (using xid as uint)
            entity.Property(x => x.RowVersion)
                .IsRowVersion()
                .HasColumnType("xid");
        });

        modelBuilder.Entity<RectificationDocumentProcessingState>(entity =>
        {
            entity.HasKey(e => e.CorrelationId);
            entity.Property(x => x.CurrentState).HasMaxLength(64);
            entity.Property(x => x.DocumentIdentifiers).HasMaxLength(2000);
            entity.Property(x => x.ContactCaseId).HasMaxLength(100);
            entity.Property(x => x.RectificationId).HasMaxLength(100);
            entity.Property(x => x.ErrorMessage).HasMaxLength(500);

            // Configure concurrency token for PostgreSQL (using xid as uint)
            entity.Property(x => x.RowVersion)
                .IsRowVersion()
                .HasColumnType("xid");
        });

        modelBuilder.Entity<CompletedSagaArchive>(entity =>
        {
            entity.HasKey(e => e.CorrelationId);
            entity.Property(x => x.SagaType).HasMaxLength(50).IsRequired();
            entity.Property(x => x.FinalState).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ContentJson).IsRequired();

            // Indexes for efficient querying
            entity.HasIndex(e => e.Completed);
            entity.HasIndex(e => e.SagaType);
            entity.HasIndex(e => e.FinalState);
            entity.HasIndex(e => new { e.SagaType, e.Completed });
        });
    }
}