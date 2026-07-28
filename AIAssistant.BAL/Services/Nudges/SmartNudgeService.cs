using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.Services.Nudges
{
    /// <summary>
    /// Evaluates each user against the nudge rules and fires whichever ones
    /// pass — subject to anti-noise gates (quiet hours, daily cap, dismiss-streak
    /// mute, no double-nag in same window). Push goes through the existing
    /// INotificationService so the FCM/local-notification machinery is reused.
    /// Fixed-clock rules run in the user's local timezone; copy is personalised
    /// by the LLM when available (canned fallback otherwise).
    /// </summary>
    public class SmartNudgeService
    {
        // Hard cap so a user can never receive more than this many smart nudges
        // per day even if every rule fires. (5 leaves room for water nudges
        // without starving the behaviour-based ones.)
        private const int MaxNudgesPerUserPerDay = 5;

        // Once a nudge is sent we won't resend the same kind for this window,
        // unless the candidate declares its own cooldown.
        private static readonly TimeSpan DefaultKindCooldown = TimeSpan.FromHours(6);

        // After this many consecutive dismisses we silence the kind for 7 days.
        private const int DismissesToMute = 3;
        private static readonly TimeSpan MuteDuration = TimeSpan.FromDays(7);

        // Fixed-time rules, in the USER'S LOCAL clock.
        private const int LunchHourLocal = 13;       // 1pm
        private const int DinnerStartHourLocal = 20; // 8pm — start nudging
        private const int DinnerEndHourLocal = 22;   // 10pm — last call
        private const int WaterStartHourLocal = 9;   // hydration window 9am–9pm
        private const int WaterEndHourLocal = 21;
        private const int RunAccountabilityHourLocal = 19; // evening "have you run?"

        private readonly AppDbContext _db;
        private readonly INotificationService _notifications;
        private readonly UserBehaviorAnalyzer _analyzer;
        private readonly INudgeCopywriter _copywriter;
        private readonly ILogger<SmartNudgeService> _log;

        public SmartNudgeService(
            AppDbContext db,
            INotificationService notifications,
            UserBehaviorAnalyzer analyzer,
            INudgeCopywriter copywriter,
            ILogger<SmartNudgeService> log)
        {
            _db = db;
            _notifications = notifications;
            _analyzer = analyzer;
            _copywriter = copywriter;
            _log = log;
        }

        /// <summary>Runs all rules for one user, sends 0+ nudges, returns how many fired.</summary>
        public async Task<int> EvaluateUserAsync(int userId, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var offset = await _db.Users.Where(u => u.Id == userId)
                .Select(u => (int?)u.TimezoneOffsetMinutes)
                .FirstOrDefaultAsync(ct) ?? 0;
            var localNow = now.AddMinutes(offset);

            var behavior = await _analyzer.AnalyzeAsync(userId, ct);

            // Skip everything during quiet hours — only exception is sleep_early
            // which is supposed to fire *before* bedtime, never inside the window.
            // (Behaviour hours are derived from UTC timestamps, so compare in UTC.)
            var quiet = UserBehaviorAnalyzer.IsQuietHour(behavior, now);

            var ledgers = await _db.NudgeLedgers
                .Where(l => l.UserId == userId)
                .ToListAsync(ct);

            // Daily cap.
            var todayUtc = now.Date;
            var sentToday = ledgers.Count(l => l.LastSentAt.HasValue && l.LastSentAt.Value.Date == todayUtc);
            if (sentToday >= MaxNudgesPerUserPerDay) return 0;

            var fired = 0;

            // Iterate candidate nudges in priority order — most-likely-actionable first.
            var candidates = new List<NudgeCandidate>();
            await TryAddRunNudge(userId, now, behavior, candidates, ct);
            await TryAddRunAccountabilityNudge(userId, now, localNow, candidates, ct);
            await TryAddStudyNudge(userId, now, behavior, candidates, ct);
            await TryAddWeeklyLagNudge(userId, now, localNow, offset, candidates, ct);
            await TryAddLunchNudge(userId, now, localNow, candidates, ct);
            await TryAddDinnerNudge(userId, now, localNow, candidates, ct);
            TryAddSleepEarlyNudge(userId, now, behavior, candidates);
            await TryAddWaterNudge(userId, now, localNow, candidates, ct);

            foreach (var candidate in candidates)
            {
                if (sentToday + fired >= MaxNudgesPerUserPerDay) break;
                if (quiet && candidate.Kind != "sleep_early") continue;

                var ledger = ledgers.FirstOrDefault(l => l.Kind == candidate.Kind);
                if (ledger != null)
                {
                    var cooldown = candidate.Cooldown ?? DefaultKindCooldown;
                    if (ledger.MutedUntil.HasValue && ledger.MutedUntil.Value > now) continue;
                    if (ledger.LastSentAt.HasValue && now - ledger.LastSentAt.Value < cooldown) continue;
                }

                await SendNudgeAsync(candidate, ct);

                if (ledger == null)
                {
                    _db.NudgeLedgers.Add(new NudgeLedger
                    {
                        UserId = userId,
                        Kind = candidate.Kind,
                        LastSentAt = now,
                    });
                }
                else
                {
                    ledger.LastSentAt = now;
                }

                fired++;
            }

            if (fired > 0) await _db.SaveChangesAsync(ct);
            return fired;
        }

        /// <summary>
        /// Records a user response to a previously-sent nudge. Used to drive the
        /// "back off after 3 dismisses" rule. <paramref name="response"/> is
        /// either "dismissed" or "tapped" (any non-dismiss resets the streak).
        /// </summary>
        public async Task RecordResponseAsync(int userId, string nudgeKind, string response, CancellationToken ct = default)
        {
            var ledger = await _db.NudgeLedgers
                .FirstOrDefaultAsync(l => l.UserId == userId && l.Kind == nudgeKind, ct);
            if (ledger == null) return;

            if (response == "dismissed")
            {
                ledger.ConsecutiveDismisses++;
                if (ledger.ConsecutiveDismisses >= DismissesToMute)
                {
                    ledger.MutedUntil = DateTime.UtcNow.Add(MuteDuration);
                    ledger.ConsecutiveDismisses = 0;
                }
            }
            else
            {
                ledger.ConsecutiveDismisses = 0;
                ledger.MutedUntil = null;
            }
            await _db.SaveChangesAsync(ct);
        }

        // ── Rule 1: run nudge ────────────────────────────────────────────────
        // Fires within ±30 min of the user's peak run hour, only if they haven't
        // run today AND we have a week of pattern data.
        private async Task TryAddRunNudge(int userId, DateTime now, UserBehavior b, List<NudgeCandidate> list, CancellationToken ct)
        {
            if (!b.HasSufficientRunData) return; // cold-start: no nag yet
            if (!b.PeakRunHourUtc.HasValue) return;
            if (!IsWithinHourWindow(now.Hour, b.PeakRunHourUtc.Value, 1)) return;

            var dayStart = now.Date;
            var ranToday = await _db.RunLogs.AnyAsync(
                r => r.UserId == userId && r.RunDate >= dayStart, ct);
            if (ranToday) return;

            list.Add(new NudgeCandidate(
                userId, "run",
                "Haven't run today?",
                $"Your usual time is around {FormatHour(b.PeakRunHourUtc.Value)}. Quick 3–5 km?",
                PrefillText: "I ran ___ km in ___ minutes today",
                ActionLabel: "Log my run",
                Context: $"User usually runs around {FormatHour(b.PeakRunHourUtc.Value)} UTC; no run logged today; {b.RunCountInWindow} runs in last 3 weeks."));
        }

        // ── Rule 1b: evening run accountability ─────────────────────────────
        // Same "run" kind as Rule 1, so the cooldown naturally dedups them.
        // Fires at 7pm local for users who run regularly but skipped today.
        private async Task TryAddRunAccountabilityNudge(int userId, DateTime now, DateTime localNow, List<NudgeCandidate> list, CancellationToken ct)
        {
            if (localNow.Hour != RunAccountabilityHourLocal) return;

            var recentRunCutoff = now.AddDays(-14);
            var hasRecentRuns = await _db.RunLogs.AnyAsync(
                r => r.UserId == userId && r.RunDate >= recentRunCutoff, ct);
            if (!hasRecentRuns) return;

            var dayStart = now.Date;
            var ranToday = await _db.RunLogs.AnyAsync(
                r => r.UserId == userId && r.RunDate >= dayStart, ct);
            if (ranToday) return;

            list.Add(new NudgeCandidate(
                userId, "run",
                "Have you run today?",
                "Haven't seen a run logged yet — even 2 km counts. Did you get one in?",
                PrefillText: "I ran ___ km in ___ minutes today",
                ActionLabel: "Log my run",
                Context: "Evening check: user runs regularly (last 14 days) but no run logged today."));
        }

        // ── Rule 2: study nudge ──────────────────────────────────────────────
        // Fires near user's peak study hour, only if no study logged today and
        // we have enough study history to know their pattern. Falls back to a
        // 7pm default if user has SOME history but no clear peak.
        private async Task TryAddStudyNudge(int userId, DateTime now, UserBehavior b, List<NudgeCandidate> list, CancellationToken ct)
        {
            int targetHour = b.PeakStudyHourUtc ?? UserBehaviorAnalyzer.DefaultStudyHour;
            if (!IsWithinHourWindow(now.Hour, targetHour, 1)) return;

            var dayStart = now.Date;
            var studiedToday = await _db.StudyLogs.AnyAsync(
                s => s.UserId == userId && s.SessionStart >= dayStart, ct);
            if (studiedToday) return;

            var hourLabel = FormatHour(targetHour);
            list.Add(new NudgeCandidate(
                userId, "study",
                "Study time?",
                b.HasSufficientStudyData
                    ? $"You usually study around {hourLabel}. A 25-min focused block?"
                    : "How about a quick 25-min focused study block?",
                PrefillText: "I studied ___ for ___ minutes",
                ActionLabel: "Log my session",
                Context: $"No study logged today; {b.StudyCountInWindow} sessions in last 3 weeks."));
        }

        // ── Rule 2b: weekly-lag accountability ───────────────────────────────
        // Wed–Sat evening: compares Monday→now study+run volume against the same
        // span last week and nags (gently) when the user is at <60%.
        private async Task TryAddWeeklyLagNudge(int userId, DateTime now, DateTime localNow, int offset, List<NudgeCandidate> list, CancellationToken ct)
        {
            if (localNow.Hour < 18 || localNow.Hour > 20) return;
            if (localNow.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Tuesday or DayOfWeek.Sunday) return;

            // Monday 00:00 local, expressed in UTC.
            var daysSinceMonday = ((int)localNow.DayOfWeek + 6) % 7;
            var weekStartUtc = localNow.Date.AddDays(-daysSinceMonday).AddMinutes(-offset);
            var prevWeekStartUtc = weekStartUtc.AddDays(-7);
            var prevWeekSameSpanEnd = now.AddDays(-7);

            var thisStudy = await _db.StudyLogs
                .Where(s => s.UserId == userId && s.SessionStart >= weekStartUtc && s.SessionStart <= now)
                .SumAsync(s => (int?)s.DurationMinutes, ct) ?? 0;
            var lastStudy = await _db.StudyLogs
                .Where(s => s.UserId == userId && s.SessionStart >= prevWeekStartUtc && s.SessionStart <= prevWeekSameSpanEnd)
                .SumAsync(s => (int?)s.DurationMinutes, ct) ?? 0;

            var thisRunKm = await _db.RunLogs
                .Where(r => r.UserId == userId && r.RunDate >= weekStartUtc && r.RunDate <= now)
                .SumAsync(r => (double?)r.DistanceKm, ct) ?? 0;
            var lastRunKm = await _db.RunLogs
                .Where(r => r.UserId == userId && r.RunDate >= prevWeekStartUtc && r.RunDate <= prevWeekSameSpanEnd)
                .SumAsync(r => (double?)r.DistanceKm, ct) ?? 0;

            // Only meaningful when last week had real volume by this point.
            var lastWeekMeaningful = lastStudy >= 120 || lastRunKm >= 5;
            if (!lastWeekMeaningful) return;

            var studyRatio = lastStudy > 0 ? (double)thisStudy / lastStudy : 1;
            var runRatio = lastRunKm > 0 ? thisRunKm / lastRunKm : 1;
            if (studyRatio >= 0.6 && runRatio >= 0.6) return;

            var lagging = studyRatio < runRatio
                ? $"{thisStudy} study min vs {lastStudy} by this time last week"
                : $"{thisRunKm:0.#} km vs {lastRunKm:0.#} km by this time last week";

            list.Add(new NudgeCandidate(
                userId, "weekly_lag",
                "This week is lagging a bit",
                $"You're at {lagging}. A small session tonight closes the gap.",
                PrefillText: "I studied ___ for ___ minutes",
                ActionLabel: "Log something",
                Cooldown: TimeSpan.FromHours(48),
                Context: $"Week-over-week: study {thisStudy}/{lastStudy} min, run {thisRunKm:0.#}/{lastRunKm:0.#} km."));
        }

        // ── Rule 3: lunch nudge ──────────────────────────────────────────────
        // 1pm LOCAL. Only fires if no lunch food logged (11am–3pm local window).
        private async Task TryAddLunchNudge(int userId, DateTime now, DateTime localNow, List<NudgeCandidate> list, CancellationToken ct)
        {
            if (localNow.Hour != LunchHourLocal) return;

            var offsetTicks = (localNow - now).Ticks;
            var localDayStartUtc = localNow.Date.AddTicks(-offsetTicks);
            var hasLunch = await _db.FoodLogs.AnyAsync(
                f => f.UserId == userId
                  && f.LoggedAt >= localDayStartUtc.AddHours(11)
                  && f.LoggedAt < localDayStartUtc.AddHours(15), ct);
            if (hasLunch) return;

            list.Add(new NudgeCandidate(
                userId, "lunch",
                "Lunch time!",
                "What are you eating? Log it so calorie tracking stays accurate.",
                PrefillText: "I had ___ for lunch",
                ActionLabel: "Log lunch",
                Context: "No lunch food logged between 11am and 3pm local."));
        }

        // ── Rule 4: dinner nudge ─────────────────────────────────────────────
        // Window 8–10pm LOCAL. Fires once per evening if no dinner-window food logged.
        private async Task TryAddDinnerNudge(int userId, DateTime now, DateTime localNow, List<NudgeCandidate> list, CancellationToken ct)
        {
            if (localNow.Hour < DinnerStartHourLocal || localNow.Hour > DinnerEndHourLocal) return;

            var offsetTicks = (localNow - now).Ticks;
            var localDayStartUtc = localNow.Date.AddTicks(-offsetTicks);
            var hasDinner = await _db.FoodLogs.AnyAsync(
                f => f.UserId == userId
                  && f.LoggedAt >= localDayStartUtc.AddHours(DinnerStartHourLocal - 1)
                  && f.LoggedAt < localDayStartUtc.AddHours(DinnerEndHourLocal + 1), ct);
            if (hasDinner) return;

            list.Add(new NudgeCandidate(
                userId, "dinner",
                "Logged dinner yet?",
                "What did you have? Quick log keeps your daily net calories honest.",
                PrefillText: "I had ___ for dinner",
                ActionLabel: "Log dinner",
                Context: "No dinner food logged in the 7–11pm local window."));
        }

        // ── Rule 5: sleep-early nudge ────────────────────────────────────────
        // Fires 60-90 min before user's typical bedtime IF their last-3-day
        // sleep average is below 7h. Skipped if no bedtime pattern yet.
        private static void TryAddSleepEarlyNudge(int userId, DateTime now, UserBehavior b, List<NudgeCandidate> list)
        {
            if (!b.HasSufficientSleepData || !b.TypicalBedHourUtc.HasValue) return;
            if (b.AverageSleepMinutesLast3Days >= 420) return; // already getting 7h+

            int bedHour = b.TypicalBedHourUtc.Value;
            int leadHour = (bedHour - 1 + 24) % 24;
            if (now.Hour != leadHour) return;

            var deficit = 480 - b.AverageSleepMinutesLast3Days;
            list.Add(new NudgeCandidate(
                userId, "sleep_early",
                "Try sleeping earlier tonight",
                $"You've averaged {b.AverageSleepMinutesLast3Days / 60}h {b.AverageSleepMinutesLast3Days % 60}m the last 3 nights. " +
                $"Aim for bed in ~30 min to recover ~{deficit / 60}h.",
                PrefillText: "I slept ___ hours",
                ActionLabel: "Got it",
                Context: $"Average sleep last 3 nights: {b.AverageSleepMinutesLast3Days} min (target 420+)."));
        }

        // ── Rule 6: hydration nudge ──────────────────────────────────────────
        // Every ~3h during the local day. "I drank water" via chat lands in
        // FoodLogs, which doubles as the completion signal.
        private async Task TryAddWaterNudge(int userId, DateTime now, DateTime localNow, List<NudgeCandidate> list, CancellationToken ct)
        {
            if (localNow.Hour < WaterStartHourLocal || localNow.Hour >= WaterEndHourLocal) return;

            var recentWater = await _db.FoodLogs.AnyAsync(
                f => f.UserId == userId
                  && f.LoggedAt >= now.AddHours(-3)
                  && f.FoodName.ToLower().Contains("water"), ct);
            if (recentWater) return;

            list.Add(new NudgeCandidate(
                userId, "water",
                "Hydration check 💧",
                "Haven't seen water logged in a while — grab a glass.",
                PrefillText: "I drank a glass of water",
                ActionLabel: "Log it",
                Cooldown: TimeSpan.FromHours(3),
                Context: "No water logged in the last 3 hours."));
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private async Task SendNudgeAsync(NudgeCandidate c, CancellationToken ct)
        {
            // Personalise the copy via the LLM when available; canned text otherwise.
            var title = c.Title;
            var body = c.Body;
            var aiCopy = await _copywriter.TryGenerateAsync(c.UserId, c.Kind, c.Title, c.Body, c.Context, ct);
            if (aiCopy.HasValue)
            {
                (title, body) = aiCopy.Value;
            }

            // The "data" payload carries everything the FE needs to render an
            // action-button notification + deep-link to the assistant with a
            // prefilled message. "actions" enables reply-from-the-shade buttons
            // (yes / no / snooze) handled by POST /api/notification/{id}/action.
            await _notifications.CreateAndPushAsync(
                userId: c.UserId,
                title: title,
                body: body,
                kind: "nudge",
                relatedType: c.Kind,
                relatedId: null,
                ct: ct,
                extraData: new Dictionary<string, string>
                {
                    ["nudgeKind"] = c.Kind,
                    ["prefillText"] = c.PrefillText,
                    ["actionLabel"] = c.ActionLabel,
                    ["actions"] = "yes|no|snooze:30",
                    // Deep-link target so tapping the notification opens the right screen.
                    ["route"] = RouteForKind(c.Kind),
                });
            _log.LogInformation("Smart nudge sent: user={UserId} kind={Kind} aiCopy={Ai}", c.UserId, c.Kind, aiCopy.HasValue);
        }

        // Deep-link route per nudge kind so the tapped notification lands on the
        // screen where the user acts on it.
        private static string RouteForKind(string kind) => kind switch
        {
            "water" or "lunch" or "dinner" => "/food",
            "run" => "/health",
            "study" => "/study",
            "sleep_early" => "/health",
            "weekly_lag" => "/analytics",
            _ => "/assistant",
        };

        /// <summary>±<paramref name="halfWidthHours"/> hour tolerance around <paramref name="targetHour"/>.</summary>
        private static bool IsWithinHourWindow(int nowHour, int targetHour, int halfWidthHours)
        {
            var diff = Math.Abs(nowHour - targetHour);
            diff = Math.Min(diff, 24 - diff); // wrap-around (e.g. 23 vs 1 = 2)
            return diff <= halfWidthHours;
        }

        private static string FormatHour(int hourUtc)
        {
            // Display as local-ish 12-hour for now; once we capture user timezone
            // this should convert. UTC label keeps it predictable in v1.
            var h12 = hourUtc % 12;
            if (h12 == 0) h12 = 12;
            return $"{h12} {(hourUtc < 12 ? "AM" : "PM")} UTC";
        }

        public record NudgeCandidate(
            int UserId,
            string Kind,
            string Title,
            string Body,
            string PrefillText,
            string ActionLabel,
            TimeSpan? Cooldown = null,
            string Context = "");
    }
}
