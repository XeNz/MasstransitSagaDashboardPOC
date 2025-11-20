using System.Text.Json;
using MasstransitDashboard.Data;
using Microsoft.EntityFrameworkCore;

namespace MasstransitDashboard.Sagas.Services;

/// <summary>
/// Service for archiving completed sagas to a unified archive table.
/// Stores saga content as JSON for flexibility.
/// </summary>
public class SagaArchiveService
{
    private readonly IDbContextFactory<SagaDbContext> _dbContextFactory;
    private readonly ILogger<SagaArchiveService> _logger;

    public SagaArchiveService(IDbContextFactory<SagaDbContext> dbContextFactory, ILogger<SagaArchiveService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    /// <summary>
    /// Archives a completed Move saga using the current saga state.
    /// </summary>
    public async Task ArchiveMoveSagaAsync(MoveDocumentProcessingState saga)
    {
        try
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            // Check if already archived
            var existingArchive = await dbContext.Set<CompletedSagaArchive>()
                .AnyAsync(a => a.CorrelationId == saga.CorrelationId);

            if (existingArchive)
            {
                _logger.LogInformation("Move saga {CorrelationId} already archived", saga.CorrelationId);
                return;
            }

            var contentJson = JsonSerializer.Serialize(new
            {
                saga.UploadOperationIds,
                saga.DocumentIdentifiers,
                saga.ContactCaseId,
                saga.MoveFileId,
                saga.ErrorMessage,
                saga.AttachmentProcessingRetryCount,
                saga.RetryTokenId
            });

            var archive = new CompletedSagaArchive
            {
                CorrelationId = saga.CorrelationId,
                SagaType = "Move",
                FinalState = saga.CurrentState,
                Created = saga.Created,
                Completed = saga.Completed ?? DateTime.UtcNow,
                ArchivedAt = DateTime.UtcNow,
                ContentJson = contentJson
            };

            dbContext.Set<CompletedSagaArchive>().Add(archive);
            await dbContext.SaveChangesAsync();

            _logger.LogInformation("Archived Move saga {CorrelationId} with final state {FinalState}. Content: UploadOperationIds={UploadOperationIds}, DocumentIdentifiers={DocumentIdentifiers}, ContactCaseId={ContactCaseId}, MoveFileId={MoveFileId}",
                saga.CorrelationId, saga.CurrentState, saga.UploadOperationIds, saga.DocumentIdentifiers, saga.ContactCaseId, saga.MoveFileId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to archive Move saga {CorrelationId}", saga.CorrelationId);
        }
    }

    /// <summary>
    /// Archives a completed Rectification saga.
    /// </summary>
    public async Task ArchiveRectificationSagaAsync(Guid correlationId)
    {
        try
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var saga = await dbContext.Set<RectificationDocumentProcessingState>()
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.CorrelationId == correlationId);

            if (saga == null)
            {
                _logger.LogWarning("Rectification saga {CorrelationId} not found for archiving", correlationId);
                return;
            }

            // Check if already archived
            var existingArchive = await dbContext.Set<CompletedSagaArchive>()
                .AnyAsync(a => a.CorrelationId == correlationId);

            if (existingArchive)
            {
                _logger.LogInformation("Rectification saga {CorrelationId} already archived", correlationId);
                return;
            }

            var contentJson = JsonSerializer.Serialize(new
            {
                saga.UploadOperationId,
                saga.DocumentIdentifiers,
                saga.ContactCaseId,
                saga.RectificationId,
                saga.ErrorMessage,
                saga.AttachmentProcessingRetryCount,
                saga.RetryTokenId
            });

            var archive = new CompletedSagaArchive
            {
                CorrelationId = saga.CorrelationId,
                SagaType = "Rectification",
                FinalState = saga.CurrentState,
                Created = saga.Created,
                Completed = saga.Completed ?? DateTime.UtcNow,
                ArchivedAt = DateTime.UtcNow,
                ContentJson = contentJson
            };

            dbContext.Set<CompletedSagaArchive>().Add(archive);
            await dbContext.SaveChangesAsync();

            _logger.LogInformation("Archived Rectification saga {CorrelationId} with final state {FinalState}",
                saga.CorrelationId, saga.CurrentState);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to archive Rectification saga {CorrelationId}", correlationId);
        }
    }
}
