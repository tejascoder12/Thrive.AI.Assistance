using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.DAL.Data
{
    /// <summary>
    /// Seeds the FoodItems table with a curated set of common Indian + international
    /// foods and their per-serving macros. Idempotent: only inserts names that
    /// don't already exist, so admin edits and additions are never overwritten.
    /// Macro values are home-style estimates (IFCT 2017 / USDA), good for tracking.
    /// </summary>
    public static class FoodSeeder
    {
        public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
        {
            var existing = await db.FoodItems.Select(f => f.Name).ToListAsync(ct);
            var have = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

            var toAdd = Seed()
                .Where(f => !have.Contains(f.Name))
                .ToList();

            if (toAdd.Count == 0) return;
            db.FoodItems.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }

        // name, cal, protein, carbs, fat, fiber, serving, junk, category
        private static FoodItem F(string name, int cal, double p, double c, double f, double fib,
            string serving, bool junk, string cat) => new()
        {
            Name = name, DisplayName = Title(name),
            Calories = cal, Protein = p, Carbs = c, Fat = f, Fiber = fib,
            ServingSize = serving, IsJunk = junk, Category = cat, IsSystem = true,
        };

        private static string Title(string s) =>
            string.Join(' ', s.Split(' ').Select(w => w.Length == 0 ? w : char.ToUpper(w[0]) + w[1..]));

        private static IEnumerable<FoodItem> Seed() => new[]
        {
            // ── Breads ───────────────────────────────────────────────
            F("roti", 120, 3.1, 20, 3.3, 2.7, "1 roti", false, "bread"),
            F("chapati", 120, 3.1, 20, 3.3, 2.7, "1 chapati", false, "bread"),
            F("phulka", 90, 2.6, 18, 0.5, 2.4, "1 phulka", false, "bread"),
            F("paratha", 260, 5, 30, 12, 3, "1 paratha", false, "bread"),
            F("aloo paratha", 330, 6.5, 42, 14, 4, "1 paratha", false, "bread"),
            F("naan", 310, 9, 52, 6, 2.2, "1 naan", false, "bread"),
            F("butter naan", 370, 9, 52, 12, 2.2, "1 naan", false, "bread"),
            F("puri", 85, 1.6, 10, 4.5, 0.8, "1 puri", false, "bread"),
            F("bhatura", 330, 7, 44, 13, 1.8, "1 bhatura", true, "bread"),
            F("thepla", 160, 4, 22, 6, 2.5, "1 thepla", false, "bread"),
            F("bread", 80, 2.7, 14, 1, 0.8, "1 slice", false, "bread"),

            // ── Rice & grains ────────────────────────────────────────
            F("rice", 200, 4.2, 44, 0.4, 0.6, "1 cup cooked", false, "rice"),
            F("brown rice", 215, 5, 45, 1.8, 3.5, "1 cup cooked", false, "rice"),
            F("jeera rice", 240, 4.5, 45, 5, 1, "1 cup", false, "rice"),
            F("curd rice", 220, 6, 38, 5, 0.8, "1 cup", false, "rice"),
            F("pulao", 310, 6, 50, 9, 2.5, "1 plate", false, "rice"),
            F("veg biryani", 380, 9, 60, 11, 4, "1 plate", false, "rice"),
            F("chicken biryani", 490, 22, 62, 16, 3.5, "1 plate", false, "rice"),
            F("mutton biryani", 550, 26, 62, 22, 3.5, "1 plate", false, "rice"),
            F("egg biryani", 420, 16, 60, 13, 3, "1 plate", false, "rice"),
            F("khichdi", 280, 10, 45, 6, 5, "1 bowl", false, "rice"),
            F("poha", 270, 5, 45, 7, 2, "1 plate", false, "rice"),
            F("upma", 250, 6, 40, 8, 3, "1 plate", false, "rice"),

            // ── Dals & legumes ───────────────────────────────────────
            F("dal", 180, 9, 24, 5, 6, "1 bowl", false, "dal"),
            F("dal tadka", 220, 10, 26, 8, 6, "1 bowl", false, "dal"),
            F("dal makhani", 330, 12, 30, 18, 7, "1 bowl", false, "dal"),
            F("moong dal", 150, 10, 22, 2, 6, "1 bowl", false, "dal"),
            F("chole", 290, 12, 40, 9, 10, "1 bowl", false, "dal"),
            F("rajma", 270, 12, 42, 6, 11, "1 bowl", false, "dal"),
            F("sambar", 140, 7, 20, 4, 5, "1 bowl", false, "dal"),
            F("rasam", 70, 3, 10, 2, 2, "1 bowl", false, "dal"),

            // ── Sabzi / paneer ───────────────────────────────────────
            F("aloo gobi", 220, 5, 26, 11, 5, "1 bowl", false, "sabzi"),
            F("bhindi", 180, 4, 18, 11, 6, "1 bowl", false, "sabzi"),
            F("palak paneer", 320, 14, 14, 24, 4, "1 bowl", false, "sabzi"),
            F("paneer butter masala", 420, 16, 18, 32, 3, "1 bowl", false, "sabzi"),
            F("paneer tikka", 280, 20, 8, 19, 2, "6 pieces", false, "sabzi"),
            F("paneer", 260, 18, 4, 20, 0, "100 g", false, "sabzi"),
            F("mix veg", 190, 5, 22, 10, 6, "1 bowl", false, "sabzi"),

            // ── Non-veg ──────────────────────────────────────────────
            F("chicken curry", 290, 26, 8, 17, 2, "1 bowl", false, "nonveg"),
            F("butter chicken", 440, 28, 12, 32, 2, "1 bowl", true, "nonveg"),
            F("chicken tikka", 260, 30, 6, 13, 1, "6 pieces", false, "nonveg"),
            F("tandoori chicken", 280, 32, 4, 15, 0.5, "2 pieces", false, "nonveg"),
            F("mutton curry", 390, 28, 8, 27, 2, "1 bowl", false, "nonveg"),
            F("fish curry", 240, 24, 8, 12, 1.5, "1 bowl", false, "nonveg"),
            F("egg curry", 220, 13, 8, 15, 1.5, "2 eggs", false, "nonveg"),
            F("egg", 78, 6.3, 0.6, 5.3, 0, "1 egg", false, "nonveg"),
            F("boiled egg", 78, 6.3, 0.6, 5.3, 0, "1 egg", false, "nonveg"),
            F("omelette", 180, 12, 2, 14, 0.5, "2 eggs", false, "nonveg"),
            F("chicken", 240, 27, 0, 14, 0, "100 g", false, "nonveg"),
            F("fish", 200, 22, 0, 12, 0, "100 g", false, "nonveg"),

            // ── South Indian ─────────────────────────────────────────
            F("idli", 60, 2, 12, 0.4, 0.9, "1 idli", false, "snack"),
            F("dosa", 170, 4, 28, 5, 1.5, "1 dosa", false, "snack"),
            F("masala dosa", 340, 7, 50, 12, 3, "1 dosa", false, "snack"),
            F("uttapam", 220, 6, 34, 7, 2.5, "1 uttapam", false, "snack"),
            F("medu vada", 140, 4, 16, 7, 2, "1 vada", false, "snack"),

            // ── Street / snacks ──────────────────────────────────────
            F("vada pav", 290, 7, 42, 11, 3, "1 vada pav", true, "snack"),
            F("pav bhaji", 400, 9, 52, 17, 6, "1 plate", false, "snack"),
            F("samosa", 260, 5, 30, 14, 3, "1 samosa", true, "snack"),
            F("kachori", 290, 6, 34, 15, 2, "1 kachori", true, "snack"),
            F("pakora", 220, 6, 22, 12, 3, "1 plate", true, "snack"),
            F("dhokla", 160, 6, 26, 4, 2, "3 pieces", false, "snack"),
            F("bhel puri", 220, 5, 34, 8, 4, "1 plate", true, "snack"),
            F("pani puri", 180, 4, 32, 5, 2, "6 pieces", true, "snack"),
            F("sandwich", 280, 9, 36, 11, 3, "1 sandwich", false, "snack"),

            // ── Sweets ───────────────────────────────────────────────
            F("gulab jamun", 150, 2.5, 22, 6, 0.3, "1 piece", true, "sweet"),
            F("jalebi", 150, 1, 28, 4, 0.2, "1 piece", true, "sweet"),
            F("ladoo", 180, 3, 24, 8, 1, "1 piece", true, "sweet"),
            F("kheer", 250, 7, 38, 8, 0.5, "1 bowl", true, "sweet"),
            F("rasgulla", 120, 3, 24, 1, 0, "1 piece", true, "sweet"),
            F("ice cream", 270, 5, 32, 14, 0.7, "1 scoop", true, "sweet"),
            F("chocolate", 220, 3, 26, 13, 2, "1 bar", true, "sweet"),
            F("cake", 330, 4, 45, 15, 1, "1 slice", true, "sweet"),

            // ── Drinks ───────────────────────────────────────────────
            F("chai", 90, 2, 12, 3.5, 0, "1 cup", false, "drink"),
            F("coffee", 70, 2, 9, 3, 0, "1 cup", false, "drink"),
            F("black coffee", 5, 0.3, 0.8, 0, 0, "1 cup", false, "drink"),
            F("lassi", 220, 8, 30, 7, 0, "1 glass", false, "drink"),
            F("buttermilk", 60, 3, 6, 2.5, 0, "1 glass", false, "drink"),
            F("milk", 150, 8, 12, 8, 0, "1 glass", false, "drink"),
            F("juice", 120, 1, 28, 0.3, 0.5, "1 glass", false, "drink"),
            F("coke", 140, 0, 39, 0, 0, "1 can", true, "drink"),
            F("water", 0, 0, 0, 0, 0, "1 glass", false, "drink"),

            // ── Western ──────────────────────────────────────────────
            F("pizza", 285, 12, 36, 10, 2.5, "1 slice", true, "western"),
            F("burger", 350, 17, 40, 15, 2, "1 burger", true, "western"),
            F("fries", 365, 4, 48, 17, 4, "1 medium", true, "western"),
            F("pasta", 290, 10, 45, 8, 3, "1 plate", false, "western"),
            F("noodles", 320, 8, 48, 11, 2.5, "1 plate", true, "western"),
            F("oats", 150, 5, 27, 3, 4, "1 bowl", false, "western"),

            // ── Fruits / healthy ─────────────────────────────────────
            F("apple", 95, 0.5, 25, 0.3, 4.4, "1 medium", false, "fruit"),
            F("banana", 105, 1.3, 27, 0.4, 3.1, "1 medium", false, "fruit"),
            F("orange", 62, 1.2, 15, 0.2, 3.1, "1 medium", false, "fruit"),
            F("mango", 150, 1.4, 38, 0.6, 4, "1 cup", false, "fruit"),
            F("salad", 90, 3, 12, 3, 4, "1 bowl", false, "fruit"),
            F("sprouts", 120, 9, 20, 1, 5, "1 bowl", false, "fruit"),
            F("almonds", 160, 6, 6, 14, 3.5, "handful (28g)", false, "fruit"),
            F("curd", 100, 5, 7, 5, 0, "1 bowl", false, "drink"),
            F("dahi", 100, 5, 7, 5, 0, "1 bowl", false, "drink"),
        };
    }
}
