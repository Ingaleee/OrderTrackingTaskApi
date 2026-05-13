# OrderTracking Task API

Тестовое задание на .NET 9: Minimal API + PostgreSQL/EF Core + RabbitMQ publish.

## Что реализовано

- `POST /tasks` — создание задачи.
- `GET /tasks` — получение всех задач.
- `PUT /tasks/{id}/complete` — завершение задачи, заполнение `CompletedAt`, публикация события `task.completed`.
- `DELETE /tasks/{id}` — жесткое удаление задачи.
- Валидация `Title`: не пустой, максимум 200 символов.
- `Priority` по умолчанию `Medium`.
- Optimistic concurrency через PostgreSQL `xmin` / EF Core `IsRowVersion()`.
- При повторном завершении задачи возвращается `409 Conflict`.
- RabbitMQ publisher не блокирует HTTP-поток: API кладет событие во внутреннюю bounded queue, а отдельный hosted service публикует его в RabbitMQ.
- Если RabbitMQ недоступен, задача остается завершенной, ошибка публикации логируется.
- Graceful shutdown: publisher закрывает очередь, пытается допубликовать уже принятые события в течение 5 секунд, затем закрывает канал и соединение.
- Интеграционный тест через `WebApplicationFactory`: создание задачи → завершение → проверка опубликованного события через spy publisher.

## Архитектура

```text
src/
  OrderTracking.Domain
  OrderTracking.Application
  OrderTracking.Contracts
  OrderTracking.Infrastructure
  OrderTracking.Presentation.Api

tests/
  OrderTracking.Presentation.Api.Tests
```

### Domain

Содержит доменную модель:

- `TaskItem`
- `Priority`
- `DomainException`

`TaskItem` не является простым мешком свойств. У него есть доменное поведение:

- `Create(...)`
- `Complete(...)`

`CompletedAt` выставляется только внутри `Complete(...)`.

### Application

Содержит use case-ы:

- `CreateTaskHandler`
- `GetTasksHandler`
- `CompleteTaskHandler`
- `DeleteTaskHandler`

Здесь находится бизнес-сценарий завершения задачи и обработка `DbUpdateConcurrencyException`.

### Contracts

Содержит внешние DTO:

- `CreateTaskRequest`
- `TaskResponse`
- `TaskCompletedIntegrationEvent`

Domain entity не отдается наружу напрямую.

### Infrastructure

Содержит:

- `AppDbContext`
- EF Core конфигурации
- миграцию `InitialCreate`
- RabbitMQ publisher
- `SystemClock`

### Presentation.Api

Содержит только HTTP-край:

- `Program.cs`
- `TasksEndpoints.cs`

Endpoint-ы тонкие: принимают request, вызывают handler, возвращают HTTP-ответ.

## Быстрый запуск через Docker

```bash
docker compose up --build
```

API будет доступен здесь:

```text
http://localhost:8080
```

RabbitMQ Management UI:

```text
http://localhost:15672
login: guest
password: guest
```

## Проверка API

### Создать задачу

```bash
curl -X POST http://localhost:8080/tasks \
  -H "Content-Type: application/json" \
  -d '{"title":"Buy milk","priority":"High"}'
```

Ответ:

```json
{
  "id": "...",
  "title": "Buy milk",
  "isCompleted": false,
  "createdAt": "...",
  "completedAt": null,
  "priority": "High"
}
```

### Получить задачи

```bash
curl http://localhost:8080/tasks
```

### Завершить задачу

```bash
curl -X PUT http://localhost:8080/tasks/{id}/complete
```

Первый вызов вернет:

```text
204 No Content
```

Повторный вызов вернет:

```text
409 Conflict
```

### Удалить задачу

```bash
curl -X DELETE http://localhost:8080/tasks/{id}
```

## Локальный запуск без Docker для API

Подними PostgreSQL и RabbitMQ сам, затем:

```bash
dotnet restore
dotnet run --project src/OrderTracking.Presentation.Api/OrderTracking.Presentation.Api.csproj
```

Миграции применяются автоматически при старте API, кроме окружения `Testing`.

## Тесты

```bash
dotnet test
```

Тест подменяет RabbitMQ publisher на spy-реализацию и не требует реального RabbitMQ.

## Важный архитектурный компромисс

Это решение не делает transactional outbox и не обещает exactly-once delivery. По ТЗ задача должна завершаться даже при недоступном RabbitMQ, а ошибка публикации должна логироваться. Поэтому выбран controlled async publisher через bounded in-memory queue.

Если бы это был production-сервис с гарантией доставки событий, следующим шагом был бы transactional outbox: завершение задачи и запись outbox-сообщения в одной транзакции БД, затем отдельный worker для надежной публикации.
