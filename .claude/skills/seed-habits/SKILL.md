---
name: seed-habits
description: Seed the Habit Tracker with a small set of demo habits (reading, exercise, meditation, hydration) so the workshop has data to show. Use when the user asks to seed, preload, or populate demo habits.
---

# Seed Habits

Create four demo habits so the workshop has realistic data to work with.

All calls MUST go through the MCP tools exposed by the `habit-tracker` server.
Do **not** use `curl`, `Bash`, or any direct HTTP client. If the
`habit-tracker` MCP server is not connected, stop and tell the user — do not
fall back to shell commands.

## Steps

1. Call `list_habits` to see what already exists. Build a set of existing names.
2. For each habit below, if its name is **not** already in the set, call
   `create_habit` with the listed arguments. Skip any that already exist.
3. After all four are processed, call `list_habits` once more and report the
   final list (id + name) back to the user.

### Habits to seed

| name          | frequency | category    | custom_days     | notes                      |
|---------------|-----------|-------------|-----------------|----------------------------|
| Read 20 pages | daily     | learning    | —               | Non-fiction preferred      |
| Exercise      | custom    | health      | `Mon,Wed,Fri`   | 30 min                     |
| Meditate      | daily     | mindfulness | —               | 10 minutes, morning        |
| Drink water   | daily     | health      | —               | 2 liters target            |

Pass `custom_days` only for the `Exercise` habit; omit it for the others.
