# AI Assistant — natural language data entry

This module lets users say things like *"I ran 5 km in 30 min"* or *"remind me to drink water in 1 hour"* and the backend parses the message, decides which module it belongs to (study, run, sleep, food, reminder, activity), and saves it to the database.

## Two providers with automatic fallback

The backend tries providers in this order (configurable in `appsettings.json` → `Ai.PreferredProvider`):

1. **Ollama** (local, free, private) — `http://localhost:11434`
2. **Groq** (cloud, fast, free tier) — `https://api.groq.com`

If the preferred one is unreachable or fails, the router falls back to the other. If both fail, the request returns `503 No AI provider is available`.

## Setup — Ollama (local)

1. Install Ollama from <https://ollama.com/download/windows>. The installer runs Ollama as a Windows service on port 11434 — nothing else to configure.
2. Pull the model the backend expects:
   ```powershell
   ollama pull llama3.1:8b
   ```
   (~4.7 GB download. First pull takes a while.)
3. Verify:
   ```powershell
   ollama list                 # should show llama3.1:8b
   curl http://localhost:11434/api/tags   # should return JSON
   ```

To swap models later, change `Ai.Ollama.Model` in [appsettings.json](AIAssistant.API/appsettings.json#L21) and pull whichever model you choose (`qwen2.5:7b`, `llama3.2:3b`, etc.).

## Setup — Groq (cloud fallback)

1. **Revoke** the key you posted in chat — it's compromised. Create a fresh one at <https://console.groq.com/keys>.
2. Open [appsettings.Development.json](AIAssistant.API/appsettings.Development.json) and paste the new key:
   ```json
   "Ai": { "Groq": { "ApiKey": "gsk_yourNewKeyHere" } }
   ```
3. The file is **already gitignored** via [.gitignore](.gitignore#L13). Never paste a real key in `appsettings.json` (which IS committed).

For production deployment, prefer environment variables or `dotnet user-secrets` instead — both override the JSON file.

## How the dispatch works

`POST /api/assistant/chat` with body `{ "message": "I studied OOPs for 90 minutes" }`:

1. `AssistantService` builds a system prompt that lists every supported intent and its required fields.
2. The prompt + user message goes to the LLM via `IAiRouter` (Ollama first, Groq fallback).
3. The LLM returns strict JSON: `{ intent, data, reply }`.
4. `AssistantService` switches on `intent`, builds the corresponding DTO, and calls the matching module service (`StudyService.AddSessionAsync`, `HealthService.AddRunAsync`, etc.) — same code path as the manual forms.
5. Response includes the saved entity and which provider/model did the work.

## Supported intents

| Intent | Example user message | Module |
|---|---|---|
| `log_study` | "I studied OOPs for 90 minutes, focus 8" | StudyService |
| `log_run` | "Ran 5 km in 30 min, burned 380 cal" | HealthService |
| `log_sleep` | "Slept from 11pm to 7am" | HealthService |
| `log_food` | "Had a chicken biryani for lunch" | FoodService |
| `log_activity` | "Spent 2 hours on Instagram this morning" | ActivityService |
| `create_reminder` | "Remind me to drink water in 1 hour" | ReminderService |
| `query` | "How am I doing this week?" | (reply only, no save) |
| `unknown` | "What's the weather?" | (reply only) |

## Probe what's running

`GET /api/assistant/status` — anonymous endpoint, returns:

```json
{
  "activeProvider": "ollama",     // ollama | groq | none
  "ollamaAvailable": true,
  "groqConfigured": true
}
```

The Flutter assistant screen shows this as a colored dot at the top (green = Ollama, blue = Groq, red = none).

## Troubleshooting

- **`activeProvider: "none"`** — Ollama isn't running and Groq key isn't set. Start one or the other.
- **First Ollama request is slow (5-10s)** — model is loading into memory. Subsequent calls hit warm cache.
- **JSON parse failed** — the model returned text outside JSON. Usually means the model is too small. Try `qwen2.5:7b` or `llama3.1:8b`, not `phi3:mini` etc.
- **`502 Groq error: 401`** — Groq key is invalid or revoked. Generate a new one.
- **CORS from the Flutter web client** — already enabled in `Program.cs`. No action needed.
