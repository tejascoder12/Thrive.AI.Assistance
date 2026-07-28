namespace AIAssistant.BAL.Services.Nutrition
{
    /// <summary>
    /// Calorie / junk-flag lookup for foods. Calories are per *standard serving*
    /// (one roti, one cup of rice, one glass of chai, etc.), not per 100 g —
    /// matches how users actually log food in the app.
    ///
    /// Indian foods are the priority — values are middle-of-the-road home-style
    /// estimates compiled from USDA + IFCT 2017 + popular cooking blogs. They're
    /// good enough for trend tracking, not a substitute for a real macro tracker.
    /// </summary>
    public static class NutritionCatalog
    {
        public readonly record struct FoodEntry(int Calories, bool IsJunk);

        private const int FallbackCalories = 150;
        private const bool FallbackIsJunk = false;

        // Keys must be lowercase. Synonyms map to the same canonical entry via Aliases below.
        private static readonly Dictionary<string, FoodEntry> Entries =
            new(StringComparer.OrdinalIgnoreCase)
            {
                // ── Indian breads ──────────────────────────────────────────
                ["roti"]            = new(120, false),
                ["chapati"]         = new(120, false),
                ["phulka"]          = new(90, false),
                ["bhakri"]          = new(150, false),   // jowar/bajra, ~1 piece
                ["jowar bhakri"]    = new(150, false),
                ["bajra bhakri"]    = new(170, false),
                ["paratha"]         = new(260, false),   // plain, with ghee
                ["aloo paratha"]    = new(330, false),
                ["paneer paratha"]  = new(350, false),
                ["naan"]            = new(310, false),
                ["butter naan"]     = new(370, false),
                ["garlic naan"]     = new(340, false),
                ["tandoori roti"]   = new(150, false),
                ["puri"]            = new(85, false),    // 1 piece, deep fried
                ["bhatura"]         = new(330, true),    // deep fried, big portion
                ["thepla"]          = new(160, false),

                // ── Rice & grains ──────────────────────────────────────────
                ["rice"]            = new(200, false),   // 1 cup cooked
                ["white rice"]      = new(200, false),
                ["brown rice"]      = new(215, false),
                ["jeera rice"]      = new(240, false),
                ["masala rice"]     = new(280, false),
                ["lemon rice"]      = new(260, false),
                ["curd rice"]       = new(220, false),
                ["pulao"]           = new(310, false),
                ["veg pulao"]       = new(290, false),
                ["biryani"]         = new(450, false),   // generic plate
                ["veg biryani"]     = new(380, false),
                ["chicken biryani"] = new(490, false),
                ["mutton biryani"]  = new(550, false),
                ["egg biryani"]     = new(420, false),
                ["khichdi"]         = new(280, false),
                ["pongal"]          = new(290, false),

                // ── Dals & curries ─────────────────────────────────────────
                ["dal"]             = new(180, false),   // generic, 1 bowl
                ["simple dal"]      = new(160, false),
                ["dal tadka"]       = new(220, false),
                ["dal fry"]         = new(220, false),
                ["dal makhani"]     = new(330, false),
                ["moong dal"]       = new(150, false),
                ["toor dal"]        = new(180, false),
                ["chana masala"]    = new(290, false),
                ["chole"]           = new(290, false),
                ["rajma"]           = new(270, false),
                ["sambar"]          = new(140, false),
                ["rasam"]           = new(70, false),
                ["kadhi"]           = new(180, false),

                // ── Veg sabzi ──────────────────────────────────────────────
                ["aloo gobi"]       = new(220, false),
                ["aloo matar"]      = new(230, false),
                ["bhindi"]          = new(180, false),
                ["baingan bharta"]  = new(200, false),
                ["palak paneer"]    = new(320, false),
                ["paneer butter masala"] = new(420, false),
                ["paneer tikka"]    = new(280, false),
                ["paneer"]          = new(260, false),
                ["mix veg"]         = new(190, false),
                ["dum aloo"]        = new(280, false),
                ["malai kofta"]     = new(380, false),

                // ── Non-veg ────────────────────────────────────────────────
                ["chicken curry"]    = new(290, false),
                ["butter chicken"]   = new(440, true),   // creamy, big portion
                ["chicken tikka"]    = new(260, false),
                ["tandoori chicken"] = new(280, false),  // 2 pieces
                ["chicken masala"]   = new(320, false),
                ["chicken biryani"]  = new(490, false),
                ["mutton curry"]     = new(390, false),
                ["fish curry"]       = new(240, false),
                ["fish fry"]         = new(280, false),
                ["egg curry"]        = new(220, false),
                ["egg"]              = new(78, false),
                ["eggs"]             = new(78, false),
                ["boiled egg"]       = new(78, false),
                ["omelette"]         = new(180, false),
                ["chicken"]          = new(240, false),
                ["fish"]             = new(200, false),

                // ── Snacks (Maharashtra / Gujarat / South / North) ─────────
                ["poha"]             = new(270, false),
                ["upma"]             = new(250, false),
                ["dhokla"]           = new(160, false),  // 3-4 pieces
                ["khandvi"]          = new(180, false),
                ["idli"]             = new(60, false),   // per piece
                ["dosa"]             = new(170, false),
                ["masala dosa"]      = new(340, false),
                ["plain dosa"]       = new(170, false),
                ["uttapam"]          = new(220, false),
                ["medu vada"]        = new(140, false),  // per piece
                ["vada pav"]         = new(290, true),
                ["pav bhaji"]        = new(400, false),
                ["misal pav"]        = new(420, false),
                ["sabudana khichdi"] = new(260, false),
                ["thalipeeth"]       = new(220, false),
                ["thecha"]           = new(30, false),   // condiment, small portion
                ["chakli"]           = new(110, true),   // per piece
                ["sev"]              = new(140, true),
                ["chivda"]           = new(170, true),
                ["bhel puri"]        = new(220, true),
                ["pani puri"]        = new(180, true),
                ["pakora"]           = new(220, true),
                ["samosa"]           = new(260, true),   // per piece
                ["kachori"]          = new(290, true),
                ["sandwich"]         = new(280, false),

                // ── Sweets & desserts ──────────────────────────────────────
                ["shrikhand"]        = new(280, true),
                ["gulab jamun"]      = new(150, true),   // per piece
                ["jalebi"]           = new(150, true),   // per piece
                ["ladoo"]            = new(180, true),
                ["barfi"]            = new(160, true),
                ["kheer"]            = new(250, true),
                ["halwa"]            = new(310, true),
                ["rasgulla"]         = new(120, true),
                ["rasmalai"]         = new(180, true),
                ["kulfi"]            = new(210, true),

                // ── Drinks ─────────────────────────────────────────────────
                ["chai"]             = new(90, false),   // 1 cup, with milk + sugar
                ["tea"]              = new(90, false),
                ["coffee"]           = new(70, false),
                ["black coffee"]     = new(5, false),
                ["lassi"]            = new(220, false),
                ["sweet lassi"]      = new(260, true),
                ["salted lassi"]     = new(140, false),
                ["chaas"]            = new(60, false),
                ["buttermilk"]       = new(60, false),
                ["dahi"]             = new(100, false),  // 1 bowl plain curd
                ["yogurt"]           = new(100, false),
                ["curd"]             = new(100, false),
                ["milk"]             = new(150, false),  // 1 glass full fat
                ["milkshake"]        = new(320, true),
                ["juice"]            = new(120, false),
                ["soda"]             = new(140, true),
                ["coke"]             = new(140, true),
                ["pepsi"]            = new(140, true),
                ["energy drink"]     = new(160, true),

                // ── Common western / global ────────────────────────────────
                ["pizza"]            = new(285, true),   // per slice
                ["burger"]           = new(350, true),
                ["fries"]            = new(365, true),
                ["chips"]            = new(150, true),
                ["chocolate"]        = new(220, true),
                ["ice cream"]        = new(270, true),
                ["donut"]            = new(280, true),
                ["doughnut"]         = new(280, true),
                ["candy"]            = new(150, true),
                ["cake"]             = new(330, true),
                ["cookies"]          = new(160, true),
                ["cookie"]           = new(80, true),
                ["noodles"]          = new(320, true),
                ["ramen"]            = new(380, true),
                ["pasta"]            = new(290, false),
                ["bread"]            = new(80, false),   // per slice
                ["toast"]            = new(80, false),
                ["butter toast"]     = new(150, false),

                // ── Fruits / healthy snacks ────────────────────────────────
                ["apple"]            = new(95, false),
                ["banana"]           = new(105, false),
                ["orange"]           = new(62, false),
                ["mango"]            = new(150, false),
                ["grapes"]           = new(70, false),
                ["watermelon"]       = new(85, false),
                ["fruit"]            = new(80, false),
                ["salad"]            = new(90, false),
                ["sprouts"]          = new(120, false),
                ["nuts"]             = new(170, false),
                ["almonds"]          = new(160, false),
                ["oats"]             = new(150, false),
                ["soup"]             = new(110, false),
            };

        // Common spelling variants users actually type → canonical key in Entries.
        private static readonly Dictionary<string, string> Aliases =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["chapathi"]   = "chapati",
                ["roti's"]     = "roti",
                ["rotis"]      = "roti",
                ["bhakhri"]    = "bhakri",
                ["bhakari"]    = "bhakri",
                ["briyani"]    = "biryani",
                ["biriyani"]   = "biryani",
                ["non veg briyani"] = "chicken biryani",
                ["non-veg biryani"] = "chicken biryani",
                ["veg briyani"]= "veg biryani",
                ["dahl"]       = "dal",
                ["daal"]       = "dal",
                ["paneer butter"] = "paneer butter masala",
                ["tanduri chicken"] = "tandoori chicken",
                ["tanduri chken"]   = "tandoori chicken",
                ["tandoori chken"]  = "tandoori chicken",
                ["icecream"]   = "ice cream",
                ["coke zero"]  = "soda",
                ["yoghurt"]    = "yogurt",
            };

        /// <summary>
        /// Resolves <paramref name="rawName"/> to a calorie/junk estimate.
        /// Tries exact lookup, then alias, then prefix/substring match.
        /// Falls back to a generic snack-sized estimate.
        /// </summary>
        public static FoodEntry Lookup(string rawName) =>
            TryLookup(rawName, out var entry) ? entry : new FoodEntry(FallbackCalories, FallbackIsJunk);

        /// <summary>
        /// Like <see cref="Lookup"/> but reports whether the food was actually
        /// recognized (vs. falling back to a generic estimate). Callers prefer the
        /// catalog's accurate value over an LLM's calorie guess when this is true.
        /// </summary>
        public static bool TryLookup(string rawName, out FoodEntry entry)
        {
            entry = new FoodEntry(FallbackCalories, FallbackIsJunk);
            if (string.IsNullOrWhiteSpace(rawName)) return false;

            var key = rawName.Trim().ToLowerInvariant();

            if (Entries.TryGetValue(key, out var direct)) { entry = direct; return true; }
            if (Aliases.TryGetValue(key, out var canonical) &&
                Entries.TryGetValue(canonical, out var aliased)) { entry = aliased; return true; }

            // Multi-word exact match (e.g. user typed "chicken biryani plate" → match "chicken biryani")
            foreach (var e in Entries)
            {
                if (e.Key.Contains(' ') && key.Contains(e.Key)) { entry = e.Value; return true; }
            }

            // Single-word substring fallback (avoids matching "fish" inside "fishing")
            foreach (var e in Entries)
            {
                if (!e.Key.Contains(' ') &&
                    System.Text.RegularExpressions.Regex.IsMatch(key, $@"\b{System.Text.RegularExpressions.Regex.Escape(e.Key)}\b"))
                { entry = e.Value; return true; }
            }

            return false;
        }

        /// <summary>Read-only view of all known food keys (for the fast parser).</summary>
        public static IReadOnlyCollection<string> AllKeys => Entries.Keys;

        /// <summary>Read-only view of foods flagged junk (for the fast parser).</summary>
        public static IEnumerable<string> JunkKeys =>
            Entries.Where(e => e.Value.IsJunk).Select(e => e.Key);
    }
}
