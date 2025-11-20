using MassTransit;
using MasstransitDashboard.Sagas.Events;

namespace MasstransitDashboard.Sagas.Activities;

public class CreateMoveFileActivity : IStateMachineActivity<MoveDocumentProcessingState>
{
    private readonly ILogger<CreateMoveFileActivity> _logger;

    public CreateMoveFileActivity(ILogger<CreateMoveFileActivity> logger)
    {
        _logger = logger;
    }

    public void Probe(ProbeContext context)
    {
        context.CreateScope("create-move-file");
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
        _logger.LogInformation("Creating move file for saga {CorrelationId}", context.Saga.CorrelationId);

        await Task.Delay(500);

        var moveFileId = $"MF-{Guid.NewGuid():N}";
        _logger.LogInformation("Move file created with ID: {MoveFileId}", moveFileId);

        // Store result directly in saga state instead of publishing event
        context.Saga.MoveFileId = moveFileId;
    }
}
