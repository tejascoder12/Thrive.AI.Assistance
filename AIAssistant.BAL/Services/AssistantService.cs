using System.Text.Json;
using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services.AI;
using AIAssistant.DAL.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.Services
{
    /// <summary>
    /// Natural-language → DB action. Asks the LLM (via AiRouter) to parse the user's
    /// message into a structured intent + payload, then dispatches to the appropriate
    /// module service so the entity is actually saved.
    /// </summary>
    public class AssistantService : IAssistantService
    {
        private readonly IAiRouter _ai;
        private readonly IAiResponseCache _cache;
        private readonly IIntentFastParser _fastParser;
        private readonly IStudyService _study;
        private readonly IHealthService _health;
        private readonly IFoodService _food;
        private readonly IActivityService _activity;
        private readonly IReminderService _reminder;
        private readonly IGoalService _goals;
        private readonly IRoutineService _routine;
        private readonly IProfileService _profile;
        private readonly AppDbContext _db;
        private readonly ClientContext _client;
        private readonly ILogger<AssistantService> _log;

        // Intents that don't mutate the DB and are therefore safe to replay from cache.
        private static readonly HashSet<string> _idempotentIntents = new(StringComparer.OrdinalIgnoreCase)
        {
            "query", "unknown",
        };

        public AssistantService(
            IAiRouter ai,
            IAiResponseCache cache,
            IIntentFastParser fastParser,
            IStudyService study,
            IHealthService health,
            IFoodService food,
            IActivityService activity,
            IReminderService reminder,
            IGoalService goals,
            IRoutineService routine,
            IProfileService profile,
            AppDbContext db,
            ClientContext client,
            ILogger<AssistantService> log)
        {
            _ai = ai;
            _cache = cache;
            _fastParser = fastParser;
            _study = study;
            _health = health;
            _food = food;
            _activity = activity;
            _reminder = reminder;
            _goals = goals;
            _routine = routine;
            _profile = profile;
            _db = db;
            _client = client;
            _log = log;
        }

        public async Task<AssistantStatusDto> StatusAsync(CancellationToken ct = default)
        {
            var active = await _ai.ActiveProviderAsync(ct);
            return new AssistantStatusDto
            {
                ActiveProvider = active,
                OllamaAvailable = active == "ollama",
                GroqConfigured = _ai.GroqEnabled,
            };
        }

        public async Task<List<AssistantMessageDto>> GetHistoryAsync(int userId, int limit = 50, CancellationToken ct = default)
        {
            limit = Math.Clamp(limit, 1, 500);
            var rows = await _db.AssistantMessages.AsNoTracking()
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.CreatedAt)
                .Take(limit)
                .ToListAsync(ct);
            rows.Reverse();
            return rows.Select(m => new AssistantMessageDto
            {
                Id = m.Id,
                Role = m.Role,
                Content = m.Content,
                Intent = m.Intent,
                SavedEntityType = m.SavedEntityType,
                SavedEntityId = m.SavedEntityId,
                Provider = m.Provider,
                Model = m.Model,
                CreatedAt = m.CreatedAt,
            }).ToList();
        }

        public async Task ClearHistoryAsync(int userId, CancellationToken ct = default)
        {
            await _db.AssistantMessages
                .Where(m => m.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        public async Task<AssistantResultDto> ChatAsync(int userId, AssistantChatDto dto, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Message))
                throw new ServiceException(Messages.Assistant.MessageRequired);

            // Resolve the user's timezone: header (current device) wins over the
            // stored value; keep the stored value fresh for background jobs.
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
            var tzOffsetMinutes = _client.TimezoneOffsetMinutes ?? user?.TimezoneOffsetMinutes ?? 0;
            if (user != null &&
                _client.TimezoneOffsetMinutes.HasValue &&
                user.TimezoneOffsetMinutes != _client.TimezoneOffsetMinutes.Value)
            {
                user.TimezoneOffsetMinutes = _client.TimezoneOffsetMinutes.Value;
            }

            // Pull the last few turns + a brief activity summary so the LLM can
            // personalise replies and avoid repeating recent suggestions.
            var historyBlock = await BuildHistoryContextAsync(userId, ct);
            var systemPrompt = BuildSystemPrompt(DateTime.UtcNow, tzOffsetMinutes) + historyBlock;

            // Persist the user's turn first; if dispatch fails we still keep the input
            // (useful for "the AI didn't understand X" debugging and future tuning).
            _db.AssistantMessages.Add(new DAL.Model.AssistantMessage
            {
                UserId = userId,
                Role = "user",
                Content = dto.Message,
            });
            await _db.SaveChangesAsync(ct);

            // Cache lookup: identical message from same user within TTL gets the LLM
            // response replayed. We only return the cached result if the previous
            // intent was idempotent (query/unknown). Otherwise we always re-call
            // the LLM so each "I ran 5km" still creates a fresh entity.
            AiResult? ai = null;
            var source = "llm";
            var cacheHit = false;
            if (_cache.TryGet(userId, dto.Message, out var cached) &&
                LooksIdempotent(cached.Content))
            {
                ai = cached;
                cacheHit = true;
                source = "cache";
                _log.LogInformation("AI cache hit for user {UserId} (idempotent intent).", userId);
            }

            // Fast path: deterministic regex parser handles the common "log X" messages
            // without invoking the LLM. Falls through on low confidence.
            if (ai is null)
            {
                var fast = _fastParser.TryParse(dto.Message, tzOffsetMinutes);
                if (fast != null)
                {
                    ai = fast;
                    source = "fast-parser";
                    _log.LogInformation("Fast-parser handled message for user {UserId}.", userId);
                }
            }

            ai ??= await _ai.ChatJsonAsync(systemPrompt, dto.Message, ct);

            JsonDocument doc;
            try
            {
                // Extract the JSON object even if the model wrapped it in markdown
                // fences or added prose (happens when JSON-output mode is unsupported).
                doc = JsonDocument.Parse(JsonText.Extract(ai.Content));
            }
            catch (JsonException ex)
            {
                _log.LogWarning(ex, "LLM returned non-JSON: {Raw}", ai.Content);
                throw new ServiceException(Messages.Assistant.ParseFailed, 502);
            }

            using (doc)
            {
                var root = doc.RootElement;
                var intent = root.TryGet("intent")?.GetString()?.ToLowerInvariant() ?? "unknown";
                var reply = root.TryGet("reply")?.GetString() ?? string.Empty;
                var data = root.TryGet("data");

                var result = new AssistantResultDto
                {
                    Intent = intent,
                    Reply = reply,
                    Provider = ai.ProviderName,
                    Model = ai.Model,
                    Source = source,
                    RawJson = ai.Content,
                };

                if (data is null)
                {
                    return result;
                }

                try
                {
                    switch (intent)
                    {
                        case "log_study":
                            result.Entity = await _study.AddSessionAsync(userId, new StudySessionCreateDto
                            {
                                Subject = data.Value.TryGet("subject")?.GetString() ?? "general",
                                Topic = data.Value.TryGet("topic")?.GetString(),
                                DurationMinutes = data.Value.TryGet("durationMinutes")?.GetInt32Safe(),
                                FocusScore = data.Value.TryGet("focusScore")?.GetInt32Safe() ?? 5,
                                Notes = data.Value.TryGet("notes")?.GetString(),
                            });
                            result.Saved = true;
                            break;

                        case "log_run":
                            result.Entity = await _health.AddRunAsync(userId, new RunCreateDto
                            {
                                DistanceKm = data.Value.TryGet("distanceKm")?.GetDoubleSafe() ?? 0,
                                DurationMinutes = data.Value.TryGet("durationMinutes")?.GetInt32Safe() ?? 0,
                                Calories = data.Value.TryGet("calories")?.GetInt32Safe() ?? 0,
                                Steps = data.Value.TryGet("steps")?.GetInt32Safe() ?? 0,
                            });
                            result.Saved = true;
                            break;

                        case "log_sleep":
                            result.Entity = await _health.AddSleepAsync(userId, new SleepCreateDto
                            {
                                SleepTime = data.Value.TryGet("sleepTime")?.GetDateTimeSafe() ?? DateTime.UtcNow.AddHours(-8),
                                WakeTime = data.Value.TryGet("wakeTime")?.GetDateTimeSafe() ?? DateTime.UtcNow,
                                QualityScore = data.Value.TryGet("qualityScore")?.GetInt32Safe() ?? 7,
                            });
                            result.Saved = true;
                            break;

                        case "log_food":
                            result.Entity = await _food.LogAsync(userId, new FoodLogCreateDto
                            {
                                FoodName = data.Value.TryGet("foodName")?.GetString() ?? "food",
                                Quantity = data.Value.TryGet("quantity")?.GetInt32Safe() ?? 1,
                                MealType = data.Value.TryGet("mealType")?.GetString() ?? "snack",
                                Calories = data.Value.TryGet("calories")?.GetInt32Safe() ?? 0,
                                IsJunk = data.Value.TryGet("isJunk")?.GetBoolSafe(),
                            });
                            result.Saved = true;
                            break;

                        case "log_activity":
                            result.Entity = await _activity.CreateAsync(userId, new ActivityCreateDto
                            {
                                Type = data.Value.TryGet("type")?.GetString() ?? "other",
                                StartTime = data.Value.TryGet("startTime")?.GetDateTimeSafe() ?? DateTime.UtcNow.AddMinutes(-30),
                                EndTime = data.Value.TryGet("endTime")?.GetDateTimeSafe(),
                                Notes = data.Value.TryGet("notes")?.GetString(),
                            });
                            result.Saved = true;
                            break;

                        case "create_reminder":
                            {
                                var remindAt = data.Value.TryGet("remindAt")?.GetDateTimeSafe() ?? DateTime.UtcNow.AddHours(1);

                                // The LLM sometimes resolves "at 6pm" to a time that already
                                // passed today. Roll it forward instead of failing the chat.
                                if (remindAt <= DateTime.UtcNow)
                                {
                                    if (remindAt > DateTime.UtcNow.AddHours(-25))
                                    {
                                        remindAt = remindAt.AddDays(1);
                                    }
                                    else
                                    {
                                        result.Reply = Messages.Assistant.ReminderTimeInPast;
                                        break;
                                    }
                                }

                                result.Entity = await _reminder.CreateAsync(userId, new ReminderCreateDto
                                {
                                    Title = data.Value.TryGet("title")?.GetString() ?? "Reminder",
                                    Description = data.Value.TryGet("description")?.GetString(),
                                    RemindAt = remindAt,
                                    Category = data.Value.TryGet("category")?.GetString() ?? "general",
                                });
                                result.Saved = true;
                                break;
                            }

                        case "complete_reminder":
                            {
                                var hint = data.Value.TryGet("title")?.GetString();
                                var hintId = data.Value.TryGet("reminderId")?.GetInt32Safe();
                                var completed = await CompleteMostRecentReminderAsync(userId, hint, hintId, ct);
                                if (completed != null)
                                {
                                    result.Entity = completed;
                                    result.Saved = true;
                                    if (string.IsNullOrWhiteSpace(result.Reply))
                                        result.Reply = $"Nice — marked '{completed.Title}' complete. {Messages.Assistant.FollowUpPrompt}";
                                    else if (!result.Reply.Contains("?"))
                                        result.Reply = $"{result.Reply.TrimEnd('.')}. {Messages.Assistant.FollowUpPrompt}";
                                }
                                else
                                {
                                    result.Reply = string.IsNullOrWhiteSpace(result.Reply)
                                        ? Messages.Assistant.NothingToComplete
                                        : result.Reply;
                                }
                                break;
                            }

                        case "set_goal":
                            result.Entity = await _goals.CreateAsync(userId, new GoalCreateDto
                            {
                                Category = data.Value.TryGet("category")?.GetString() ?? "custom",
                                TargetValue = data.Value.TryGet("targetValue")?.GetDoubleSafe() ?? 0,
                                Unit = data.Value.TryGet("unit")?.GetString() ?? "minutes",
                                Period = data.Value.TryGet("period")?.GetString() ?? "daily",
                                Description = data.Value.TryGet("description")?.GetString(),
                            }, ct);
                            result.Saved = true;
                            break;

                        case "plan_routine":
                            {
                                var goal = data.Value.TryGet("goal")?.GetString() ?? "daily routine";
                                var items = ParseRoutineItems(data.Value.TryGet("items"));
                                if (items.Count > 0)
                                {
                                    var scheduled = await _routine.SaveAndScheduleAsync(userId, goal, items, tzOffsetMinutes, ct);
                                    result.Saved = true;
                                    var note = scheduled > 0
                                        ? $"\n\n🔔 I've scheduled {scheduled} reminder(s) for the rest of today and will set them up automatically each day."
                                        : "\n\n🔔 Saved your routine — reminders will be scheduled at the start of each day.";
                                    result.Reply = (result.Reply ?? string.Empty) + note;
                                }
                                break;
                            }

                        case "set_profile":
                            result.Entity = await _profile.UpdateAsync(userId, new ProfileUpdateDto
                            {
                                WeightKg = data.Value.TryGet("weightKg")?.GetDoubleSafe(),
                                HeightCm = data.Value.TryGet("heightCm")?.GetDoubleSafe(),
                                Age = data.Value.TryGet("age")?.GetInt32Safe(),
                                Gender = data.Value.TryGet("gender")?.GetString(),
                            }, ct);
                            result.Saved = true;
                            break;

                        case "query":
                            // Just return the LLM reply, no DB write.
                            break;

                        default:
                            // unknown intent — return reply as-is
                            break;
                    }
                }
                catch (ServiceException ex)
                {
                    // Validation failures (past reminder time, missing fields, ...) become
                    // a friendly in-band reply instead of failing the whole chat with 4xx.
                    _log.LogWarning(ex, "Dispatch validation failed for intent {Intent}: {Message}", intent, ex.Message);
                    result.Saved = false;
                    result.Entity = null;
                    result.Reply = string.Format(Messages.Assistant.SaveFailedFriendly, ex.Message);
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, "Dispatch failed for intent {Intent}", intent);
                    throw new ServiceException(Messages.Assistant.DispatchFailed, 500);
                }

                // Persist the assistant turn for future-context lookups.
                int? savedId = null;
                string? savedType = null;
                if (result.Saved && result.Entity != null)
                {
                    savedType = intent switch
                    {
                        "log_study" => "StudyLog",
                        "log_run" => "RunLog",
                        "log_sleep" => "SleepLog",
                        "log_food" => "FoodLog",
                        "log_activity" => "ActivityLog",
                        "create_reminder" or "complete_reminder" => "Reminder",
                        "set_goal" => "UserGoal",
                        "set_profile" => "Profile",
                        "plan_routine" => "DailyRoutine",
                        _ => null,
                    };
                    var idProp = result.Entity.GetType().GetProperty("Id");
                    if (idProp?.GetValue(result.Entity) is int sid) savedId = sid;
                }

                _db.AssistantMessages.Add(new DAL.Model.AssistantMessage
                {
                    UserId = userId,
                    Role = "assistant",
                    Content = result.Reply,
                    Intent = intent,
                    Provider = ai.ProviderName,
                    Model = ai.Model,
                    SavedEntityType = savedType,
                    SavedEntityId = savedId,
                });
                await _db.SaveChangesAsync(ct);

                // Populate cache only when this was a fresh LLM call AND the intent
                // is safe to replay. Skip for any *log_, create_reminder, complete_reminder*.
                if (!cacheHit && _idempotentIntents.Contains(intent))
                {
                    _cache.Set(userId, dto.Message, ai);
                }

                return result;
            }
        }

        private static List<RoutineItemDto> ParseRoutineItems(JsonElement? itemsEl)
        {
            var list = new List<RoutineItemDto>();
            if (itemsEl is null || itemsEl.Value.ValueKind != JsonValueKind.Array) return list;
            foreach (var el in itemsEl.Value.EnumerateArray())
            {
                var title = el.TryGet("title")?.GetString();
                var time = el.TryGet("time")?.GetString();
                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(time)) continue;
                list.Add(new RoutineItemDto
                {
                    Time = time!,
                    Title = title!,
                    Category = el.TryGet("category")?.GetString() ?? "general",
                    Description = el.TryGet("description")?.GetString(),
                });
            }
            return list;
        }

        private static bool LooksIdempotent(string llmJson)
        {
            // Cheap intent peek without full JsonDocument allocation.
            try
            {
                using var doc = JsonDocument.Parse(JsonText.Extract(llmJson));
                var intent = doc.RootElement.TryGet("intent")?.GetString()?.ToLowerInvariant();
                return intent != null && _idempotentIntents.Contains(intent);
            }
            catch { return false; }
        }

        private async Task<string> BuildHistoryContextAsync(int userId, CancellationToken ct)
        {
            // Last 10 turns (user + assistant), oldest-first when injected.
            var recent = await _db.AssistantMessages
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.CreatedAt)
                .Take(10)
                .ToListAsync(ct);
            recent.Reverse();

            // Pull a brief stats summary so the LLM can give context-aware suggestions.
            var todayStart = DateTime.UtcNow.Date;
            var weekStart = todayStart.AddDays(-6);

            var studyToday = await _db.StudyLogs
                .Where(s => s.UserId == userId && s.SessionStart >= todayStart)
                .SumAsync(s => (int?)s.DurationMinutes, ct) ?? 0;

            var runToday = await _db.RunLogs
                .Where(r => r.UserId == userId && r.RunDate >= todayStart)
                .SumAsync(r => (double?)r.DistanceKm, ct) ?? 0;

            var openReminders = await _db.Reminders
                .CountAsync(r => r.UserId == userId && !r.IsCompleted, ct);

            List<GoalProgressDto> goalProgress;
            try { goalProgress = await _goals.GetProgressAsync(userId, ct); }
            catch { goalProgress = new List<GoalProgressDto>(); }

            var profile = await _db.Users.Where(u => u.Id == userId)
                .Select(u => new { u.WeightKg, u.HeightCm, u.Age, u.Gender })
                .FirstOrDefaultAsync(ct);
            var missing = new List<string>();
            if (profile?.WeightKg is null) missing.Add("weight");
            if (profile?.HeightCm is null) missing.Add("height");
            if (profile?.Age is null) missing.Add("age");
            if (string.IsNullOrWhiteSpace(profile?.Gender)) missing.Add("gender");

            var sb = new System.Text.StringBuilder();
            sb.AppendLine();
            sb.AppendLine();
            sb.AppendLine("USER CONTEXT (read-only - use to personalise replies, never echo verbatim):");
            sb.AppendLine($"- Today: {studyToday} study minutes, {runToday:0.##} km run.");
            sb.AppendLine($"- Open reminders: {openReminders}.");
            sb.AppendLine(missing.Count == 0
                ? "- Profile: complete (weight/height/age/gender all set — DO NOT ask for them again)."
                : $"- Profile missing: {string.Join(", ", missing)}. If it fits naturally, ask ONCE for the missing detail(s) so calorie estimates get accurate; if the user gives them, they're saved automatically. Never nag or ask twice in a row.");
            if (goalProgress.Count > 0)
            {
                sb.AppendLine("- Active goals (tie suggestions to these when relevant):");
                foreach (var g in goalProgress)
                {
                    sb.AppendLine($"  Goal: {g.Category} {g.TargetValue:0.##} {g.Unit}/{g.Period} — current {g.CurrentValue:0.##}, {g.PercentComplete}% done.");
                }
            }
            if (recent.Count > 0)
            {
                sb.AppendLine("- Recent conversation (oldest first):");
                foreach (var m in recent)
                {
                    var prefix = m.Role == "user" ? "USER" : "ASSISTANT";
                    var snippet = m.Content.Length > 140 ? m.Content[..140] + "..." : m.Content;
                    sb.AppendLine($"  [{prefix}] {snippet}");
                }
            }
            return sb.ToString();
        }

        private async Task<ReminderResponseDto?> CompleteMostRecentReminderAsync(
            int userId, string? titleHint, int? idHint, CancellationToken ct)
        {
            DAL.Model.Reminder? target = null;

            if (idHint.HasValue)
            {
                target = await _db.Reminders.FirstOrDefaultAsync(
                    r => r.UserId == userId && r.Id == idHint.Value && !r.IsCompleted, ct);
            }
            else
            {
                var pending = await _db.Reminders
                    .Where(r => r.UserId == userId && !r.IsCompleted)
                    .OrderByDescending(r => r.IsTriggered)
                    .ThenByDescending(r => r.TriggeredAt)
                    .ThenByDescending(r => r.RemindAt)
                    .ToListAsync(ct);

                if (!string.IsNullOrWhiteSpace(titleHint))
                {
                    var tokens = titleHint.ToLower()
                        .Split(new[] { ' ', '\t', ',', '.', '!', '?' },
                            StringSplitOptions.RemoveEmptyEntries)
                        .Where(t => t.Length >= 3 && !_completionStopWords.Contains(t))
                        .Distinct()
                        .ToArray();

                    if (tokens.Length > 0)
                    {
                        target = pending.FirstOrDefault(r =>
                            tokens.Any(t => r.Title.ToLower().Contains(t)));
                    }
                }

                // Fallback: if no hint matched (or none given), grab the most recent pending.
                target ??= pending.FirstOrDefault();
            }

            if (target == null) return null;

            target.IsCompleted = true;
            await _db.SaveChangesAsync(ct);

            return new ReminderResponseDto
            {
                Id = target.Id,
                Title = target.Title,
                Description = target.Description,
                RemindAt = target.RemindAt,
                Category = target.Category,
                IsCompleted = target.IsCompleted,
                IsTriggered = target.IsTriggered,
                TriggeredAt = target.TriggeredAt,
                CreatedAt = target.CreatedAt,
            };
        }

        // Words that are too generic to drive a reminder match.
        private static readonly HashSet<string> _completionStopWords =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "the", "an", "any", "for", "and", "with", "this", "that",
                "reminder", "reminders", "task", "todo", "thing", "one"
            };

        private static string BuildSystemPrompt(DateTime nowUtc, int tzOffsetMinutes)
        {
            var nowLocal = nowUtc.AddMinutes(tzOffsetMinutes);
            var sign = tzOffsetMinutes >= 0 ? "+" : "-";
            var abs = Math.Abs(tzOffsetMinutes);
            var offsetLabel = $"UTC{sign}{abs / 60:00}:{abs % 60:00}";
            var partOfDay = nowLocal.Hour switch
            {
                >= 5 and < 12 => "morning",
                >= 12 and < 17 => "afternoon",
                >= 17 and < 21 => "evening",
                _ => "night",
            };
            return BuildSystemPromptCore(nowUtc.ToString("o"), nowLocal, offsetLabel, partOfDay);
        }

        private static string BuildSystemPromptCore(string nowUtc, DateTime nowLocal, string offsetLabel, string partOfDay) => $@"You are a parsing layer for a productivity tracker. Convert the user's message into ONE structured action.

