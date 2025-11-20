using MassTransit;
using MasstransitDashboard.Components;
using MasstransitDashboard.Data;
using MasstransitDashboard.Endpoints;
using MasstransitDashboard.Sagas;
using MasstransitDashboard.Sagas.Activities;
using MasstransitDashboard.Sagas.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.FluentUI.AspNetCore.Components;
using Npgsql;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddFluentUIComponents();

builder.Services.AddOpenApi();

builder.Services.AddHttpClient();

// Get PostgreSQL connection string from configuration
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                       "Host=localhost;Port=5432;Database=masstransit_dashboard;Username=dashboard_user;Password=dashboard_password";

// Register scoped DbContext for MassTransit saga persistence
builder.Services.AddDbContext<SagaDbContext>(options =>
    options.UseNpgsql(connectionString,
        npgsqlOptions => npgsqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// Register DbContext factory for Blazor components and API endpoints
builder.Services.AddSingleton<IDbContextFactory<SagaDbContext>>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var connString = config.GetConnectionString("DefaultConnection") ??
                     "Host=localhost;Port=5432;Database=masstransit_dashboard;Username=dashboard_user;Password=dashboard_password";

    var options = new DbContextOptionsBuilder<SagaDbContext>()
        .UseNpgsql(connString,
            npgsqlOptions => npgsqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
        .Options;
    return new PooledDbContextFactory<SagaDbContext>(options);
});

// Register read-only DbContext factory for lock-free queries
builder.Services.AddSingleton<IDbContextFactory<ReadOnlySagaDbContext>>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var connString = config.GetConnectionString("DefaultConnection") ??
                     "Host=localhost;Port=5432;Database=masstransit_dashboard;Username=dashboard_user;Password=dashboard_password";

    var options = new DbContextOptionsBuilder<ReadOnlySagaDbContext>()
        .UseNpgsql(connString,
            npgsqlOptions => npgsqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
        .Options;
    return new PooledDbContextFactory<ReadOnlySagaDbContext>(options);
});

builder.Services.AddOptions<SqlTransportOptions>().Configure(options =>
{
    options.ConnectionString = connectionString;
});
builder.Services.AddPostgresMigrationHostedService(x => { });

// Register Move saga activities
builder.Services.AddScoped<ProcessAttachmentsActivity>();
builder.Services.AddScoped<CreateContactCaseActivity>();
builder.Services.AddScoped<CreateMoveFileActivity>();
builder.Services.AddScoped<ArchiveMoveSagaActivity>();

// Register Rectification saga activities
builder.Services.AddScoped<ProcessRectificationAttachmentsActivity>();
builder.Services.AddScoped<CreateRectificationContactCaseActivity>();
builder.Services.AddScoped<CreateRectificationActivity>();
builder.Services.AddScoped<ArchiveRectificationSagaActivity>();

// Register saga archive service
builder.Services.AddScoped<SagaArchiveService>();

builder.Services.AddMassTransit(x =>
{
    // Register Move saga
    x.AddSagaStateMachine<MoveDocumentProcessingStateMachine, MoveDocumentProcessingState>()
        .EntityFrameworkRepository(r =>
        {
            r.ExistingDbContext<SagaDbContext>();
            r.UsePostgres();

            // Configure concurrency for PostgreSQL
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
        });

    // Register Rectification saga
    x.AddSagaStateMachine<RectificationDocumentProcessingStateMachine, RectificationDocumentProcessingState>()
        .EntityFrameworkRepository(r =>
        {
            r.ExistingDbContext<SagaDbContext>();
            r.UsePostgres();

            // Configure concurrency for PostgreSQL
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
        });

    x.AddSqlMessageScheduler();

    x.UsingPostgres(connectionString,
        (context, cfg) =>
        {
            cfg.UseSqlMessageScheduler();

            // Configure message retry
            cfg.UseMessageRetry(retry => retry.Immediate(5));

            cfg.ConfigureEndpoints(context);
        });
});

var app = builder.Build();

// Initialize PostgreSQL database and create transport schema
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SagaDbContext>();
    db.Database.EnsureCreated(); // Creates the database and schema if it doesn't exist

    // Create the transport schema for MassTransit SQL transport
    using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();
    using var command = new NpgsqlCommand("CREATE SCHEMA IF NOT EXISTS transport", connection);
    await command.ExecuteNonQueryAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", true);
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.WithTitle("MassTransit Dashboard API")
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
});

// Map saga API endpoints
app.MapSagaEndpoints();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
