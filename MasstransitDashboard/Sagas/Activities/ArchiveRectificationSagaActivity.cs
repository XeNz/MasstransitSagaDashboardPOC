using MassTransit;
using MasstransitDashboard.Sagas.Services;

namespace MasstransitDashboard.Sagas.Activities;

public class ArchiveRectificationSagaActivity : IStateMachineActivity<RectificationDocumentProcessingState>
{
    private readonly SagaArchiveService _archiveService;

    public ArchiveRectificationSagaActivity(SagaArchiveService archiveService)
    {
        _archiveService = archiveService;
    }

    public void Probe(ProbeContext context)
    {
        context.CreateScope("archive-rectification-saga");
    }

    public void Accept(StateMachineVisitor visitor)
    {
        visitor.Visit(this);
    }

    public async Task Execute(BehaviorContext<RectificationDocumentProcessingState> context, IBehavior<RectificationDocumentProcessingState> next)
    {
        await _archiveService.ArchiveRectificationSagaAsync(context.Saga.CorrelationId);
        await next.Execute(context);
    }

    public async Task Execute<T>(BehaviorContext<RectificationDocumentProcessingState, T> context, IBehavior<RectificationDocumentProcessingState, T> next) where T : class
    {
        await _archiveService.ArchiveRectificationSagaAsync(context.Saga.CorrelationId);
        await next.Execute(context);
    }

    public Task Faulted<TException>(BehaviorExceptionContext<RectificationDocumentProcessingState, TException> context, IBehavior<RectificationDocumentProcessingState> next) where TException : Exception
    {
        return next.Faulted(context);
    }

    public Task Faulted<T, TException>(BehaviorExceptionContext<RectificationDocumentProcessingState, T, TException> context, IBehavior<RectificationDocumentProcessingState, T> next) where T : class where TException : Exception
    {
        return next.Faulted(context);
    }
}
