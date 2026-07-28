namespace AIAssistant.BAL.DTOs
{
    public class RoutineItemDto
    {
        /// <summary>Local time of day in 24h "HH:mm".</summary>
        public string Time { get; set; } = "09:00";
        public string Title { get; set; } = string.Empty;

        /// <summary>health | study | food | workout | water | sleep | general</summary>
        public string Category { get; set; } = "general";
        public string? Description { get; set; }
    }

    public class RoutineDto
    {
        public int Id { get; set; }
        public string Goal { get; set; } = string.Empty;
        public List<RoutineItemDto> Items { get; set; } = new();
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
