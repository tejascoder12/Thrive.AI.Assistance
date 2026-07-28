import '../../../../core/api/api_client.dart';
import '../models/auth_models.dart';

class AuthRepository {
  AuthRepository(this._api);
  final ApiClient _api;

  Future<TokenResponse> register({
    required String email,
    required String fullName,
    required String password,
    double? weightKg,
    double? heightCm,
    int? age,
    String? gender,
  }) async {
    final data = await _api.post('/api/auth/register', body: {
      'email': email,
      'fullName': fullName,
      'password': password,
      if (weightKg != null) 'weightKg': weightKg,
      if (heightCm != null) 'heightCm': heightCm,
      if (age != null) 'age': age,
      if (gender != null) 'gender': gender,
    });
    return TokenResponse.fromJson(data as Map<String, dynamic>);
  }

  Future<TokenResponse> login({required String email, required String password}) async {
    final data = await _api.post('/api/auth/login', body: {
      'email': email,
      'password': password,
    });
    return TokenResponse.fromJson(data as Map<String, dynamic>);
  }

  Future<void> logout(String refreshToken) async {
    await _api.post('/api/auth/logout', body: {'refreshToken': refreshToken});
  }
}
