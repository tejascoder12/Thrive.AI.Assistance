using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AIAssistant.BAL.Services.Nutrition;

namespace AIAssistant.BAL.Services.AI
{
    public interface IIntentFastParser
    {
        /// <summary>
        /// Tries to extract a structured intent + payload from <paramref name="userMessage"/>
        /// without calling an LLM. Returns null when confidence is too low and the caller
        /// should fall through to the AI provider. <paramref name="tzOffsetMinutes"/> is the
        /// user's offset from UTC (east positive) used to resolve clock times like "at 6pm".
        /// </summary>
        AiResult? TryParse(string userMessage, int tzOffsetMinutes = 0);
    }

    /// <summary>
    /// Deterministic regex/keyword parser for the common, unambiguous "log X" messages.
    /// Covers the bulk of tracker-style inputs ("ran 10km", "slept 7 hours", "ate pizza")
    /// so the LLM is reserved for genuinely conversational / predictive queries.
    /// </summary>
    public class IntentFastParser : IIntentFastParser
    {
        private const string ProviderName = "fast-parser";
        private const string ModelName = "rule-v1";

        private static readonly RegexOptions Opts =
            RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant;

        // Question / reasoning markers — if any appear, defer to the LLM.
        // Includes goal/intent phrasing so "my goal is to study 2h" becomes a
        // set_goal handled by the LLM rather than a study log.
        private static readonly Regex QuestionMarkers = new(
            @"(\?|\bwhat\b|\bwhy\b|\bhow\b|\bwhen\b|\bwhere\b|\bwhich\b|\bshould i\b|\bcan i\b|\bcould\b|\bwould\b|\bpredict\b|\bsuggest\b|\brecommend\b|\badvice\b|\bplan\b|\banalyse\b|\banalyze\b|\bexplain\b|\bcompare\b|\btips?\b|\bgoal\b|\btarget\b|\bi want to\b|\bi wanna\b|\baim to\b|\bplanning to\b)",
            Opts);

        // ── log_run ────────────────────────────────────────────────────────────
        // "ran 10km", "ran 5.5 km in 30 min", "did a 3 km run"
        // Note: longest alternative first so e.g. "meters" isn't truncated to "m".
        private static readonly Regex RunRegex = new(
            @"\b(?:ran|run|jogged|jog)\b[^0-9]*(?<dist>\d+(?:\.\d+)?)\s*(?<unit>kilometers|kilometres|kilometer|kilometre|km|miles|mile|mi|meters|metres|meter|metre|m)\b" +
            @"(?:[^0-9]*?(?<dur>\d+(?:\.\d+)?)\s*(?<durunit>minutes|minute|mins|min|hours|hour|hrs|hr)\b)?",
            Opts);

        // ── log_sleep ──────────────────────────────────────────────────────────
        // "slept 7 hours", "got 6.5 hrs sleep", "slept for 8h"
        private static readonly Regex SleepRegex = new(
            @"\b(?:slept|sleep|got)\b[^0-9]*(?<hours>\d+(?:\.\d+)?)\s*(?<unit>hours|hour|hrs|hr|h)\b",
            Opts);

        // ── log_study ──────────────────────────────────────────────────────────
        // "studied 2 hours of math", "studied physics for 90 min", "studied 45 min"
        // subj1 is GREEDY so multi-word subjects (and a trailing "for"/"about",
        // which post-processing strips) are captured fully — a lazy match here
        // truncated "math for 90 min" to "ma".
        private static readonly Regex StudyRegex = new(
            @"\b(?:studied|study|revised|revise|learned|learnt)\b" +
            @"(?:\s+(?<subj1>[a-z][a-z +\-]{1,30}))?" +
            @"(?:\s+(?:for|about))?" +
            @"[^0-9]*(?<dur>\d+(?:\.\d+)?)\s*(?<unit>minutes|minute|mins|min|hours|hour|hrs|hr)\b" +
            @"(?:\s+of\s+(?<subj2>[a-z][a-z +\-]{1,30}))?",
            Opts);

