import '../../../../core/api/api_client.dart';
import '../models/profile_models.dart';

class ProfileRepository {
  ProfileRepository(this._api);
  final ApiClient _api;

  Future<ProfileModel> get() async {
    final data = await _api.get('/api/profile');
    return ProfileModel.fromJson(data as Map<String, dynamic>);
  }

  Future<ProfileModel> update({
    double? weightKg,
    double? heightCm,
    int? age,
    String? gender,
  }) async {
    final data = await _api.put('/api/profile', body: {
      if (weightKg != null) 'weightKg': weightKg,
      if (heightCm != null) 'heightCm': heightCm,
      if (age != null) 'age': age,
      if (gender != null) 'gender': gender,
    });
    return ProfileModel.fromJson(data as Map<String, dynamic>);
  }
}
