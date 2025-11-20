# MassTransit Dashboard POC / prototype

## What

Provides a dashboard for viewing active and completed MassTransit sagas.
Quite a bit has been concocted by AI. Do not use this code in production, it's just a proof of concept.

## Prerequisites

- .NET 10.0 SDK or later
- Docker and Docker Compose (for PostgreSQL)

## Things learned

- FluentUI looks pretty decent with default configuration
- InMemory or Sqlite are not suitable for advanced MassTransit workloads, not even for development/prototyping purposes
- MassTransit sagas will require a lot of code. Both the routing slip in saga as the saga with custom activities is a lot of code
- Retry logic has to be written manually when writing custom activities in sagas
- When reading the MassTransit managed state tables, be sure to use a readonly db context so that you do not have any lock contention
- There's many ways to track completed sagas. Current implementation uses a single table with a JSON column for the full saga state which gets written to on completion using a
  custom activity
- Persistent state handling for Blazor in .NET 10 has improved a lot

## Quick Start

### 1. Start PostgreSQL

```bash
docker-compose up -d
```

This starts a PostgreSQL container with:

- **Database**: `masstransit_dashboard`
- **Username**: `dashboard_user`
- **Password**: `dashboard_password`
- **Port**: `5432`

### 2. Run the Application

```bash
cd MasstransitDashboard
dotnet run
```

The application will:

- Automatically create the database schema
- Start the web server on `http://localhost:5000` (or as configured)

### 3. Access the Dashboard

- **Main Dashboard**: `http://localhost:5000`
- **Move Sagas**: `http://localhost:5000/move-sagas`
- **Rectification Sagas**: `http://localhost:5000/rectification-sagas`
- **API Documentation**: `http://localhost:5000/scalar/v1`

## Architecture

### Database Schema

#### Active Saga Tables

- `DocumentProcessingStates` - Active Move sagas
- `RectificationDocumentProcessingStates` - Active Rectification sagas

#### Archive Table

- `CompletedSagas` - Unified archive for all completed/failed sagas
    - Stores saga type, final state, timestamps
    - Full saga state as JSON in `ContentJson` column
    - Indexed by `SagaType`, `Completed`, and `FinalState`

### Saga Types

#### Move Document Processing

Workflow for processing document uploads for move operations:

1. Process attachments with retry logic
2. Create contact case
3. Create move file

#### Rectification Processing

Workflow for processing rectification documents:

1. Process rectification attachments
2. Create rectification contact case
3. Create rectification record

### Concurrency & Performance

- **PostgreSQL**: Native multi-reader, multi-writer support
- **Read-Only Context**: Dedicated `ReadOnlySagaDbContext` for dashboard queries
- **Query Splitting**: Optimized for complex queries
- **Connection Pooling**: Efficient connection management

## API Endpoints

### Start New Saga

```bash
# Start Move saga
curl -X POST http://localhost:5000/api/saga/move/start \
  -H "Content-Type: application/json" \
  -d '{"uploadOperationId": "00000000-0000-0000-0000-000000000001"}'

# Start Rectification saga
curl -X POST http://localhost:5000/api/saga/rectification/start \
  -H "Content-Type: application/json" \
  -d '{"uploadOperationId": "00000000-0000-0000-0000-000000000002"}'
```

### Query Sagas

```bash
# Get specific saga (checks active and archived)
curl http://localhost:5000/api/saga/{correlationId}

# Get all active sagas
curl http://localhost:5000/api/saga/

# Get completed sagas (all types)
curl http://localhost:5000/api/saga/completed?limit=50

# Get completed sagas (filtered by type)
curl http://localhost:5000/api/saga/completed?type=Move&limit=50
curl http://localhost:5000/api/saga/completed?type=Rectification&limit=50
```

## Configuration

### Connection String

Edit `appsettings.json` or `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=masstransit_dashboard;Username=dashboard_user;Password=dashboard_password"
  }
}
```

### Environment Variables

You can also use environment variables:

```bash
export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=masstransit_dashboard;Username=dashboard_user;Password=dashboard_password"
```

## Development

### Stop PostgreSQL

```bash
docker-compose down
```

### Reset Database

```bash
docker-compose down -v  # Removes volumes
docker-compose up -d
dotnet run  # Will recreate schema
```

### View PostgreSQL Logs

```bash
docker-compose logs -f postgres
```

## Project Structure

```
MasstransitDashboard/
├── Components/
│   ├── Pages/
│   │   ├── Dashboard.razor          # Main dashboard
│   │   ├── MoveSagaDashboard.razor  # Move saga viewer
│   │   └── RectificationSagaDashboard.razor
│   └── Layout/                       # Layout components
├── Data/
│   ├── SagaDbContext.cs             # Main DbContext
│   ├── ReadOnlySagaDbContext.cs     # Read-only context
│   └── CompletedSagaArchive.cs      # Archive entity
├── Sagas/
│   ├── Activities/                   # Saga activities
│   ├── Events/                       # Saga events
│   ├── Services/
│   │   └── SagaArchiveService.cs    # Archive service
│   ├── MoveDocumentProcessingStateMachine.cs
│   └── RectificationDocumentProcessingStateMachine.cs
└── Program.cs                        # Application entry point

docker-compose.yml                    # PostgreSQL service
```

## Technology Stack

- **.NET 10.0**: Latest .NET framework
- **MassTransit 8.5**: Saga orchestration and messaging
- **Entity Framework Core 10.0**: Database access
- **Npgsql**: PostgreSQL provider
- **Blazor Server**: Interactive UI
- **Microsoft Fluent UI**: Component library
- **PostgreSQL 16**: Database server

## License

This is a demonstration project for educational purposes.
