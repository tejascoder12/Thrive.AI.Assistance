class FoodEntry {
  FoodEntry({
    required this.id,
    required this.foodName,
    required this.quantity,
    required this.mealType,
    required this.calories,
    required this.isJunk,
    required this.loggedAt,
  });

  final int id;
  final String foodName;
  final int quantity;
  final String mealType;
  final int calories;
  final bool isJunk;
  final DateTime loggedAt;

  factory FoodEntry.fromJson(Map<String, dynamic> j) => FoodEntry(
        id: j['id'] as int,
        foodName: j['foodName'] as String,
        quantity: (j['quantity'] ?? 1) as int,
        mealType: (j['mealType'] ?? '') as String,
        calories: (j['calories'] ?? 0) as int,
        isJunk: (j['isJunk'] ?? false) as bool,
        loggedAt: DateTime.parse(j['loggedAt'] as String),
      );
}

class NutritionSummary {
  NutritionSummary({
    required this.from,
    required this.to,
    required this.totalCalories,
    required this.junkCount,
    required this.healthyCount,
    required this.caloriesByMeal,
  });

  final DateTime from;
  final DateTime to;
  final int totalCalories;
  final int junkCount;
  final int healthyCount;
  final Map<String, int> caloriesByMeal;

  factory NutritionSummary.fromJson(Map<String, dynamic> j) => NutritionSummary(
        from: DateTime.parse(j['from'] as String),
        to: DateTime.parse(j['to'] as String),
        totalCalories: (j['totalCalories'] ?? 0) as int,
        junkCount: (j['junkCount'] ?? 0) as int,
        healthyCount: (j['healthyCount'] ?? 0) as int,
        caloriesByMeal: ((j['caloriesByMeal'] as Map?) ?? {})
            .map((k, v) => MapEntry(k.toString(), (v ?? 0) as int)),
      );
}

class FoodRecommendation {
  FoodRecommendation({required this.message, required this.suggestions});

  final String message;
  final List<String> suggestions;

  factory FoodRecommendation.fromJson(Map<String, dynamic> j) => FoodRecommendation(
        message: (j['message'] ?? '') as String,
        suggestions: ((j['suggestions'] as List?) ?? []).map((e) => e.toString()).toList(),
      );
}
