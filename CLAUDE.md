# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
dotnet build          # Build the project
dotnet run            # Run the API (http://localhost:5274, Scalar UI at /scalar)
dotnet restore        # Restore NuGet packages

# EF Core migrations
dotnet ef migrations add <MigrationName>
dotnet ef database update

# Start PostgreSQL dependency
docker-compose up -d
```

There are no tests in this project.

## Architecture

**ASP.NET Core 10 Minimal API** for CRUD management of notes, backed by PostgreSQL via Entity Framework Core.

**Request flow:** HTTP request → `NotesEndpoints` (route handlers) → `AppDbContext` (EF Core) → PostgreSQL

**Key patterns:**
- **Minimal APIs** — no controllers; all routes defined in `Endpoints/NotesEndpoints.cs` as extension methods on `WebApplication`
- **DTOs** — separate input (`CreateNoteRequest`, `UpdateNoteRequest`, `NotesQuery`) and output (`NoteDTO`, `PagedResult<T>`) types; the domain `Note` model is never returned directly
- **Pagination** — `NotesQuery` carries optional `Page`/`PageSize`; `QueryableExtensions.ToPagedResultAsync` applies them; if omitted, all results are returned
- **Validation** — inline `ValidateNote()` private method inside `NotesEndpoints`; returns `{ error: "..." }` on failure
- **Read queries** use `AsNoTracking()` for performance

**Layers:**
| Directory | Purpose |
|-----------|---------|
| `Models/` | Domain entity (`Note`) |
| `DTOs/` | Request/response shapes |
| `Data/` | `AppDbContext` (single `DbSet<Note>`) |
| `Endpoints/` | Route definitions and handler logic |
| `Extensions/` | `IQueryable<T>` pagination helper |
| `Migrations/` | EF Core schema migrations |

**Database:** PostgreSQL 16, connection string in `appsettings.json` (host `localhost:5432`, db `notesdb`, user/pass `postgres/postgres`). Docker Compose runs the DB container (`docker-compose up -d`).

**API documentation:** Scalar UI is served at `/scalar` in Development (launched automatically by the `http` profile).
