import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/constants/app_constants.dart';

// Renamed from ConnectionState to avoid collision with Flutter's
// widgets/async.dart ConnectionState enum (used by AsyncSnapshot).
enum BackendConnectionState { checking, ok, down }

class ConnectionResult {
  ConnectionResult({required this.state, this.detail});
  final BackendConnectionState state;
  final String? detail;
}

/// Pings the backend's anonymous /api/assistant/status endpoint to verify
/// the API URL is reachable and a provider is available.
final backendPingProvider =
    FutureProvider.autoDispose<ConnectionResult>((ref) async {
  try {
    final dio = Dio(BaseOptions(
      baseUrl: AppConstants.apiBaseUrl,
      connectTimeout: const Duration(seconds: 3),
      receiveTimeout: const Duration(seconds: 3),
    ));
    final res = await dio.get('/api/assistant/status');
    final provider = (res.data?['activeProvider'] ?? 'none') as String;
    return ConnectionResult(
      state: BackendConnectionState.ok,
      detail: provider == 'none' ? 'Connected - No AI provider' : 'Connected - $provider',
    );
  } on DioException catch (e) {
    return ConnectionResult(
      state: BackendConnectionState.down,
      detail: e.type == DioExceptionType.connectionError
          ? 'Cannot reach ${AppConstants.apiBaseUrl}'
          : e.message ?? 'Network error',
    );
  } catch (e) {
    return ConnectionResult(state: BackendConnectionState.down, detail: e.toString());
  }
});
