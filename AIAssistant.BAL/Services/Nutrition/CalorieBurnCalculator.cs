namespace AIAssistant.BAL.Services.Nutrition
{
    /// <summary>
    /// MET-based calorie expenditure estimates.
    ///
    /// Formula: calories = MET × weightKg × hours.
    /// MET (Metabolic Equivalent of Task) values come from Ainsworth et al.
    /// Compendium of Physical Activities (2011). They're cohort averages, so
    /// individual results vary by ±15% — good enough for daily-net-calorie
    /// trend tracking, not for clinical use.
    ///
    /// We assume a default body weight (no user weight field yet). Switching
    /// to per-user weight is a one-line change once <c>User</c> gets the field.
    /// </summary>
    public static class CalorieBurnCalculator
    {
        public const double DefaultBodyWeightKg = 65.0;   // Indian adult average
        private const int StepsPerKm = 1300;              // running cadence

        public static int CaloriesForRun(double distanceKm, int durationMinutes,
            double? weightKg = null, int? age = null, string? gender = null)
        {
            var weight = weightKg ?? DefaultBodyWeightKg;
            var adj = BurnFactor(age, gender);

            // Prefer distance-derived MET if we have a pace; fall back to a flat
            // jogging MET when only one of the two inputs was given.
            if (distanceKm > 0 && durationMinutes > 0)
            {
                var paceKmH = distanceKm / (durationMinutes / 60.0);
                var met = MetForRunningPace(paceKmH);
                return (int)Math.Round(met * weight * (durationMinutes / 60.0) * adj);
            }

            if (durationMinutes > 0)
            {
                // No distance — assume an easy jog (~8 km/h, MET 8).
                return (int)Math.Round(8.0 * weight * (durationMinutes / 60.0) * adj);
            }

            if (distanceKm > 0)
            {
                // No duration — assume a moderate 10 km/h run.
                var hours = distanceKm / 10.0;
                return (int)Math.Round(10.0 * weight * hours * adj);
            }

            return 0;
        }

        public static int StepsForDistance(double distanceKm) =>
            distanceKm > 0 ? (int)Math.Round(distanceKm * StepsPerKm) : 0;

        /// <summary>
        /// Estimates burn for non-run activities by type and duration. Returns
        /// 0 for activities with no obvious energy cost (study, scrolling).
        /// Burn scales with body weight (core MET term) and is lightly corrected
        /// for age and gender (body-composition approximation).
        /// </summary>
        public static int CaloriesForActivity(string type, int durationMinutes,
            double? weightKg = null, int? age = null, string? gender = null)
        {
            if (durationMinutes <= 0 || string.IsNullOrWhiteSpace(type)) return 0;
            var weight = weightKg ?? DefaultBodyWeightKg;
            var met = MetForActivity(type.Trim().ToLowerInvariant());
            if (met <= 0) return 0;
            return (int)Math.Round(met * weight * (durationMinutes / 60.0) * BurnFactor(age, gender));
        }

        /// <summary>MET value for an activity type (0 = sedentary, no burn logged).</summary>
        public static double Met(string type) =>
            string.IsNullOrWhiteSpace(type) ? 0 : MetForActivity(type.Trim().ToLowerInvariant());

        /// <summary>
        /// Light multiplier on top of MET×weight×hours to reflect body-composition
        /// differences by gender and the small metabolic decline with age. These
        /// are population approximations (±); weight remains the dominant term.
        /// </summary>
        private static double BurnFactor(int? age, string? gender)
        {
            double g = (gender?.Trim().ToLowerInvariant()) switch
            {
                "female" => 0.90,
                "male" => 1.0,
                _ => 0.95,
            };
            double a = 1.0;
            if (age.HasValue && age.Value > 30)
                a = Math.Clamp(1.0 - (age.Value - 30) * 0.003, 0.85, 1.0);
            return g * a;
        }

        // ── Internal MET tables ──────────────────────────────────────────────

        private static double MetForRunningPace(double kmH)
        {
            // Compendium of Physical Activities, running entries.
            if (kmH < 4) return 3.5;     // brisk walk
            if (kmH < 6.5) return 5.0;   // very slow jog
            if (kmH < 8) return 8.3;     // 7:30/km
            if (kmH < 9.7) return 9.8;   // 6:00/km
            if (kmH < 11.3) return 11.0; // 5:00/km
            if (kmH < 12.9) return 11.8; // 4:40/km
            if (kmH < 14.5) return 12.8; // 4:10/km
            if (kmH < 16) return 14.5;   // 3:45/km
            return 16.0;                 // sub-3:45/km
        }

        private static double MetForActivity(string type) => type switch
        {
            "walk" or "walking"            => 3.5,
            "jog" or "jogging"             => 7.0,
            "run" or "running"             => 9.8,
            "cycle" or "cycling" or "bike" => 7.5,
            "swim" or "swimming"           => 8.0,
            "gym" or "weights" or "workout"=> 5.0,
            "yoga"                         => 2.5,
            "hiit"                         => 8.0,
            "dance" or "dancing"           => 5.5,
            "football" or "soccer"         => 7.0,
            "cricket"                      => 4.8,
            "basketball"                   => 6.5,
            "tennis"                       => 7.3,
            "badminton"                    => 5.5,
            "trek" or "trekking" or "hike" or "hiking" => 6.0,
            "climb" or "climbing"          => 8.0,
            "skip" or "skipping"           => 11.0,
            _ => 0.0, // study, coding, social, etc. — no burn
        };
    }
}
