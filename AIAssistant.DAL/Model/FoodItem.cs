using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    /// <summary>
    /// The production food database — the source of truth for nutrition. One row
    /// per known food, with full macros per standard serving. Admin-extendable.
    /// Food logging looks here FIRST; the hardcoded catalog and AI estimates are
    /// only fallbacks for items not in this table.
    /// </summary>
    public class FoodItem
    {
        [Key]
        public int Id { get; set; }

        /// <summary>Canonical lookup key (lowercase, trimmed). Unique.</summary>
        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(120)]
        public string? DisplayName { get; set; }

        // Nutrition per single serving.
        public int Calories { get; set; }
        public double Protein { get; set; }   // grams
        public double Carbs { get; set; }      // grams
        public double Fat { get; set; }        // grams
        public double Fiber { get; set; }      // grams

        [MaxLength(40)]
        public string ServingSize { get; set; } = "1 serving";

        public bool IsJunk { get; set; }

        /// <summary>bread | rice | dal | sabzi | nonveg | snack | sweet | drink | fruit | western | other</summary>
        [MaxLength(30)]
        public string? Category { get; set; }

        /// <summary>True for seeded rows; false for admin/user-added.</summary>
        public bool IsSystem { get; set; }

        public int? CreatedByUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
