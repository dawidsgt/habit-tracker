# Habit Tracker — Claude Code Guide

Workshop project. Architecture:

```
[Claude Code] -> [MCP Server (Python)] -> [Backend REST API (.NET 9)] -> [PostgreSQL]
```

## Project structure

```
habit-tracker/
├── backend/HabitTracker.Api/   # ASP.NET Core 9 Web API, EF Core + Npgsql
│   ├── Controllers/            # HTTP routes
│   ├── Services/               # Business logic (interfaces + impl)
│   ├── Data/                   # AppDbContext (EF Core)
│   ├── Models/                 # Habit, HabitLog entities
│   ├── Dtos/                   # Request/response DTOs with validation
│   ├── Middleware/             # ApiKeyMiddleware (X-Api-Key)
│   └── Program.cs              # Composition root
├── mcp-server/                 # FastMCP server wrapping the API
│   ├── server.py               # Tools, resource, prompt
│   └── requirements.txt
├── .claude/
│   ├── agents/habit-reviewer.md     # Sub-agent that reviews habits
│   ├── skills/seed-habits/SKILL.md  # Skill that seeds demo data
│   ├── hooks/pre-edit.sh            # Pre-tool-use hook
│   ├── hooks/post-edit.sh           # Post-tool-use hook (builds/lints)
│   └── settings.json                # Hook wiring
├── docker-compose.yml          # PostgreSQL only
├── .env.example
└── README.md
```

## Configuration files

| File | Purpose |
|------|---------|
| `backend/HabitTracker.Api/appsettings.json` | Backend API key (`Api:Key`) and Postgres connection string |
| `mcp-server/.env` | MCP server's `API_BASE_URL` and `API_KEY` (must match backend) |
| `docker-compose.yml` | Postgres credentials — must stay in sync with the connection string |
| `.claude/settings.json` | Hook wiring (pre/post-edit) |

> The MCP server reads `mcp-server/.env` only — a root `.env` is ignored by it.

## Workflow

### Day-to-day

1. `docker compose up -d` — start Postgres.
2. `dotnet run --project backend/HabitTracker.Api` — start the API on http://localhost:5000.
3. The MCP server is started automatically by Claude Code once registered (see `README.md`).
4. Verify: `curl http://localhost:5000/health` and run `/mcp` in Claude Code to confirm connected.

### When editing the backend

1. Stop the running API (`Ctrl+C`) before rebuilding — it holds a file lock on `bin/Debug/net9.0/`.
2. Add/modify DTO → service → controller in that order. Keep validation on the DTO, not inside the service.
3. `dotnet build` to catch type errors fast; `dotnet run` to verify end-to-end.
4. If you changed an entity (e.g. added a column), `docker compose down -v` to drop the schema, then `docker compose up -d` and restart the API — `EnsureCreated()` will recreate it.
5. Verify: `curl -H "X-Api-Key: dev-api-key-change-me" http://localhost:5000/api/habits` returns expected data.

### When editing the MCP server

1. If Claude Code is connected, restart it (or `/mcp reconnect habit-tracker`) so it picks up new tools/arg changes.
2. Keep the MCP layer thin: one tool = one REST call. Push business logic into the API.
3. Use `mcp dev mcp-server/server.py` to exercise changes in the Inspector without restarting Claude Code.
4. Verify: run `/mcp` in Claude Code and confirm `habit-tracker` shows **connected** with the updated tool list.

## MCP tools → REST endpoints

| MCP tool         | HTTP call                                   | Notes                                      |
|------------------|---------------------------------------------|--------------------------------------------|
| `list_habits`    | `GET /api/habits?includeArchived={bool}`    | Default `includeArchived=false`.           |
| `create_habit`   | `POST /api/habits`                          | Body = camelCase DTO (`name`, `frequency`, …). |
| `update_habit`   | `PUT /api/habits/{id}`                      | Full replace; includes `isArchived`.       |
| `delete_habit`   | `DELETE /api/habits/{id}`                   | 204 → wrapped as `{ok: true}` in Python.   |
| `log_habit`      | `POST /api/habits/{id}/logs`                | Upsert on `(habitId, date)`.               |
| `habit_summary`  | `GET /api/habits/{id}/summary`              | Streak = consecutive `"done"` days ending today. |
| resource `habits://all` | `GET /api/habits`                    | Serialized as plain text for quick scan.   |
| prompt `daily_checkin`  | *(no HTTP call)*                     | Returns a templated instruction string.    |

Every call forwards the `X-Api-Key` header from `mcp-server/.env` (`API_KEY`)
so it matches `Api:Key` in `appsettings.json`.

## Conventions

- All API requests require `X-Api-Key: <key>` (except `/health`, `/swagger`, `/openapi`).
- Validation via `System.ComponentModel.DataAnnotations` on DTOs; controllers return 400 automatically via `[ApiController]`.
- EF Core schema is created on startup (`Database.EnsureCreated()`) — workshop convenience, not migrations.
- `DateOnly` is used for `HabitLog.Date`.
- Keep files small. Prefer adding new DTO/service methods over growing existing ones.

## Useful commands

```bash
dotnet build                                   # build backend
dotnet run --project backend/HabitTracker.Api  # run backend
docker compose up -d                            # start Postgres
docker compose down -v                          # stop Postgres and wipe data
```

## Claude Code helpers available here

- **Agent**: `habit-reviewer` — `.claude/agents/habit-reviewer.md`
- **Skill**: `seed-habits` — `.claude/skills/seed-habits/SKILL.md`
- **Hooks**: `pre-edit.sh` (blocks edits to protected files) and `post-edit.sh` (builds .cs, byte-compiles .py).
