import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../constants/app_constants.dart';

/// Cross-platform token storage. Uses flutter_secure_storage on mobile/desktop
/// and shared_preferences on web (secure storage isn't supported there in the
/// same form).
class TokenStorage {
  static const _secure = FlutterSecureStorage();

  Future<void> write(String key, String value) async {
    if (kIsWeb) {
      final p = await SharedPreferences.getInstance();
      await p.setString(key, value);
    } else {
      await _secure.write(key: key, value: value);
    }
  }

  Future<String?> read(String key) async {
    if (kIsWeb) {
      final p = await SharedPreferences.getInstance();
      return p.getString(key);
    }
    return _secure.read(key: key);
  }

  Future<void> delete(String key) async {
    if (kIsWeb) {
      final p = await SharedPreferences.getInstance();
      await p.remove(key);
    } else {
      await _secure.delete(key: key);
    }
  }

  Future<void> clearAll() async {
    await delete(AppConstants.kAccessToken);
    await delete(AppConstants.kRefreshToken);
    await delete(AppConstants.kUserId);
    await delete(AppConstants.kUserEmail);
    await delete(AppConstants.kUserName);
  }
}
