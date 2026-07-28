class ProfileModel {
  ProfileModel({
    required this.id,
    required this.email,
    required this.fullName,
    this.weightKg,
    this.heightCm,
    this.age,
    this.gender,
    this.bmi,
    this.bmrCalories,
  });

  final int id;
  final String email;
  final String fullName;
  final double? weightKg;
  final double? heightCm;
  final int? age;
  final String? gender;
  final double? bmi;
  final int? bmrCalories;

  bool get isComplete =>
      weightKg != null && heightCm != null && age != null && (gender?.isNotEmpty ?? false);

  String? get bmiCategory {
    if (bmi == null) return null;
    if (bmi! < 18.5) return 'Underweight';
    if (bmi! < 25) return 'Normal';
    if (bmi! < 30) return 'Overweight';
    return 'Obese';
  }

  factory ProfileModel.fromJson(Map<String, dynamic> j) => ProfileModel(
        id: (j['id'] ?? 0) as int,
        email: (j['email'] ?? '') as String,
        fullName: (j['fullName'] ?? '') as String,
        weightKg: (j['weightKg'] as num?)?.toDouble(),
        heightCm: (j['heightCm'] as num?)?.toDouble(),
        age: j['age'] as int?,
        gender: j['gender'] as String?,
        bmi: (j['bmi'] as num?)?.toDouble(),
        bmrCalories: j['bmrCalories'] as int?,
      );
}
