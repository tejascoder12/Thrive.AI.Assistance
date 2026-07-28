using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class FoodLogCreateDto
    {
        [Required, MaxLength(200)]
        public string FoodName { get; set; } = string.Empty;

        [Range(1, 100)]
        public int Quantity { get; set; } = 1;

        [MaxLength(20)]
        public string MealType { get; set; } = "snack";

        public int Calories { get; set; }
        public bool? IsJunk { get; set; }
        public DateTime? LoggedAt { get; set; }
    }

    public class FoodLogResponseDto
    {
        public int Id { get; set; }
        public string FoodName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string MealType { get; set; } = string.Empty;
        public int Calories { get; set; }
        public double Protein { get; set; }
        public double Carbs { get; set; }
        public double Fat { get; set; }
        public double Fiber { get; set; }
        public bool IsJunk { get; set; }
        public DateTime LoggedAt { get; set; }
    }

    public class NutritionSummaryDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int TotalCalories { get; set; }
        public double TotalProtein { get; set; }
        public double TotalCarbs { get; set; }
        public double TotalFat { get; set; }
        public double TotalFiber { get; set; }
        public int JunkCount { get; set; }
        public int HealthyCount { get; set; }
        public Dictionary<string, int> CaloriesByMeal { get; set; } = new();
    }

    public class FoodRecommendationDto
    {
        public string Message { get; set; } = string.Empty;
        public List<string> Suggestions { get; set; } = new();
    }
}
