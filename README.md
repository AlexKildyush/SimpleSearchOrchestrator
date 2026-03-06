# Simple Search Orchestrator

Сервис-оркестратор поиска в виде набора проектов:

- `SimpleSearchOrchestrator.Api` - controllers
- `SimpleSearchOrchestrator.Application` - orchestration logic
- `SimpleSearchOrchestrator.Domain` - models
- `SimpleSearchOrchestrator.Infrastructure` - repositories + queue + worker
- `SimpleSearchOrchestrator.SearchEngineClient` - mock external search service
- `SimpleSearchOrchestrator.Tests` - тесты оркестрации

## Архитектура

- `Domain` хранит сущности `SourceRecord`, `IndexingJobRecord` и статусы.
- `Application` содержит use-case логику: submit/status/cancel/reindex/search, retry, idempotency.
- `Infrastructure` реализует `in-memory` репозитории и фонового воркера.
- `SearchEngineClient` реализует `ISearchEngineClient` в виде мока.
- `Api` поднимает HTTP-контроллеры и wiring зависимостей.

## Основные API

- `POST /api/indexing/jobs`
- `GET /api/indexing/jobs/{jobId}`
- `POST /api/indexing/jobs/{jobId}/cancel`
- `POST /api/indexing/reindex/{sourceId}`
- `GET /api/sources/{sourceId}`
- `GET /api/search?q=...&limit=...`
- `GET /health`

## Технические детали

- Идемпотентность: заголовок `Idempotency-Key`.
- Корреляция: заголовок `X-Correlation-Id`.
- Ошибки внешнего движка:
  - timeout -> retry до `MaxAttempts`, затем `TimedOut`
  - failure -> `Failed`
  - partial -> `PartiallyCompleted`

## Запуск

```bash
dotnet run --project SimpleSearchOrchestrator.Api
```

## Тесты

```bash
dotnet test SimpleSearchOrchestrator.sln
```
