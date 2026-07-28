using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    public class FoodLog
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string FoodName { get; set; } = string.Empty;

        public int Quantity { get; set; } = 1;

        [MaxLength(20)]
        public string MealType { get; set; } = "snack";  // breakfast | lunch | dinner | snack

        public int Calories { get; set; }

        // Macros for the logged quantity (grams). Populated from the food DB.
        public double Protein { get; set; }
        public double Carbs { get; set; }
        public double Fat { get; set; }
        public double Fiber { get; set; }

        public bool IsJunk { get; set; }

        public DateTime LoggedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
