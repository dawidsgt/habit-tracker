# Habit Tracker — MCP Workshop

A small end-to-end project for the **"Build your own MCP Server with AI Support"**
workshop. You'll wire Claude Code to a Python MCP server that talks to a
.NET 9 REST API backed by PostgreSQL.

## Architecture

```
┌────────────────┐  MCP (stdio)   ┌──────────────────┐  HTTP + X-Api-Key  ┌──────────────────┐  SQL   ┌────────────┐
│  Claude Code   │ ─────────────▶ │  MCP Server      │ ─────────────────▶ │  REST API        │ ─────▶ │ PostgreSQL │
│  (chat / CLI)  │ ◀───────────── │  (Python,        │ ◀───────────────── │  (.NET 9 / EF    │ ◀───── │  (Docker)  │
│                │   tool results │   FastMCP)       │   JSON responses   │   Core / Npgsql) │        │            │
└────────────────┘                └──────────────────┘                    └──────────────────┘        └────────────┘
```

Each layer has a single responsibility:

| Layer          | Role                                                                 |
|----------------|----------------------------------------------------------------------|
| Claude Code    | Parses user intent; calls MCP tools/resources/prompts.               |
| MCP Server     | Declares tools/resources/prompts; forwards calls to the REST API.    |
| REST API       | CRUD + validation + API-key auth; persists via EF Core.              |
| PostgreSQL     | Durable storage for `Habit` and `HabitLog`.                          |

