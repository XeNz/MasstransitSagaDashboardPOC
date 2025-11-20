using MassTransit;
using MasstransitDashboard.Sagas.Services;

namespace MasstransitDashboard.Sagas.Activities;

public class ArchiveMoveSagaActivity : IStateMachineActivity<MoveDocumentProcessingState>
{
    private readonly SagaArchiveService _archiveService;

    public ArchiveMoveSagaActivity(SagaArchiveService archiveService)
    {
        _archiveService = archiveService;
    }

    public void Probe(ProbeContext context)
    {
        context.CreateScope("archive-move-saga");
    }

    public void Accept(StateMachineVisitor visitor)
    {
        visitor.Visit(this);
    }

    public async Task Execute(BehaviorContext<MoveDocumentProcessingState> context, IBehavior<MoveDocumentProcessingState> next)
    {
        await _archiveService.ArchiveMoveSagaAsync(context.Saga);
        await next.Execute(context);
    }

    public async Task Execute<T>(BehaviorContext<MoveDocumentProcessingState, T> context, IBehavior<MoveDocumentProcessingState, T> next) where T : class
    {
        await _archiveService.ArchiveMoveSagaAsync(context.Saga);
        await next.Execute(context);
    }

    public Task Faulted<TException>(BehaviorExceptionContext<MoveDocumentProcessingState, TException> context, IBehavior<MoveDocumentProcessingState> next) where TException : Exception
    {
        return next.Faulted(context);
    }

    public Task Faulted<T, TException>(BehaviorExceptionContext<MoveDocumentProcessingState, T, TException> context, IBehavior<MoveDocumentProcessingState, T> next) where T : class where TException : Exception
    {
        return next.Faulted(context);
    }
}
