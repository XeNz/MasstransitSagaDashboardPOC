using MassTransit;
using MasstransitDashboard.Sagas.Events;

namespace MasstransitDashboard.Sagas.Activities;

public class CreateRectificationActivity : IStateMachineActivity<RectificationDocumentProcessingState>
{
    private readonly ILogger<CreateRectificationActivity> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public CreateRectificationActivity(
        ILogger<CreateRectificationActivity> logger,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    public void Probe(ProbeContext context)
    {
        context.CreateScope("create-rectification");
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
        _logger.LogInformation("Creating rectification for saga {CorrelationId}", context.Saga.CorrelationId);

        try
        {
            // Mock API call to create rectification
            var httpClient = _httpClientFactory.CreateClient();

            // Simulate API call with delay
            await Task.Delay(150);

            // Generate mock rectification ID
            var rectificationId = $"RECT-{Guid.NewGuid().ToString()[..8].ToUpper()}";

            _logger.LogInformation("Rectification created successfully: {RectificationId} for contact case {ContactCaseId}",
                rectificationId,
                context.Saga.ContactCaseId);

            await context.Publish(new RectificationCreated
            {
                CorrelationId = context.Saga.CorrelationId,
                RectificationId = rectificationId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create rectification for saga {CorrelationId}", context.Saga.CorrelationId);

            await context.Publish(new ProcessingFailed
            {
                CorrelationId = context.Saga.CorrelationId,
                ErrorMessage = $"Failed to create rectification: {ex.Message}"
            });
        }
    }
}