        // Optional "focus 8" / "focus score 7/10" appended to a study log.
        private static readonly Regex FocusRegex = new(
            @"\bfocus(?:\s+score)?\s*(?:was\s*)?(?<score>\d{1,2})\b",
            Opts);

        // ── log_food ───────────────────────────────────────────────────────────
        // "ate pizza", "had a burger", "ate 2 slices of pizza"
        private static readonly Regex FoodRegex = new(
            @"\b(?:ate|eaten|had|ordered)\b\s+(?:a |an |some |the )?(?:(?<qty>\d+)\s+(?:slices?\s+of\s+|pieces?\s+of\s+|servings?\s+of\s+)?)?(?<food>[a-z][a-z \-]{1,40})",
            Opts);

        // Sourced from NutritionCatalog so adding a new food in one place makes the
        // fast parser recognise it too.
        private static readonly HashSet<string> KnownFoods =
            new(NutritionCatalog.AllKeys, StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> JunkFoods =
            new(NutritionCatalog.JunkKeys, StringComparer.OrdinalIgnoreCase);

        // ── create_reminder ────────────────────────────────────────────────────
        // "remind me to drink water in 2 hours", "remind me to call mom at 6pm"
        private static readonly Regex ReminderInRegex = new(
            @"\bremind me to\s+(?<title>.+?)\s+in\s+(?<n>\d+(?:\.\d+)?)\s*(?<unit>minutes|minute|mins|min|hours|hour|hrs|hr|days|day)\b",
            Opts);

        private static readonly Regex ReminderAtRegex = new(
            @"\bremind me to\s+(?<title>.+?)\s+at\s+(?<time>\d{1,2}(?::\d{2})?\s*(?:am|pm)?)\b",
            Opts);

        // ── complete_reminder ──────────────────────────────────────────────────
        // "done with water", "finished the math reminder", "completed it"
        private static readonly Regex CompleteRegex = new(
            @"\b(?:done|finished|completed|complete)\b(?:\s+(?:with|the)\s+(?<hint>.+))?",
            Opts);

        public AiResult? TryParse(string userMessage, int tzOffsetMinutes = 0)
        {
            if (string.IsNullOrWhiteSpace(userMessage)) return null;

            var msg = userMessage.Trim();

            // Anything that smells like a question/reasoning → let the LLM handle it.
            if (QuestionMarkers.IsMatch(msg)) return null;

            // Order matters: reminders before "complete" so "remind me to finish X" isn't
            // mis-matched as complete_reminder.
            if (TryParseReminder(msg, tzOffsetMinutes, out var reminderJson)) return Wrap(reminderJson);
            if (TryParseComplete(msg, out var completeJson)) return Wrap(completeJson);
            if (TryParseRun(msg, out var runJson)) return Wrap(runJson);
            if (TryParseSleep(msg, out var sleepJson)) return Wrap(sleepJson);
            if (TryParseStudy(msg, out var studyJson)) return Wrap(studyJson);
            if (TryParseFood(msg, out var foodJson)) return Wrap(foodJson);

            return null;
        }

        private static AiResult Wrap(string json) => new()
        {
            Content = json,
            ProviderName = ProviderName,
            Model = ModelName,
        };

        private static bool TryParseRun(string msg, out string json)
        {
            json = string.Empty;
            var m = RunRegex.Match(msg);
            if (!m.Success) return false;

            var distance = ParseDouble(m.Groups["dist"].Value);
            var unit = m.Groups["unit"].Value.ToLowerInvariant();
            var km = unit switch
            {
                "m" or "meter" or "meters" or "metre" or "metres" => distance / 1000.0,
                "mi" or "mile" or "miles" => distance * 1.60934,
                _ => distance,
            };

            int? durationMin = null;
            if (m.Groups["dur"].Success)
            {
                var d = ParseDouble(m.Groups["dur"].Value);
                var du = m.Groups["durunit"].Value.ToLowerInvariant();
                durationMin = du.StartsWith("h") ? (int)Math.Round(d * 60) : (int)Math.Round(d);
            }

            var data = new Dictionary<string, object?>
            {
                ["distanceKm"] = Math.Round(km, 3),
            };
            if (durationMin is int dm) data["durationMinutes"] = dm;

            json = BuildJson("log_run", data, $"Logged a {km:0.##} km run.");
            return true;
        }

        private static bool TryParseSleep(string msg, out string json)
        {
            json = string.Empty;
            var m = SleepRegex.Match(msg);
            if (!m.Success) return false;

            var hours = ParseDouble(m.Groups["hours"].Value);
            if (hours <= 0 || hours > 24) return false;

            var wake = DateTime.UtcNow;
            var sleep = wake.AddHours(-hours);

            var data = new Dictionary<string, object?>
            {
                ["sleepTime"] = sleep.ToString("o", CultureInfo.InvariantCulture),
                ["wakeTime"] = wake.ToString("o", CultureInfo.InvariantCulture),
            };
            json = BuildJson("log_sleep", data, $"Logged {hours:0.##} hours of sleep.");
            return true;
        }

        private static bool TryParseStudy(string msg, out string json)
        {
            json = string.Empty;
            var m = StudyRegex.Match(msg);
            if (!m.Success) return false;

            var dur = ParseDouble(m.Groups["dur"].Value);
            var unit = m.Groups["unit"].Value.ToLowerInvariant();
            var minutes = unit.StartsWith("h") ? (int)Math.Round(dur * 60) : (int)Math.Round(dur);
            if (minutes <= 0 || minutes > 24 * 60) return false;

            var subject = (m.Groups["subj2"].Success ? m.Groups["subj2"].Value
                          : m.Groups["subj1"].Success ? m.Groups["subj1"].Value
                          : "general").Trim().ToLowerInvariant();

            // Strip filler words that crept into the subject capture.
            subject = Regex.Replace(subject, @"\b(for|about|today|just|some)\b", "").Trim();
            if (string.IsNullOrWhiteSpace(subject)) subject = "general";

            var data = new Dictionary<string, object?>
            {
                ["subject"] = subject,
                ["durationMinutes"] = minutes,
            };
            var focus = FocusRegex.Match(msg);
            if (focus.Success && int.TryParse(focus.Groups["score"].Value, out var fs) && fs >= 0 && fs <= 10)
                data["focusScore"] = fs;

            json = BuildJson("log_study", data, $"Logged {minutes} min of {subject}.");
            return true;
        }

        private static bool TryParseFood(string msg, out string json)
        {
            json = string.Empty;
            var m = FoodRegex.Match(msg);
            if (!m.Success) return false;

            var food = m.Groups["food"].Value.Trim().ToLowerInvariant();
            // Trim trailing filler ("for lunch", "today", etc.).
            food = Regex.Replace(food, @"\b(for breakfast|for lunch|for dinner|today|yesterday|just now)\b.*$", "")
                        .Trim();
            if (string.IsNullOrWhiteSpace(food)) return false;

            // Only commit if we recognise the food — otherwise let the LLM judge.
            var firstWord = food.Split(' ')[0];
            if (!KnownFoods.Contains(food) && !KnownFoods.Contains(firstWord)) return false;

            var qty = m.Groups["qty"].Success && int.TryParse(m.Groups["qty"].Value, out var q) ? q : 1;
            var isJunk = JunkFoods.Contains(food) || JunkFoods.Contains(firstWord);

            var mealType = msg.ToLowerInvariant() switch
            {
                var s when s.Contains("breakfast") => "breakfast",
                var s when s.Contains("lunch") => "lunch",
                var s when s.Contains("dinner") => "dinner",
                _ => "snack",
            };

            var data = new Dictionary<string, object?>
            {
                ["foodName"] = food,
                ["quantity"] = qty,
                ["mealType"] = mealType,
                ["isJunk"] = isJunk,
            };
            json = BuildJson("log_food", data, $"Logged {qty} × {food}.");
            return true;
        }

        private static bool TryParseReminder(string msg, int tzOffsetMinutes, out string json)
        {
            json = string.Empty;

            var m = ReminderInRegex.Match(msg);
            if (m.Success)
            {
                var n = ParseDouble(m.Groups["n"].Value);
                var unit = m.Groups["unit"].Value.ToLowerInvariant();
                var remindAt = unit.StartsWith("d") ? DateTime.UtcNow.AddDays(n)
                             : unit.StartsWith("h") ? DateTime.UtcNow.AddHours(n)
                             : DateTime.UtcNow.AddMinutes(n);

                var title = m.Groups["title"].Value.Trim();
                var data = new Dictionary<string, object?>
                {
                    ["title"] = title,
                    ["remindAt"] = remindAt.ToString("o", CultureInfo.InvariantCulture),
                    ["category"] = "general",
                };
                json = BuildJson("create_reminder", data, $"Reminder set: \"{title}\".");
                return true;
            }

            m = ReminderAtRegex.Match(msg);
            if (m.Success && TryResolveClockTime(m.Groups["time"].Value, tzOffsetMinutes, out var remindAtUtc))
            {
                var title = m.Groups["title"].Value.Trim();
                var data = new Dictionary<string, object?>
                {
                    ["title"] = title,
                    ["remindAt"] = remindAtUtc.ToString("o", CultureInfo.InvariantCulture),
                    ["category"] = "general",
                };
                json = BuildJson("create_reminder", data, $"Reminder set: \"{title}\".");
                return true;
            }

            return false;
        }

        private static bool TryParseComplete(string msg, out string json)
        {
            json = string.Empty;
            // Don't catch "I'm done eating pizza" etc. — require the message to start
            // with the completion verb so we only match short confirmations.
            if (!Regex.IsMatch(msg, @"^\s*(?:i'?m\s+)?(?:done|finished|completed|complete)\b", Opts))
                return false;

            var m = CompleteRegex.Match(msg);
            if (!m.Success) return false;

            var data = new Dictionary<string, object?>();
            if (m.Groups["hint"].Success)
            {
                var hint = m.Groups["hint"].Value.Trim().TrimEnd('.', '!', '?');
                if (!string.IsNullOrWhiteSpace(hint)) data["title"] = hint;
            }
            json = BuildJson("complete_reminder", data, "Marked it complete.");
            return true;
        }

        private static bool TryResolveClockTime(string raw, int tzOffsetMinutes, out DateTime utc)
        {
            utc = default;
            var s = raw.Trim().ToLowerInvariant().Replace(" ", "");
            var pm = s.EndsWith("pm");
            var am = s.EndsWith("am");
            if (pm || am) s = s[..^2];

            int hour, minute = 0;
            var parts = s.Split(':');
            if (!int.TryParse(parts[0], out hour)) return false;
            if (parts.Length > 1 && !int.TryParse(parts[1], out minute)) return false;
            if (hour < 0 || hour > 23 || minute < 0 || minute > 59) return false;

            if (pm && hour < 12) hour += 12;
            if (am && hour == 12) hour = 0;

            // "at 6pm" means 6pm on the user's clock, not UTC: resolve in user-local
            // time, roll to tomorrow if already passed, then convert back to UTC.
            var nowLocal = DateTime.UtcNow.AddMinutes(tzOffsetMinutes);
            var candidateLocal = nowLocal.Date.AddHours(hour).AddMinutes(minute);
            if (candidateLocal <= nowLocal) candidateLocal = candidateLocal.AddDays(1);
            utc = DateTime.SpecifyKind(candidateLocal.AddMinutes(-tzOffsetMinutes), DateTimeKind.Utc);
            return true;
        }

        private static double ParseDouble(string s) =>
            double.Parse(s, CultureInfo.InvariantCulture);

        private static string BuildJson(string intent, Dictionary<string, object?> data, string reply)
        {
            var payload = new Dictionary<string, object?>
            {
                ["intent"] = intent,
                ["data"] = data,
                ["reply"] = reply,
            };
            return JsonSerializer.Serialize(payload);
        }
    }
}
