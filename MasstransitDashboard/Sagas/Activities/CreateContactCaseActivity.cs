using MassTransit;
using MasstransitDashboard.Sagas.Events;

namespace MasstransitDashboard.Sagas.Activities;

public class CreateContactCaseActivity : IStateMachineActivity<MoveDocumentProcessingState>
{
    private readonly ILogger<CreateContactCaseActivity> _logger;

    public CreateContactCaseActivity(ILogger<CreateContactCaseActivity> logger)
    {
        _logger = logger;
    }

    public void Probe(ProbeContext context)
    {
        context.CreateScope("create-contact-case");
    }

    public void Accept(StateMachineVisitor visitor)
    {
        visitor.Visit(this);
    }

    public async Task Execute(BehaviorContext<MoveDocumentProcessingState> context, IBehavior<MoveDocumentProcessingState> next)
    {
        await Execute(context);
        await next.Execute(context);
    }

    public async Task Execute<T>(BehaviorContext<MoveDocumentProcessingState, T> context, IBehavior<MoveDocumentProcessingState, T> next)
        where T : class
    {
        await Execute(context);
        await next.Execute(context);
    }

    public Task Faulted<TException>(BehaviorExceptionContext<MoveDocumentProcessingState, TException> context,
        IBehavior<MoveDocumentProcessingState> next) where TException : Exception
    {
        return next.Faulted(context);
    }

    public Task Faulted<T, TException>(BehaviorExceptionContext<MoveDocumentProcessingState, T, TException> context,
        IBehavior<MoveDocumentProcessingState, T> next) where T : class where TException : Exception
    {
        return next.Faulted(context);
    }

    private async Task Execute(BehaviorContext<MoveDocumentProcessingState> context)
    {
        _logger.LogInformation("Creating contact case for saga {CorrelationId}", context.Saga.CorrelationId);

        await Task.Delay(500);

        var contactCaseId = $"CC-{Guid.NewGuid():N}";
        _logger.LogInformation("Contact case created with ID: {ContactCaseId}", contactCaseId);

        // Store result directly in saga state instead of publishing event
        context.Saga.ContactCaseId = contactCaseId;
    }
}
