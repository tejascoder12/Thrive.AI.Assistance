using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    /// <summary>
    /// One row per (user, nudge kind) — tracks when we last fired a smart nudge of
    /// that kind, what happened to it, and how many consecutive times the user has
    /// dismissed it. The smart-nudge scheduler reads this to enforce "no double
    /// nag" and "back off after repeated dismisses" rules.
    /// </summary>
    public class NudgeLedger
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        /// <summary>study | run | lunch | dinner | sleep_early | streak_save</summary>
        [Required, MaxLength(30)]
        public string Kind { get; set; } = string.Empty;

        public DateTime? LastSentAt { get; set; }

        /// <summary>Increments each time the user dismisses; resets to 0 on "tapped" or "logged".</summary>
        public int ConsecutiveDismisses { get; set; }

        /// <summary>When ConsecutiveDismisses crosses 3 we mute until this date.</summary>
        public DateTime? MutedUntil { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