See [How it fits together](#how-it-fits-together) for a walk-through of a single request.

## Prerequisites

- .NET 9 SDK
- Python 3.10+
- Docker Desktop (for PostgreSQL)
- Claude Code

## Installation

```bash
git clone <this-repo>
cd habit-tracker
cp .env.example .env
```

### 1. Start PostgreSQL

```bash
docker compose up -d
```

### 2. Run the backend

```bash
cd backend/HabitTracker.Api
dotnet restore
dotnet run
```

The API listens on http://localhost:5000. The schema is created automatically
on first run.

Quick smoke test:

```bash
curl http://localhost:5000/health
curl -H "X-Api-Key: dev-api-key-change-me" http://localhost:5000/api/habits
```

Swagger UI is enabled at **http://localhost:5000/swagger** — use the
**Authorize** button and paste your API key to try endpoints from the browser.

See the [Backend Testing](#backend-testing) section below for full curl examples.

### 3. Run the MCP server

> ⚠️ The backend must already be running (step 2). The MCP server is a thin
> wrapper; every tool call goes through to the REST API.

```bash
cd mcp-server
python -m venv .venv
.venv\Scripts\activate          # Windows
# source .venv/bin/activate     # macOS/Linux
pip install -r requirements.txt
cp .env.example .env            # edit API_KEY if you changed it on the backend
```

Sanity-check it against the live backend using the MCP Inspector:

```bash
mcp dev server.py
```

This opens a browser UI where you can invoke tools (`list_habits`, `create_habit`,
`log_habit`, `habit_summary`), read the `habits://all` resource, and render the
`daily_checkin` prompt — all against your running API.

For the "real" run (what Claude Code will launch), just:

```bash
python server.py
```

The server speaks MCP over stdio; Claude Code starts it automatically after you
register it in step 4.

### 4. Connect Claude Code to the MCP server

From the repo root, register the server with the Claude Code CLI.
Using the venv Python directly avoids PATH issues — no system `python` alias can break it.

**Windows (cmd / PowerShell):**

```cmd
claude mcp add habit-tracker --scope local -- mcp-server\.venv\Scripts\python.exe mcp-server/server.py
```

**Windows (bash / Git Bash):**

```bash
claude mcp add habit-tracker --scope local -- \
  mcp-server/.venv/Scripts/python.exe mcp-server/server.py
```

**macOS / Linux:**

```bash
claude mcp add habit-tracker --scope local -- \
  mcp-server/.venv/bin/python mcp-server/server.py
```

Then start Claude Code in this folder:

```bash
claude
```

Verify the server is connected: run `/mcp` inside Claude Code and confirm `habit-tracker` shows **connected**.

Try asking: *"List my habits"* or *"Create a habit called Read 20 pages, daily."*

## Talking to it in natural language

Once Claude Code is connected, you don't call the tools yourself — you just
describe what you want. Claude picks the right tool, fills in the arguments,
and shows you the result. Examples that all work today:

| You say…                                            | Claude calls                                       |
|-----------------------------------------------------|----------------------------------------------------|
| "List my habits"                                    | `list_habits`                                      |
| "Create a habit called *Read 20 pages*, daily"      | `create_habit(name, frequency="daily")`            |
| "I meditated today" / "Mark meditation as done"     | `log_habit(habit_id, date=today, status="done")`   |
| "Skip workout today"                                | `log_habit(habit_id, date=today, status="skipped")`|
| "Show my progress" / "How's my reading streak?"     | `habit_summary(habit_id)`                          |
| "Archive the journaling habit"                      | `update_habit(..., is_archived=true)`              |
| "Delete the test habit"                             | `delete_habit(habit_id)`                           |
| "Run a daily check-in for today"                    | prompt `daily_checkin` (guided walkthrough)        |
| "Review my habits"                                  | sub-agent `habit-reviewer`                         |
| "Seed some demo habits"                             | skill `seed-habits`                                |

If Claude asks clarifying questions (e.g. which habit you mean), that's usually
because there are multiple matches — just answer in plain language.

## Usage

Once everything is wired up, Claude Code has access to:

### MCP Tools
| Tool             | What it does                                      |
|------------------|---------------------------------------------------|
| `list_habits`    | List habits (optionally including archived ones)  |
| `create_habit`   | Create a new habit                                |
| `update_habit`   | Update an existing habit                          |
| `delete_habit`   | Delete a habit and its logs                       |
| `log_habit`      | Mark a habit as done/skipped for a given date     |
| `habit_summary`  | Get streak + totals for a habit                   |

### MCP Resource
- `habits://all` — plain-text snapshot of all active habits.

### MCP Prompt
- `daily_checkin` — guided check-in for a given date.

### Claude Code extras (in `.claude/`)
- **Agent** `habit-reviewer` — reviews habits and flags streaks at risk.
- **Skill** `seed-habits` — seeds four demo habits.
- **Hooks** `pre-edit.sh` / `post-edit.sh` — run around every file edit.

## Configuration

### Backend — `backend/HabitTracker.Api/appsettings.json`

| Setting                     | Default                            | Notes                                       |
|-----------------------------|------------------------------------|---------------------------------------------|
| `Api:Key`                   | `dev-api-key-change-me`            | Must match `API_KEY` in `mcp-server/.env`   |
| `ConnectionStrings:Default` | `Host=localhost;Port=5432;Database=habittracker;Username=habit;Password=habit` | Matches `docker-compose.yml` defaults |

You can override any setting at runtime with an environment variable (double-underscore separator):

```bash
Api__Key=my-secret dotnet run --project backend/HabitTracker.Api
```

### MCP server — `mcp-server/.env`

| Variable       | Default                 | Notes                                             |
|----------------|-------------------------|---------------------------------------------------|
| `API_BASE_URL` | `http://localhost:5000` | URL of the running backend                        |
| `API_KEY`      | `dev-api-key-change-me` | Must match `Api:Key` in `appsettings.json`        |

Copy from the example before first run:

```bash
cp mcp-server/.env.example mcp-server/.env
```

> **Important:** the MCP server reads `mcp-server/.env`, not the root `.env`. A root-level `.env` is ignored by the MCP server.

### PostgreSQL — `docker-compose.yml`

The defaults used by both Docker Compose and the connection string above:

| Variable            | Default        |
|---------------------|----------------|
| `POSTGRES_DB`       | `habittracker` |
| `POSTGRES_USER`     | `habit`        |
| `POSTGRES_PASSWORD` | `habit`        |
| Port                | `5432`         |

If you change these in `docker-compose.yml`, update `ConnectionStrings:Default` in `appsettings.json` to match.

**The key rule:** `Api:Key` (backend) and `API_KEY` (MCP server) must always be identical.

## Backend Testing

The backend exposes a CRUD API for habits plus per-habit logs and a summary.
All endpoints (except `/health`, `/swagger`, `/openapi`) require the
`X-Api-Key` header.

### Start it

```bash
docker compose up -d                              # PostgreSQL
dotnet run --project backend/HabitTracker.Api     # API on :5000
```

### API key

Default dev key: `dev-api-key-change-me` (set in `backend/HabitTracker.Api/appsettings.json`
under `Api:Key`). Override per-environment via env var `Api__Key` — for example:

```bash
Api__Key=my-real-key dotnet run --project backend/HabitTracker.Api
```

### Swagger UI

Open **http://localhost:5000/swagger** → click **Authorize** → paste the API key
into the `ApiKey` field → **Authorize** → close. All "Try it out" calls now send
`X-Api-Key` automatically.

### curl examples

Replace `$KEY` below with your API key (`export KEY=dev-api-key-change-me` first).

**Health (no key required):**

```bash
curl http://localhost:5000/health
```

**Create a habit:**

```bash
curl -X POST http://localhost:5000/api/habits \
  -H "X-Api-Key: $KEY" \
  -H "Content-Type: application/json" \
  -d '{"name":"Read 20 pages","frequency":"daily","category":"learning"}'
```

**List habits:**

```bash
curl -H "X-Api-Key: $KEY" http://localhost:5000/api/habits
```

**Log habit status** (assumes habit id 1; `date` is `YYYY-MM-DD`, `status` is `done` or `skipped`):

```bash
curl -X POST http://localhost:5000/api/habits/1/logs \
  -H "X-Api-Key: $KEY" \
  -H "Content-Type: application/json" \
  -d '{"date":"2026-04-21","status":"done","note":"Morning read"}'
```

**Get all logs for a habit:**

```bash
curl -H "X-Api-Key: $KEY" http://localhost:5000/api/habits/1/logs
```

**Get summary (streak + totals):**

```bash
curl -H "X-Api-Key: $KEY" http://localhost:5000/api/habits/1/summary
```

**Update a habit:**

```bash
curl -X PUT http://localhost:5000/api/habits/1 \
  -H "X-Api-Key: $KEY" \
  -H "Content-Type: application/json" \
  -d '{"name":"Read 30 pages","frequency":"daily","category":"learning","isArchived":false}'
```

**Delete a habit:**

```bash
curl -X DELETE -H "X-Api-Key: $KEY" http://localhost:5000/api/habits/1
```

**What to expect if the key is wrong:**

```bash
curl -i http://localhost:5000/api/habits
# HTTP/1.1 401 Unauthorized
# Missing or invalid API key.
```

## Project structure

See `CLAUDE.md` for a full tour.

## How it fits together

A concrete trace of one sentence — *"I meditated today"* — flowing through
every layer:

1. **Claude Code** reads your message, notices the `habit-tracker` MCP server
   is registered, and decides this is a `log_habit` call for the meditation habit.
2. It needs the habit id first, so it calls **`list_habits`** on the MCP server.
3. The MCP server's `list_habits` function runs `GET /api/habits` with the
   `X-Api-Key` header against the **REST API** on `http://localhost:5000`.
4. The API's `ApiKeyMiddleware` checks the header; `HabitsController.GetAll`
   asks `HabitService`, which queries **PostgreSQL** via EF Core and returns JSON.
5. Claude picks the *Meditate* habit from the list, then calls **`log_habit`**
   on the MCP server with `habit_id`, today's date, and `status="done"`.
6. The MCP server does `POST /api/habits/{id}/logs`; the API validates the body
   (`[ApiController]` + DataAnnotations → 400 on bad shape), persists a
   `HabitLog`, and returns the new row as JSON.
7. Claude reports back: *"Logged Meditate as done for 2026-04-22."*

Same flow for every tool — the MCP server is deliberately a thin HTTP adapter,
so the REST API remains the single source of truth.

## Troubleshooting

### Schema looks wrong after editing a model

We use `EnsureCreated()`, **not** migrations. Adding or renaming a column won't
update an existing database. Wipe the volume and restart:

```bash
docker compose down -v     # -v also drops the named volume
docker compose up -d
dotnet run --project backend/HabitTracker.Api
```

### `python` opens the Microsoft Store on Windows

Windows 11 ships an "App execution alias" that makes `python.exe` launch the
Store when real Python isn't installed. Two fixes:

- Install Python properly: `winget install Python.Python.3.12`, then reopen
  your terminal.
- Or disable the alias: *Settings → Apps → Advanced app settings →
  App execution aliases* and turn off `python.exe` / `python3.exe`.

Once installed, register Claude Code to the MCP server using the **venv's**
Python explicitly so PATH never matters:

```bash
claude mcp add habit-tracker --scope local -- \
  "mcp-server/.venv/Scripts/python.exe" "mcp-server/server.py"
```

### Port 5000 is in use

Symptom: `dotnet run` dies with *"Failed to bind to address http://localhost:5000"*.
Causes: an older `HabitTracker.Api` still running (look in other terminals),
IIS Express, AirPlay Receiver (macOS), or another service. Either:

- Close the other process (`Ctrl+C` in the other terminal, or Task Manager), **or**
- Change the port in `backend/HabitTracker.Api/Properties/launchSettings.json`
  and also update `API_BASE_URL` in `mcp-server/.env`.

### Changes to `.cs` won't take effect

Stop the previous `dotnet run` first (`Ctrl+C`). A running process holds a lock
on `bin/Debug/net9.0/*.dll`; the next build will fail with `MSB3027`.

### Claude Code doesn't see the tools

Run `claude mcp list` to confirm `habit-tracker` is registered and its status
is *connected*. If it shows *failed*, check that the backend is up
(`curl http://localhost:5000/health`) and that the absolute path in the
`claude mcp add` command points at the correct `server.py`.

### API returns 401 for every call

The MCP server's `API_KEY` doesn't match the backend's `Api:Key`. Compare
`mcp-server/.env` with `backend/HabitTracker.Api/appsettings.json` and make
sure they're identical.

### Wrong `.env` location — tools always fail with "connection refused" or use wrong key

The MCP server loads `mcp-server/.env` via an absolute path relative to `server.py`.
A `.env` at the repo root is **not** read by the MCP server. Check:

```bash
ls mcp-server/.env      # must exist
cat mcp-server/.env     # must have API_BASE_URL and API_KEY
```

If the file is missing, copy it from the example:

```bash
cp mcp-server/.env.example mcp-server/.env
```

### MCP tool calls fail with "Connection refused"

The backend is not running. The MCP server makes a live HTTP call on every tool
invocation — it has no data of its own.

```bash
curl http://localhost:5000/health     # should return {"status":"Healthy"}
dotnet run --project backend/HabitTracker.Api
```

### MCP shows "connected" but Claude doesn't invoke tools

Claude Code found the server but is answering from its own knowledge instead of
calling your tools. Two common causes:

1. **Ask more directly.** Phrasing like *"use the habit tracker to list my habits"*
   or *"call list_habits"* forces tool use. Once Claude has used a tool in the
   session it typically continues using them.
2. **Tool list not refreshed.** If you updated `server.py` after Claude Code was
   already connected, run `/mcp reconnect habit-tracker` (or restart Claude Code)
   so the updated tool list is loaded.

## Verification checklist

Run through this after first-time setup or when something feels broken:

| # | Check | How to verify |
|---|-------|---------------|
| 1 | PostgreSQL is running | `docker compose ps` → `habittracker-db` state is `Up` |
| 2 | Backend starts cleanly | `dotnet run --project backend/HabitTracker.Api` — no errors in output |
| 3 | Backend responds | `curl http://localhost:5000/health` → `{"status":"Healthy"}` |
| 4 | API key works | `curl -H "X-Api-Key: dev-api-key-change-me" http://localhost:5000/api/habits` → `[]` or a list |
| 5 | Swagger UI loads | Open `http://localhost:5000/swagger` in a browser |
| 6 | MCP server is connected | In Claude Code run `/mcp` → `habit-tracker` shows **connected** |
| 7 | Claude uses MCP tools | Ask *"List my habits"* — the response should show a tool invocation, not a raw HTTP suggestion |

## Definition of Done — workshop checklist

| Requirement                               | Where                                                                 |
|-------------------------------------------|-----------------------------------------------------------------------|
| Backend REST API with CRUD                | `backend/HabitTracker.Api/Controllers/HabitsController.cs`            |
| API-key authentication                    | `backend/HabitTracker.Api/Middleware/ApiKeyMiddleware.cs`             |
| Input validation                          | DataAnnotations in `backend/HabitTracker.Api/Dtos/*.cs` + `[ApiController]` |
| MCP server connected to the API           | `mcp-server/server.py` (`_request` helper)                            |
| MCP tools (6)                             | `@mcp.tool()` in `mcp-server/server.py`                               |
| MCP resource                              | `habits://all` in `mcp-server/server.py`                              |
| MCP prompt                                | `daily_checkin` in `mcp-server/server.py`                             |
| Claude Code integration                   | `claude mcp add habit-tracker ...` (step 4 above)                     |
| CLAUDE.md with structure + workflow       | `CLAUDE.md`                                                           |
| Skill                                     | `.claude/skills/seed-habits/SKILL.md`                                 |
| Sub-agent                                 | `.claude/agents/habit-reviewer.md`                                    |
| Pre-edit and post-edit hooks              | `.claude/hooks/pre-edit.sh`, `.claude/hooks/post-edit.sh` + `.claude/settings.json` |
| README with install/setup/usage           | this file                                                             |
