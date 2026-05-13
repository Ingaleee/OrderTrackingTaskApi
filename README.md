# OrderTracking Task API

Task API на .NET 9 для управления задачами.

Проект реализует создание, получение, завершение и удаление задач. При завершении задачи API сохраняет состояние в PostgreSQL и публикует событие `task.completed` в RabbitMQ.

## Stack

- .NET 9
- ASP.NET Core Minimal API
- Entity Framework Core
- PostgreSQL
- RabbitMQ
- xUnit
- Docker Compose

## Quick Start

```bash
docker compose up --build
```

API будет доступен по адресу:

```text
http://localhost:8080
```

RabbitMQ Management UI:

```text
http://localhost:15672
login: guest
password: guest
```

При старте API автоматически применяет EF Core migrations.

## API

### Health Check

```bash
curl http://localhost:8080/health
```

Expected response:

```json
{
  "status": "ok"
}
```

### Create Task

```bash
curl -X POST http://localhost:8080/tasks \
  -H "Content-Type: application/json" \
  -d '{"title":"Buy milk","priority":"High"}'
```

`priority` optional. Allowed values: `Low`, `Medium`, `High`.
Default value: `Medium`.

Validation:

- `title` is required
- `title` max length is 200 characters
- invalid `priority` returns `400 Bad Request`

Response:

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Buy milk",
  "isCompleted": false,
  "createdAt": "2026-05-13T10:00:00Z",
  "completedAt": null,
  "priority": "High"
}
```

### Get Tasks

```bash
curl http://localhost:8080/tasks
```

Returns all tasks ordered by creation date descending.

### Complete Task

```bash
curl -X PUT http://localhost:8080/tasks/{id}/complete
```

Responses:

- `204 No Content` - task completed
- `404 Not Found` - task does not exist
- `409 Conflict` - task is already completed

On successful completion API publishes RabbitMQ event:

```json
{
  "taskId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Buy milk",
  "completedAt": "2026-05-13T10:05:00Z",
  "priority": "High"
}
```

Exchange: `task.events`
Routing key: `task.completed`

### Delete Task

```bash
curl -X DELETE http://localhost:8080/tasks/{id}
```

Responses:

- `204 No Content` - task deleted
- `404 Not Found` - task does not exist

## Tests

```bash
dotnet test
```

Tests cover:

- task creation and validation
- HTTP endpoints
- task completion
- duplicate completion conflict
- concurrency handling
- event publishing through test publisher

## Project Structure

```text
src/
  OrderTracking.Domain           Domain model and business rules
  OrderTracking.Application      Use cases and application abstractions
  OrderTracking.Contracts        Request, response and event DTOs
  OrderTracking.Infrastructure   EF Core, PostgreSQL, RabbitMQ, system services
  OrderTracking.Presentation.Api Minimal API endpoints and startup

tests/
  OrderTracking.Presentation.Api.Tests
```

## Architecture Notes

- Domain logic is kept inside `TaskItem`.
- API endpoints are thin and delegate work to application handlers.
- EF Core uses PostgreSQL `xmin` for optimistic concurrency.
- RabbitMQ publishing is asynchronous and does not block task completion.
- If RabbitMQ is unavailable, the task remains completed and publish failure is logged.
- This project does not implement transactional outbox or exactly-once delivery.

## Local Run Without Docker

PostgreSQL and RabbitMQ must be running locally with settings from `appsettings.json`.

```bash
dotnet restore
dotnet run --project src/OrderTracking.Presentation.Api/OrderTracking.Presentation.Api.csproj
```

Default connection string:

```text
Host=localhost;Port=5432;Database=order_tracking;Username=postgres;Password=postgres
```

## Verified

Current checks passed:

- `dotnet test`
- Docker build
- live API requests
- PostgreSQL migration
- RabbitMQ `task.completed` message delivery
