namespace AIAssistant.BAL.DTOs
{
    public class StreakDto
    {
        public string Kind { get; set; } = string.Empty;   // workout | water | meal | study | overall
        public string Label { get; set; } = string.Empty;
        public int Current { get; set; }
        public int Longest { get; set; }
        public bool ActiveToday { get; set; }               // already logged today?
    }

    public class AchievementDto
    {
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = "🏅";
        public bool Unlocked { get; set; }
        public int Progress { get; set; }                   // 0..100 toward unlocking
    }

    public class GamificationDto
    {
        public int Level { get; set; }
        public int Xp { get; set; }
        public int XpIntoLevel { get; set; }
        public int XpForNextLevel { get; set; }
        public List<StreakDto> Streaks { get; set; } = new();
        public List<AchievementDto> Achievements { get; set; } = new();
        public int UnlockedCount { get; set; }
    }
}
