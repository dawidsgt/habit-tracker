"""Habit Tracker MCP Server.

Exposes the Habit Tracker REST API as MCP tools, resources, and prompts
so that Claude Code (or any MCP-compatible client) can create, log, and
review habits in natural language.

This is intentionally small and readable for workshop use.
"""

from __future__ import annotations

import os
from pathlib import Path
from typing import Any

import httpx
from dotenv import load_dotenv
from mcp.server.fastmcp import FastMCP

# Load .env from the server's own directory, independent of the launcher's CWD.
load_dotenv(Path(__file__).resolve().parent / ".env")

API_BASE_URL = os.getenv("API_BASE_URL", "http://localhost:5000").rstrip("/")
API_KEY = os.getenv("API_KEY", "dev-api-key-change-me")

mcp = FastMCP("habit-tracker")


def _headers() -> dict[str, str]:
    return {"X-Api-Key": API_KEY, "Content-Type": "application/json"}


async def _request(method: str, path: str, **kwargs: Any) -> Any:
    url = f"{API_BASE_URL}{path}"
    async with httpx.AsyncClient(timeout=10.0) as client:
        resp = await client.request(method, url, headers=_headers(), **kwargs)
        resp.raise_for_status()
        if resp.status_code == 204 or not resp.content:
            return {"ok": True}
        return resp.json()


# --- Tools ------------------------------------------------------------------

@mcp.tool()
async def list_habits(include_archived: bool = False) -> list[dict]:
    """List all habits. Set include_archived=True to include archived ones."""
    return await _request("GET", f"/api/habits?includeArchived={str(include_archived).lower()}")


@mcp.tool()
async def create_habit(
    name: str,
    frequency: str = "daily",
    category: str | None = None,
    custom_days: str | None = None,
    notes: str | None = None,
) -> dict:
    """Create a new habit. frequency must be 'daily', 'weekly', or 'custom'."""
    payload = {
        "name": name,
        "frequency": frequency,
        "category": category,
        "customDays": custom_days,
        "notes": notes,
    }
    return await _request("POST", "/api/habits", json=payload)


@mcp.tool()
async def update_habit(
    habit_id: int,
    name: str,
    frequency: str = "daily",
    category: str | None = None,
    custom_days: str | None = None,
    notes: str | None = None,
    is_archived: bool = False,
) -> dict:
    """Update an existing habit (all fields are replaced)."""
    payload = {
        "name": name,
        "frequency": frequency,
        "category": category,
        "customDays": custom_days,
        "notes": notes,
        "isArchived": is_archived,
    }
    return await _request("PUT", f"/api/habits/{habit_id}", json=payload)


@mcp.tool()
async def delete_habit(habit_id: int) -> dict:
    """Delete a habit and its logs."""
    return await _request("DELETE", f"/api/habits/{habit_id}")


@mcp.tool()
async def log_habit(habit_id: int, date: str, status: str = "done", note: str | None = None) -> dict:
    """Log a habit for a given date. status is 'done' or 'skipped'. date is YYYY-MM-DD."""
    payload = {"date": date, "status": status, "note": note}
    return await _request("POST", f"/api/habits/{habit_id}/logs", json=payload)


@mcp.tool()
async def habit_summary(habit_id: int) -> dict:
    """Get a summary (streak + totals) for a habit."""
    return await _request("GET", f"/api/habits/{habit_id}/summary")


# --- Resource ---------------------------------------------------------------

@mcp.resource("habits://all")
async def habits_resource() -> str:
    """All active habits, serialized as plain text for quick scanning."""
    habits = await _request("GET", "/api/habits")
    if not habits:
        return "No habits yet."
    lines = [f"- [{h['id']}] {h['name']} ({h['frequency']})" + (f" — {h['category']}" if h.get("category") else "")
             for h in habits]
    return "Habits:\n" + "\n".join(lines)


# --- Prompt -----------------------------------------------------------------

@mcp.prompt()
def daily_checkin(today: str) -> str:
    """Guide Claude through a daily habit check-in for the given date (YYYY-MM-DD)."""
    return (
        f"You are helping the user do their daily habit check-in for {today}.\n"
        "1. Call list_habits to see active habits.\n"
        "2. For each habit, ask the user whether they completed it, skipped it, or want to skip the question.\n"
        "3. For each answer, call log_habit with the appropriate status.\n"
        "4. At the end, call habit_summary for each habit and summarize streaks.\n"
        "Keep the conversation short, friendly, and one habit at a time."
    )


if __name__ == "__main__":
    mcp.run()
