# Habit Tracker MCP Server

Minimal [Model Context Protocol](https://modelcontextprotocol.io) server that
proxies the Habit Tracker REST API so Claude Code can manage habits through
natural language.

## Prerequisites

- Python 3.10+
- The Habit Tracker **backend must already be running** on `API_BASE_URL`
  (default `http://localhost:5000`). Every tool call makes a live HTTP request —
  there is no local cache. If the backend is down, every tool call will fail
  with "Connection refused".

Verify the backend is up before starting the MCP server:

```bash
curl http://localhost:5000/health
# expected: {"status":"Healthy"}
```

## Run locally

```bash
python -m venv .venv
.venv\Scripts\activate       # Windows
# source .venv/bin/activate  # macOS/Linux

pip install -r requirements.txt
cp .env.example .env          # edit if backend uses a different URL or API key
```

### Option A — Interactive test with the MCP Inspector

```bash
mcp dev server.py
```

Opens a browser UI that lets you call every tool, read `habits://all`, and
render the `daily_checkin` prompt against the live backend. Use this for a
workshop sanity-check before wiring Claude Code.

### Option B — stdio run (how Claude Code launches it)

```bash
python server.py
```

The process speaks MCP over stdio and will just sit there waiting for a client.
Claude Code starts it automatically once it's registered (see root `README.md`).

## Configuration

The server reads its settings from **`mcp-server/.env`** (via `python-dotenv`).

> The `.env` file **must live next to `server.py`**. The server loads it via an
> absolute path (`Path(__file__).parent / ".env"`) so it works even when Claude
> Code launches the process from the repo root. A root-level `.env` is ignored.

| Variable       | Default                    | Purpose                               |
|----------------|----------------------------|---------------------------------------|
| `API_BASE_URL` | `http://localhost:5000`    | Base URL of the Habit Tracker backend |
| `API_KEY`      | `dev-api-key-change-me`    | Sent as `X-Api-Key` on every request  |

Keep `API_KEY` in sync with `Api:Key` in `backend/HabitTracker.Api/appsettings.json`.

### How errors surface

Every tool makes a single `httpx` call and calls `response.raise_for_status()`.
Failures propagate up as `ToolError` back to the MCP client (Claude Code), so
the user sees a clear message (e.g. *"401 Unauthorized"* or *"Connection
refused"*). The server **never** falls back to `curl` or any shell.

## What it exposes

- **Tools**: `list_habits`, `create_habit`, `update_habit`, `delete_habit`, `log_habit`, `habit_summary`
- **Resource**: `habits://all` — plain-text snapshot of all active habits
- **Prompt**: `daily_checkin` — guided check-in walkthrough

See the root `README.md` for wiring this server into Claude Code.