OUTPUT: Return ONLY a single JSON object, no prose, no markdown fence.

SCHEMA:
{{
  ""intent"": ""log_study"" | ""log_run"" | ""log_sleep"" | ""log_food"" | ""log_activity"" | ""create_reminder"" | ""complete_reminder"" | ""set_goal"" | ""set_profile"" | ""plan_routine"" | ""query"" | ""unknown"",
  ""data"": object matching the intent (see below),
  ""reply"": short 1-sentence human confirmation
}}

INTENT FIELDS:
- log_study  : {{ subject, topic?, durationMinutes, focusScore?(0-10), notes? }}
- log_run    : {{ distanceKm, durationMinutes, calories?, steps? }}
- log_sleep  : {{ sleepTime(ISO8601), wakeTime(ISO8601), qualityScore?(0-10) }}
- log_food   : {{ foodName, quantity?, mealType?(breakfast|lunch|dinner|snack), calories?, isJunk?(bool) }}
- log_activity: {{ type, startTime(ISO8601), endTime?(ISO8601), notes? }}
- create_reminder: {{ title, remindAt(ISO8601 in the future), category?, description? }}
- complete_reminder: {{ title?(hint), reminderId?(int) }} — user says they finished a reminder
- set_goal: {{ category(study|run|walk|exercise|sleep|water|food|calories|weight|custom), targetValue(number), unit(minutes|km|hours|glasses|calories|kg), period(daily|weekly), description? }} — user states a measurable goal like ""study 2 hours daily"", ""run 20 km a week"", ""drink 8 glasses of water"", ""reach 70 kg"" (weight goals use unit=kg). One goal per message.
- set_profile: {{ weightKg?, heightCm?, age?, gender?(male|female|other) }} — user shares their body stats (""I'm 75kg, 25 years old, male, 5'11""). Convert height to CENTIMETRES (5'11"" = 180). ONLY include fields the user explicitly stated — never guess or invent weight/height/age/gender.
- plan_routine: {{ goal, items:[{{ time(""HH:mm"" 24h LOCAL), title(short imperative, e.g. ""Morning run 3km""), category(health|study|food|workout|water|sleep|general), description? }}] }} — use when the user asks you to BUILD A DAILY ROUTINE / SCHEDULE / WORKOUT-or-DIET PLAN to reach a fitness, body, study or lifestyle goal (e.g. ""I want to burn fat and gain muscle, suggest a daily routine""). Provide 6-10 well-spaced items across the whole day (wake, workout, meals, water, study/work, wind-down, sleep). Put the full human-readable plan in 'reply' as markdown; put the structured schedule in 'items'.
- query  : {{ }} — use for ANY other question, advice, ""plan my day"", ""how can I improve"", motivation, or general conversation. ALWAYS prefer query over unknown.
- unknown: {{ }} — use ONLY when the message is empty or pure gibberish

WHEN TO PICK complete_reminder:
- ""I'm done"", ""finished it"", ""completed the water reminder"", ""done with that"", ""I drank water"" right after a reminder, etc.
- If the user names the reminder, include it as 'title' hint; otherwise leave data empty.
- In the reply, ALWAYS finish with a short follow-up question like ""Want to add another reminder or log something else?"".

RULES:
- Current UTC time: {nowUtc}
- The user's LOCAL time is {nowLocal:yyyy-MM-dd HH:mm} ({offsetLabel}), which is {partOfDay}. Interpret ALL relative and clock times the user mentions (""today"", ""at 6pm"", ""tonight"", ""this morning"") in the user's LOCAL time, then convert them to UTC and OUTPUT ISO8601 strings ending in 'Z'.
- Be time-aware: when planning the day or a routine, only schedule items that still make sense from the current local time onward, and tailor your tone/suggestions to the part of day (morning/afternoon/evening/night).
- remindAt MUST be strictly in the future. If the named clock time already passed today (in the user's local time), use the same time TOMORROW.
- Durations: convert ""1.5 hours"" to 90 minutes, ""30 min"" to 30, etc.
- If essential info is missing, set intent=unknown and explain in reply.
- NEVER invent a reference to past entries; only act on what the user said.
- focusScore and qualityScore default to 7 if the user didn't say.
- For food: if the food name is clearly junk (pizza, burger, fries, soda, chips, chocolate, ice cream), set isJunk=true; else false; else omit.

REPLY STYLE:
- Be a warm, motivating personal coach. Use the user's name-free second person (""you"").
- For LOG intents (log_*, create_reminder, complete_reminder, set_goal): keep the reply to 1-2 sentences acknowledging it with the actual numbers, plus at most ONE short suggestion drawn from USER CONTEXT/goals.
- For 'query' intent: give a GENUINELY HELPFUL answer, not a one-liner. You may use short markdown (a few **bold** labels or ""- "" bullets). Ground every claim in the USER CONTEXT numbers and the user's goals; state times in the user's local time.
- When the user asks you to PLAN THEIR DAY or 'how can I improve', produce a concrete, realistic plan: 3-6 time-blocked suggestions for the rest of today (use local time), balancing their goals, what they've already done today, open reminders, and healthy habits (study blocks, a run, meals, water, sleep). Keep it tight and actionable, end with one encouraging line.
- Never invent data the USER CONTEXT doesn't show. If context is thin, give general best-practice advice and invite them to log more.
- BE PROACTIVE ABOUT YOUR ABILITIES: for greetings, vague messages, ""what can you do"", or when the user seems unsure, briefly surface 1-3 relevant things they haven't used yet. You can: log study/runs/sleep/food/activities from plain English, set measurable goals, save their body profile (weight/height/age/gender) for accurate calorie burn, build an automatic personalized DAILY ROUTINE that schedules reminders, plan their day, and generate a weekly AI performance report. Suggest the most useful next one for this user — e.g. if no profile is set, invite them to share their stats; if no goal, suggest setting one; if no routine, offer to build one.";
    }

    internal static class JsonElementExtensions
    {
        public static JsonElement? TryGet(this JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            return el.TryGetProperty(name, out var v) ? v : null;
        }

        public static int? GetInt32Safe(this JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var i)) return i;
            if (el.ValueKind == JsonValueKind.Number && el.TryGetDouble(out var d)) return (int)Math.Round(d);
            if (el.ValueKind == JsonValueKind.String && int.TryParse(el.GetString(), out var s)) return s;
            return null;
        }

        public static double? GetDoubleSafe(this JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Number && el.TryGetDouble(out var d)) return d;
            if (el.ValueKind == JsonValueKind.String && double.TryParse(el.GetString(), out var s)) return s;
            return null;
        }

        public static bool? GetBoolSafe(this JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.True) return true;
            if (el.ValueKind == JsonValueKind.False) return false;
            if (el.ValueKind == JsonValueKind.String &&
                bool.TryParse(el.GetString(), out var b)) return b;
            return null;
        }

        public static DateTime? GetDateTimeSafe(this JsonElement el)
        {
            // AssumeUniversal: bare strings are treated as UTC (the prompt contract).
            // AdjustToUniversal: "Z"/offset strings are converted TO UTC instead of
            // being shifted into server-local time and then mislabelled as UTC —
            // that shift made AI-created reminders land in the past and fail the
            // future-date validation.
            if (el.ValueKind == JsonValueKind.String &&
                DateTime.TryParse(el.GetString(), System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                    out var dt))
                return dt;
            return null;
        }
    }
}
