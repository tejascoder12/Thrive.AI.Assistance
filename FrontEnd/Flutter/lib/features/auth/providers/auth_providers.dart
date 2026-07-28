import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/constants/app_constants.dart';
import '../../../core/providers.dart';
import '../../notification/fcm/fcm_service.dart';
import '../data/models/auth_models.dart';

class AuthState {
  AuthState({this.user, this.loading = false, this.error});

  final UserModel? user;
  final bool loading;
  final String? error;

  bool get isAuthenticated => user != null;

  AuthState copyWith({UserModel? user, bool? loading, String? error, bool clearError = false}) =>
      AuthState(
        user: user ?? this.user,
        loading: loading ?? this.loading,
        error: clearError ? null : (error ?? this.error),
      );
}

class AuthController extends StateNotifier<AuthState> {
  AuthController(this._ref) : super(AuthState()) {
    _ref.read(apiClientProvider).bindLogout(logout);
  }

  final Ref _ref;

  Future<void> bootstrap() async {
    final storage = _ref.read(tokenStorageProvider);
    final token = await storage.read(AppConstants.kAccessToken);
    final id = await storage.read(AppConstants.kUserId);
    final email = await storage.read(AppConstants.kUserEmail);
    final name = await storage.read(AppConstants.kUserName);
    if (token != null && id != null && email != null && name != null) {
      state = state.copyWith(
        user: UserModel(id: int.parse(id), email: email, fullName: name),
      );
      // Re-register the device with FCM on every app launch. Tokens can rotate
      // silently between sessions; if we only register on fresh login, the
      // backend ends up sending to a dead token and the user never gets pings.
      _initPushNotifications();
    }
  }

  Future<void> login(String email, String password) async {
    state = state.copyWith(loading: true, clearError: true);
    try {
      final res = await _ref.read(authRepoProvider).login(email: email, password: password);
      await _persist(res);
      state = AuthState(user: res.user);
      _initPushNotifications();
    } catch (e) {
      state = state.copyWith(loading: false, error: e.toString());
    }
  }

  Future<void> register(
    String email,
    String fullName,
    String password, {
    double? weightKg,
    double? heightCm,
    int? age,
    String? gender,
  }) async {
    state = state.copyWith(loading: true, clearError: true);
    try {
      final res = await _ref.read(authRepoProvider).register(
            email: email,
            fullName: fullName,
            password: password,
            weightKg: weightKg,
            heightCm: heightCm,
            age: age,
            gender: gender,
          );
      await _persist(res);
      state = AuthState(user: res.user);
      _initPushNotifications();
    } catch (e) {
      state = state.copyWith(loading: false, error: e.toString());
    }
  }

  void _initPushNotifications() {
    // Fire-and-forget — FCM init failure must never block the login flow.
    Future.microtask(() async {
      try {
        await _ref.read(fcmClientServiceProvider).init();
      } catch (_) {}
    });
  }

  Future<void> logout() async {
    final storage = _ref.read(tokenStorageProvider);
    final refresh = await storage.read(AppConstants.kRefreshToken);
    if (refresh != null) {
      try {
        await _ref.read(authRepoProvider).logout(refresh);
      } catch (_) {/* ignore - log out locally regardless */}
    }
    await storage.clearAll();
    state = AuthState();
  }

  Future<void> _persist(TokenResponse r) async {
    final storage = _ref.read(tokenStorageProvider);
    await storage.write(AppConstants.kAccessToken, r.accessToken);
    await storage.write(AppConstants.kRefreshToken, r.refreshToken);
    await storage.write(AppConstants.kUserId, r.user.id.toString());
    await storage.write(AppConstants.kUserEmail, r.user.email);
    await storage.write(AppConstants.kUserName, r.user.fullName);
  }
}

final authControllerProvider =
    StateNotifierProvider<AuthController, AuthState>((ref) => AuthController(ref));
