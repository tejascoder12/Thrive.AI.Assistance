import 'dart:io' show Platform;
import 'package:flutter/foundation.dart' show kIsWeb;

class AppConstants {
  AppConstants._();

  /// Backend base URL. Configurable at run time via:
  ///   flutter run --dart-define=API_BASE_URL=http://your-host:5059
  ///
  /// Defaults to the hosted backend; pass --dart-define=USE_LOCAL=true
  /// to fall back to localhost (5059) with the Android-emulator quirk.
  static String get apiBaseUrl {
    const override = String.fromEnvironment('API_BASE_URL');
    if (override.isNotEmpty) return override;

    const useLocal = bool.fromEnvironment('USE_LOCAL', defaultValue: false);
    if (useLocal) {
      if (kIsWeb) return 'http://localhost:5059';
      if (Platform.isAndroid) return 'http://10.0.2.2:5059';
      return 'http://localhost:5059';
    }

    return 'https://tejashed.bsite.net';
  }

  static const String appName = 'Thrive.AI';

  static const Duration dashboardPollInterval = Duration(seconds: 30);
  static const Duration apiTimeout = Duration(seconds: 20);

  // Token storage keys
  static const String kAccessToken = 'access_token';
  static const String kRefreshToken = 'refresh_token';
  static const String kUserId = 'user_id';
  static const String kUserEmail = 'user_email';
  static const String kUserName = 'user_name';
}
