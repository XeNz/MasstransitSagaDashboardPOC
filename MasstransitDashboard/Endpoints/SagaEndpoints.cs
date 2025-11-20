using MassTransit;
using MasstransitDashboard.Data;
using MasstransitDashboard.Sagas;
using MasstransitDashboard.Sagas.Events;
using Microsoft.EntityFrameworkCore;

namespace MasstransitDashboard.Endpoints;

/// <summary>
/// API endpoints for saga management and monitoring.
/// </summary>
public static class SagaEndpoints
{
    public static RouteGroupBuilder MapSagaEndpoints(this IEndpointRouteBuilder app)
    {
        var sagaApi = app.MapGroup("/api/saga")
            .WithTags("Saga");

        MapStartEndpoints(sagaApi);
        MapQueryEndpoints(sagaApi);

        return sagaApi;
    }

    private static void MapStartEndpoints(RouteGroupBuilder sagaApi)
    {
        sagaApi.MapPost("/move/start",
                async (StartDocumentProcessingRequest request, IBus bus, ILogger<Program> logger) =>
                {
                    var correlationId = Guid.NewGuid();

                    await bus.Publish(new StartDocumentProcessing
                    {
                        CorrelationId = correlationId,
                        UploadOperationIds = request.UploadOperationIds
                    });

                    logger.LogInformation(
                        "Started move document processing saga {CorrelationId} with {Count} upload operations",
                        correlationId,
                        request.UploadOperationIds.Count);

                    return Results.Ok(new { CorrelationId = correlationId, Type = "Move", UploadOperationCount = request.UploadOperationIds.Count });
                })
            .WithName("StartMoveDocumentProcessing")
            .WithSummary("Start a new move document processing saga");

        sagaApi.MapPost("/rectification/start",
                async (StartDocumentProcessingRequest request, IBus bus, ILogger<Program> logger) =>
                {
                    var correlationId = Guid.NewGuid();

                    await bus.Publish(new StartRectificationProcessing
                    {
                        CorrelationId = correlationId,
                        UploadOperationId = request.UploadOperationIds.FirstOrDefault()
                    });

                    logger.LogInformation(
                        "Started rectification document processing saga {CorrelationId}",
                        correlationId);

                    return Results.Ok(new { CorrelationId = correlationId, Type = "Rectification" });
                })
            .WithName("StartRectificationDocumentProcessing")
            .WithSummary("Start a new rectification document processing saga");
    }

    private static void MapQueryEndpoints(RouteGroupBuilder sagaApi)
    {
        sagaApi.MapGet("/{correlationId:guid}",
                async (Guid correlationId, IDbContextFactory<ReadOnlySagaDbContext> dbFactory) =>
                {
                    await using var dbContext = await dbFactory.CreateDbContextAsync();

                    // Check active Move sagas first
                    var moveSaga = await dbContext.Set<MoveDocumentProcessingState>()
                        .FirstOrDefaultAsync(s => s.CorrelationId == correlationId);

                    if (moveSaga is not null)
                        return Results.Ok(new { Type = "Move", State = "Active", Data = moveSaga });

                    // Check active Rectification sagas
                    var rectificationSaga = await dbContext.Set<RectificationDocumentProcessingState>()
                        .FirstOrDefaultAsync(s => s.CorrelationId == correlationId);

                    if (rectificationSaga is not null)
                        return Results.Ok(new { Type = "Rectification", State = "Active", Data = rectificationSaga });

                    // Check archived sagas
                    var archivedSaga = await dbContext.Set<CompletedSagaArchive>()
                        .FirstOrDefaultAsync(s => s.CorrelationId == correlationId);

                    return archivedSaga is not null
                        ? Results.Ok(new { Type = archivedSaga.SagaType, State = "Archived", Data = archivedSaga })
                        : Results.NotFound();
                })
            .WithName("GetSagaState")
            .WithSummary("Get the state of a specific saga by correlation ID (checks both active and archived)");

        sagaApi.MapGet("/",
                async (IDbContextFactory<ReadOnlySagaDbContext> dbFactory) =>
                {
                    await using var dbContext = await dbFactory.CreateDbContextAsync();
                    var sagas = await dbContext.Set<MoveDocumentProcessingState>()
                        .OrderByDescending(x => x.Created)
                        .ToListAsync();
                    return Results.Ok(sagas);
                })
            .WithName("GetAllActiveSagas")
            .WithSummary("Get all active saga states");

        sagaApi.MapGet("/completed",
                async (IDbContextFactory<ReadOnlySagaDbContext> dbFactory, string? type = null, int limit = 50) =>
                {
                    await using var dbContext = await dbFactory.CreateDbContextAsync();
                    var query = dbContext.Set<CompletedSagaArchive>().AsQueryable();

                    // Filter by saga type if specified
                    if (!string.IsNullOrEmpty(type))
                    {
                        query = query.Where(s => s.SagaType == type);
                    }

                    var completedSagas = await query
                        .OrderByDescending(x => x.Completed)
                        .Take(limit)
                        .ToListAsync();

                    return Results.Ok(completedSagas);
                })
            .WithName("GetCompletedSagas")
            .WithSummary("Get completed sagas from archive. Optionally filter by type (Move or Rectification)");
    }
}
