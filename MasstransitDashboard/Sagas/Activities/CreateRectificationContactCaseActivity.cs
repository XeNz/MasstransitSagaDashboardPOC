using MassTransit;
using MasstransitDashboard.Sagas.Events;

namespace MasstransitDashboard.Sagas.Activities;

public class CreateRectificationContactCaseActivity : IStateMachineActivity<RectificationDocumentProcessingState>
{
    private readonly ILogger<CreateRectificationContactCaseActivity> _logger;

    public CreateRectificationContactCaseActivity(ILogger<CreateRectificationContactCaseActivity> logger)
    {
        _logger = logger;
    }

    public void Probe(ProbeContext context)
    {
        context.CreateScope("create-rectification-contact-case");
    }

    public void Accept(StateMachineVisitor visitor)
    {
        visitor.Visit(this);
    }

    public async Task Execute(BehaviorContext<RectificationDocumentProcessingState> context, IBehavior<RectificationDocumentProcessingState> next)
    {
        await Execute(context);
        await next.Execute(context);
    }

    public async Task Execute<T>(BehaviorContext<RectificationDocumentProcessingState, T> context, IBehavior<RectificationDocumentProcessingState, T> next)
        where T : class
    {
        await Execute(context);
        await next.Execute(context);
    }

    public Task Faulted<TException>(BehaviorExceptionContext<RectificationDocumentProcessingState, TException> context,
        IBehavior<RectificationDocumentProcessingState> next) where TException : Exception
    {
        return next.Faulted(context);
    }

    public Task Faulted<T, TException>(BehaviorExceptionContext<RectificationDocumentProcessingState, T, TException> context,
        IBehavior<RectificationDocumentProcessingState, T> next) where T : class where TException : Exception
    {
        return next.Faulted(context);
    }

    private async Task Execute(BehaviorContext<RectificationDocumentProcessingState> context)
    {
        _logger.LogInformation("Creating rectification contact case for saga {CorrelationId} with documents {DocumentIdentifiers}",
            context.Saga.CorrelationId,
            context.Saga.DocumentIdentifiers);

        // Simulate API call delay
        await Task.Delay(400);

        // Generate contact case ID with different prefix for rectifications
        var contactCaseId = $"RCC-{Guid.NewGuid():N}";

        _logger.LogInformation("Rectification contact case created with ID: {ContactCaseId}", contactCaseId);

        await context.Publish(new ContactCaseCreated
        {
            CorrelationId = context.Saga.CorrelationId,
            ContactCaseId = contactCaseId
        });
    }
}
