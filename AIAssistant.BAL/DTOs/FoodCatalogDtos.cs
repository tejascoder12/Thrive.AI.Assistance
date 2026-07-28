using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    /// <summary>Per-serving nutrition resolved from the food DB (for logging).</summary>
    public readonly record struct FoodNutrition(
        int Calories, double Protein, double Carbs, double Fat, double Fiber,
        bool IsJunk, string? MatchedName);

    public class FoodItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public int Calories { get; set; }
        public double Protein { get; set; }
        public double Carbs { get; set; }
        public double Fat { get; set; }
        public double Fiber { get; set; }
        public string ServingSize { get; set; } = string.Empty;
        public bool IsJunk { get; set; }
        public string? Category { get; set; }
        public bool IsSystem { get; set; }
    }

    public class FoodItemCreateDto
    {
        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;
        [MaxLength(120)] public string? DisplayName { get; set; }
        [Range(0, 5000)] public int Calories { get; set; }
        [Range(0, 500)] public double Protein { get; set; }
        [Range(0, 500)] public double Carbs { get; set; }
        [Range(0, 500)] public double Fat { get; set; }
        [Range(0, 200)] public double Fiber { get; set; }
        [MaxLength(40)] public string ServingSize { get; set; } = "1 serving";
        public bool IsJunk { get; set; }
        [MaxLength(30)] public string? Category { get; set; }
    }

    public class FoodItemUpdateDto
    {
        [MaxLength(120)] public string? DisplayName { get; set; }
        [Range(0, 5000)] public int? Calories { get; set; }
        [Range(0, 500)] public double? Protein { get; set; }
        [Range(0, 500)] public double? Carbs { get; set; }
        [Range(0, 500)] public double? Fat { get; set; }
        [Range(0, 200)] public double? Fiber { get; set; }
        [MaxLength(40)] public string? ServingSize { get; set; }
        public bool? IsJunk { get; set; }
        [MaxLength(30)] public string? Category { get; set; }
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class FoodImportResultDto
    {
        public int Inserted { get; set; }
        public int Updated { get; set; }
        public int Skipped { get; set; }
        public int Total { get; set; }
    }
}
