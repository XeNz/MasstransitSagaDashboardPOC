using MassTransit;
using MasstransitDashboard.Sagas.Activities;
using MasstransitDashboard.Sagas.Events;

namespace MasstransitDashboard.Sagas;

public class RectificationDocumentProcessingStateMachine : MassTransitStateMachine<RectificationDocumentProcessingState>
{
    private const int MaxRetryAttempts = 5;
    private const int BaseDelaySeconds = 2;

    public RectificationDocumentProcessingStateMachine()
    {
        InstanceState(x => x.CurrentState);

        Event(() => StartProcessing, x => x.CorrelateById(context => context.Message.CorrelationId));
        Event(() => AttachmentsProcessedEvent, x => x.CorrelateById(context => context.Message.CorrelationId));
        Event(() => ContactCaseCreatedEvent, x => x.CorrelateById(context => context.Message.CorrelationId));
        Event(() => RectificationCreatedEvent, x => x.CorrelateById(context => context.Message.CorrelationId));
        Event(() => ProcessingFailedEvent, x => x.CorrelateById(context => context.Message.CorrelationId));

        Schedule(() => RetrySchedule,
            instance => instance.RetryTokenId,
            s =>
            {
                s.Delay = TimeSpan.FromSeconds(1);
                s.Received = r => r.CorrelateById(context => context.Message.CorrelationId);
            });

        Initially(
            When(StartProcessing)
                .Then(context =>
                {
                    context.Saga.UploadOperationId = context.Message.UploadOperationId;
                    context.Saga.Created = DateTime.UtcNow;
                    context.Saga.AttachmentProcessingRetryCount = 0;
                })
                .TransitionTo(ProcessingAttachments)
                .Activity(x => x.OfInstanceType<ProcessRectificationAttachmentsActivity>())
        );

        During(ProcessingAttachments,
            When(AttachmentsProcessedEvent)
                .Then(context =>
                {
                    context.Saga.DocumentIdentifiers = context.Message.DocumentIdentifiers;
                })
                .If(context => context.Message.Success,
                    binder => binder
                        .TransitionTo(CreatingContactCase)
                        .Activity(x => x.OfInstanceType<CreateRectificationContactCaseActivity>())
                )
                .If(context => !context.Message.Success && context.Saga.AttachmentProcessingRetryCount < MaxRetryAttempts,
                    binder => binder
                        .Then(context =>
                        {
                            context.Saga.AttachmentProcessingRetryCount++;
                            var retryCount = context.Saga.AttachmentProcessingRetryCount;

                            // Calculate exponential backoff with jitter
                            var exponentialDelay = BaseDelaySeconds * Math.Pow(2, retryCount - 1);
                            var jitter = Random.Shared.NextDouble() * BaseDelaySeconds;
                            var totalDelay = TimeSpan.FromSeconds(exponentialDelay + jitter);

                            context.Saga.ErrorMessage =
                                $"Retry {retryCount}/{MaxRetryAttempts}: Rectification upload processing failed. Retrying in {totalDelay.TotalSeconds:F1}s...";
                        })
                        .Schedule(RetrySchedule,
                            context => new RetryRectificationProcessing { CorrelationId = context.Saga.CorrelationId },
                            context =>
                            {
                                var retryCount = context.Saga.AttachmentProcessingRetryCount;
                                var exponentialDelay = BaseDelaySeconds * Math.Pow(2, retryCount - 1);
                                var jitter = Random.Shared.NextDouble() * BaseDelaySeconds;
                                return TimeSpan.FromSeconds(exponentialDelay + jitter);
                            })
                )
                .If(context => !context.Message.Success && context.Saga.AttachmentProcessingRetryCount >= MaxRetryAttempts,
                    binder => binder
                        .TransitionTo(Failed)
                        .Then(context =>
                        {
                            context.Saga.ErrorMessage = $"Failed after {MaxRetryAttempts} retry attempts. Error: {context.Message.ErrorMessage}";
                            context.Saga.Completed = DateTime.UtcNow;
                        })
                        .Activity(x => x.OfInstanceType<ArchiveRectificationSagaActivity>())
                        .Finalize()
                ),
            When(RetrySchedule.Received)
                .Then(context =>
                {
                    context.Saga.ErrorMessage = $"Retrying rectification upload processing (attempt {context.Saga.AttachmentProcessingRetryCount + 1}/{MaxRetryAttempts})...";
                })
                .Activity(x => x.OfInstanceType<ProcessRectificationAttachmentsActivity>())
        );

        During(CreatingContactCase,
            When(ContactCaseCreatedEvent)
                .Then(context =>
                {
                    context.Saga.ContactCaseId = context.Message.ContactCaseId;
                })
                .TransitionTo(CreatingRectification)
                .Activity(x => x.OfInstanceType<CreateRectificationActivity>())
        );

        During(CreatingRectification,
            When(RectificationCreatedEvent)
                .Then(context =>
                {
                    context.Saga.RectificationId = context.Message.RectificationId;
                    context.Saga.Completed = DateTime.UtcNow;
                })
                .TransitionTo(Completed)
                .Activity(x => x.OfInstanceType<ArchiveRectificationSagaActivity>())
                .Finalize()
        );

        DuringAny(
            When(ProcessingFailedEvent)
                .Then(context =>
                {
                    context.Saga.ErrorMessage = context.Message.ErrorMessage;
                    context.Saga.Completed = DateTime.UtcNow;
                })
                .TransitionTo(Failed)
                .Activity(x => x.OfInstanceType<ArchiveRectificationSagaActivity>())
                .Finalize()
        );

        SetCompletedWhenFinalized();
    }

    public State ProcessingAttachments { get; } = null!;
    public State CreatingContactCase { get; } = null!;
    public State CreatingRectification { get; } = null!;
    public State Completed { get; } = null!;
    public State Failed { get; } = null!;

    public Event<StartRectificationProcessing> StartProcessing { get; } = null!;
    public Event<AttachmentsProcessed> AttachmentsProcessedEvent { get; } = null!;
    public Event<ContactCaseCreated> ContactCaseCreatedEvent { get; } = null!;
    public Event<RectificationCreated> RectificationCreatedEvent { get; } = null!;
    public Event<ProcessingFailed> ProcessingFailedEvent { get; } = null!;

    public Schedule<RectificationDocumentProcessingState, RetryRectificationProcessing> RetrySchedule { get; } = null!;
}
