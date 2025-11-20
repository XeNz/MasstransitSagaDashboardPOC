using MassTransit;
using MasstransitDashboard.Sagas.Activities;
using MasstransitDashboard.Sagas.Events;

namespace MasstransitDashboard.Sagas;

public class MoveDocumentProcessingStateMachine : MassTransitStateMachine<MoveDocumentProcessingState>
{
    private const int MaxRetryAttempts = 5;
    private const int BaseDelaySeconds = 2;

    public MoveDocumentProcessingStateMachine()
    {
        InstanceState(x => x.CurrentState);

        Event(() => StartProcessing, x => x.CorrelateById(context => context.Message.CorrelationId));
        Event(() => AttachmentsProcessedEvent, x => x.CorrelateById(context => context.Message.CorrelationId));
        Event(() => ContactCaseCreatedEvent, x => x.CorrelateById(context => context.Message.CorrelationId));
        Event(() => MoveFileCreatedEvent, x => x.CorrelateById(context => context.Message.CorrelationId));
        Event(() => ProcessingFailedEvent, x => x.CorrelateById(context => context.Message.CorrelationId));

        Schedule(() => RetrySchedule,
            instance => instance.RetryTokenId,
            s =>
            {
                s.Received = r => r.CorrelateById(context => context.Message.CorrelationId);
            });

        Initially(
            When(StartProcessing)
                .Then(context =>
                {
                    context.Saga.UploadOperationIds = string.Join(",", context.Message.UploadOperationIds);
                    context.Saga.Created = DateTime.UtcNow;
                    context.Saga.AttachmentProcessingRetryCount = 0;
                    Console.WriteLine($"[SAGA START] Saga {context.Saga.CorrelationId}: Starting processing with {context.Message.UploadOperationIds.Count} upload operations");
                })
                .TransitionTo(ProcessingAttachments)
                .Activity(x => x.OfInstanceType<ProcessAttachmentsActivity>())
                .Then(context =>
                {
                    Console.WriteLine($"[ACTIVITY COMPLETE] Saga {context.Saga.CorrelationId}: Activity completed, ErrorMessage={context.Saga.ErrorMessage}");
                })
                .IfElse(context => string.IsNullOrEmpty(context.Saga.ErrorMessage),
                    // Success path
                    success => success
                        .Then(context => Console.WriteLine($"[SUCCESS PATH] Saga {context.Saga.CorrelationId}: Processing succeeded"))
                        .IfElse(context => !string.IsNullOrEmpty(context.Saga.UploadOperationIds),
                            // Has upload operations - create contact case then move file
                            hasUploads => hasUploads
                                .TransitionTo(CreatingContactCase)
                                .Activity(x => x.OfInstanceType<CreateContactCaseActivity>())
                                .Then(context => Console.WriteLine($"[CONTACT CASE CREATED] Saga {context.Saga.CorrelationId}: ContactCaseId={context.Saga.ContactCaseId}"))
                                .TransitionTo(CreatingMoveFile)
                                .Activity(x => x.OfInstanceType<CreateMoveFileActivity>())
                                .Then(context =>
                                {
                                    Console.WriteLine($"[MOVE FILE CREATED] Saga {context.Saga.CorrelationId}: MoveFileId={context.Saga.MoveFileId}");
                                    context.Saga.Completed = DateTime.UtcNow;
                                })
                                .TransitionTo(Completed)
                                .Activity(x => x.OfInstanceType<ArchiveMoveSagaActivity>())
                                .Finalize(),
                            // No upload operations - skip contact case but still create move file
                            noUploads => noUploads
                                .Then(context => Console.WriteLine($"[NO UPLOADS] Saga {context.Saga.CorrelationId}: No upload operations, skipping contact case"))
                                .TransitionTo(CreatingMoveFile)
                                .Activity(x => x.OfInstanceType<CreateMoveFileActivity>())
                                .Then(context =>
                                {
                                    Console.WriteLine($"[MOVE FILE CREATED] Saga {context.Saga.CorrelationId}: MoveFileId={context.Saga.MoveFileId}");
                                    context.Saga.Completed = DateTime.UtcNow;
                                })
                                .TransitionTo(Completed)
                                .Activity(x => x.OfInstanceType<ArchiveMoveSagaActivity>())
                                .Finalize()
                        ),
                    // Failure path - check retry count
                    failure => failure
                        .IfElse(context => context.Saga.AttachmentProcessingRetryCount < MaxRetryAttempts,
                            // Can retry
                            retry => retry
                                .Then(context =>
                                {
                                    context.Saga.AttachmentProcessingRetryCount++;
                                    var retryCount = context.Saga.AttachmentProcessingRetryCount;

                                    // Calculate exponential backoff with jitter
                                    var exponentialDelay = BaseDelaySeconds * Math.Pow(2, retryCount - 1);
                                    var jitter = Random.Shared.NextDouble() * BaseDelaySeconds;
                                    var totalDelay = TimeSpan.FromSeconds(exponentialDelay + jitter);

                                    context.Saga.ErrorMessage =
                                        $"Retry {retryCount}/{MaxRetryAttempts}: Upload processing failed. Retrying in {totalDelay.TotalSeconds:F1}s...";

                                    Console.WriteLine($"[RETRY SCHEDULED] Saga {context.Saga.CorrelationId}: Scheduling retry {retryCount}/{MaxRetryAttempts} in {totalDelay.TotalSeconds:F1}s");
                                })
                                .Schedule(RetrySchedule,
                                    context => new RetryAttachmentProcessing { CorrelationId = context.Saga.CorrelationId },
                                    context =>
                                    {
                                        var retryCount = context.Saga.AttachmentProcessingRetryCount;
                                        var exponentialDelay = BaseDelaySeconds * Math.Pow(2, retryCount - 1);
                                        var jitter = Random.Shared.NextDouble() * BaseDelaySeconds;
                                        return TimeSpan.FromSeconds(exponentialDelay + jitter);
                                    }),
                            // Max retries exceeded
                            maxRetries => maxRetries
                                .TransitionTo(Failed)
                                .Then(context =>
                                {
                                    context.Saga.ErrorMessage = $"Failed after {MaxRetryAttempts} retry attempts. Error: {context.Saga.ErrorMessage}";
                                    context.Saga.Completed = DateTime.UtcNow;
                                    Console.WriteLine($"[MAX RETRIES] Saga {context.Saga.CorrelationId}: Max retries exceeded");
                                })
                                .Activity(x => x.OfInstanceType<ArchiveMoveSagaActivity>())
                                .Finalize()
                        )
                )
        );

        During(ProcessingAttachments,
            When(RetrySchedule.Received)
                .Then(context =>
                {
                    context.Saga.ErrorMessage = null; // Clear error before retry
                    Console.WriteLine($"[RETRY RECEIVED] Saga {context.Saga.CorrelationId}: Executing retry attempt {context.Saga.AttachmentProcessingRetryCount + 1}/{MaxRetryAttempts}");
                })
                .Activity(x => x.OfInstanceType<ProcessAttachmentsActivity>())
                .Then(context =>
                {
                    Console.WriteLine($"[RETRY ACTIVITY COMPLETE] Saga {context.Saga.CorrelationId}: Retry activity completed, ErrorMessage={context.Saga.ErrorMessage}");
                })
                .IfElse(context => string.IsNullOrEmpty(context.Saga.ErrorMessage),
                    // Success path
                    success => success
                        .Then(context => Console.WriteLine($"[RETRY SUCCESS] Saga {context.Saga.CorrelationId}: Retry succeeded"))
                        .IfElse(context => !string.IsNullOrEmpty(context.Saga.UploadOperationIds),
                            // Has upload operations - create contact case then move file
                            hasUploads => hasUploads
                                .TransitionTo(CreatingContactCase)
                                .Activity(x => x.OfInstanceType<CreateContactCaseActivity>())
                                .Then(context => Console.WriteLine($"[CONTACT CASE CREATED] Saga {context.Saga.CorrelationId}: ContactCaseId={context.Saga.ContactCaseId}"))
                                .TransitionTo(CreatingMoveFile)
                                .Activity(x => x.OfInstanceType<CreateMoveFileActivity>())
                                .Then(context =>
                                {
                                    Console.WriteLine($"[MOVE FILE CREATED] Saga {context.Saga.CorrelationId}: MoveFileId={context.Saga.MoveFileId}");
                                    context.Saga.Completed = DateTime.UtcNow;
                                })
                                .TransitionTo(Completed)
                                .Activity(x => x.OfInstanceType<ArchiveMoveSagaActivity>())
                                .Finalize(),
                            // No upload operations - skip contact case but still create move file
                            noUploads => noUploads
                                .Then(context => Console.WriteLine($"[NO UPLOADS] Saga {context.Saga.CorrelationId}: No upload operations, skipping contact case"))
                                .TransitionTo(CreatingMoveFile)
                                .Activity(x => x.OfInstanceType<CreateMoveFileActivity>())
                                .Then(context =>
                                {
                                    Console.WriteLine($"[MOVE FILE CREATED] Saga {context.Saga.CorrelationId}: MoveFileId={context.Saga.MoveFileId}");
                                    context.Saga.Completed = DateTime.UtcNow;
                                })
                                .TransitionTo(Completed)
                                .Activity(x => x.OfInstanceType<ArchiveMoveSagaActivity>())
                                .Finalize()
                        ),
                    // Failure path - check retry count again
                    failure => failure
                        .IfElse(context => context.Saga.AttachmentProcessingRetryCount < MaxRetryAttempts,
                            // Can retry again
                            retry => retry
                                .Then(context =>
                                {
                                    context.Saga.AttachmentProcessingRetryCount++;
                                    var retryCount = context.Saga.AttachmentProcessingRetryCount;

                                    var exponentialDelay = BaseDelaySeconds * Math.Pow(2, retryCount - 1);
                                    var jitter = Random.Shared.NextDouble() * BaseDelaySeconds;
                                    var totalDelay = TimeSpan.FromSeconds(exponentialDelay + jitter);

                                    context.Saga.ErrorMessage =
                                        $"Retry {retryCount}/{MaxRetryAttempts}: Upload processing failed. Retrying in {totalDelay.TotalSeconds:F1}s...";

                                    Console.WriteLine($"[RETRY SCHEDULED] Saga {context.Saga.CorrelationId}: Scheduling retry {retryCount}/{MaxRetryAttempts} in {totalDelay.TotalSeconds:F1}s");
                                })
                                .Schedule(RetrySchedule,
                                    context => new RetryAttachmentProcessing { CorrelationId = context.Saga.CorrelationId },
                                    context =>
                                    {
                                        var retryCount = context.Saga.AttachmentProcessingRetryCount;
                                        var exponentialDelay = BaseDelaySeconds * Math.Pow(2, retryCount - 1);
                                        var jitter = Random.Shared.NextDouble() * BaseDelaySeconds;
                                        return TimeSpan.FromSeconds(exponentialDelay + jitter);
                                    }),
                            // Max retries exceeded
                            maxRetries => maxRetries
                                .TransitionTo(Failed)
                                .Then(context =>
                                {
                                    context.Saga.ErrorMessage = $"Failed after {MaxRetryAttempts} retry attempts. Error: {context.Saga.ErrorMessage}";
                                    context.Saga.Completed = DateTime.UtcNow;
                                    Console.WriteLine($"[MAX RETRIES] Saga {context.Saga.CorrelationId}: Max retries exceeded");
                                })
                                .Activity(x => x.OfInstanceType<ArchiveMoveSagaActivity>())
                                .Finalize()
                        )
                )
        );

        // CreatingContactCase state - activity result is already in saga state
        // No event handling needed, just transition after activity completes

        DuringAny(
            When(ProcessingFailedEvent)
                .Then(context =>
                {
                    context.Saga.ErrorMessage = context.Message.ErrorMessage;
                    context.Saga.Completed = DateTime.UtcNow;
                })
                .TransitionTo(Failed)
                .Activity(x => x.OfInstanceType<ArchiveMoveSagaActivity>())
                .Finalize()
        );

        SetCompletedWhenFinalized();
    }

    public State ProcessingAttachments { get; } = null!;
    public State CreatingContactCase { get; } = null!;
    public State CreatingMoveFile { get; } = null!;
    public State Completed { get; } = null!;
    public State Failed { get; } = null!;

    public Event<StartDocumentProcessing> StartProcessing { get; } = null!;
    public Event<AttachmentsProcessed> AttachmentsProcessedEvent { get; } = null!;
    public Event<ContactCaseCreated> ContactCaseCreatedEvent { get; } = null!;
    public Event<MoveFileCreated> MoveFileCreatedEvent { get; } = null!;
    public Event<ProcessingFailed> ProcessingFailedEvent { get; } = null!;

    public Schedule<MoveDocumentProcessingState, RetryAttachmentProcessing> RetrySchedule { get; } = null!;
}
