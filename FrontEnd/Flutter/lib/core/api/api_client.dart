import 'package:dio/dio.dart';

import '../constants/app_constants.dart';
import '../storage/token_storage.dart';
import 'api_exception.dart';

typedef LogoutCallback = Future<void> Function();

/// Wraps Dio with:
///   - Bearer token injection on every request
///   - Automatic refresh-token retry on 401
///   - Translation of Dio errors to ApiException with the backend's error message
class ApiClient {
  ApiClient(this._storage) {
    _dio = Dio(BaseOptions(
      baseUrl: AppConstants.apiBaseUrl,
      connectTimeout: AppConstants.apiTimeout,
      receiveTimeout: AppConstants.apiTimeout,
      headers: {'Accept': 'application/json'},
    ));
    _dio.interceptors.add(_authInterceptor());
  }

  final TokenStorage _storage;
  late final Dio _dio;
  LogoutCallback? _onLogout;
  bool _refreshing = false;

  Dio get raw => _dio;

  void bindLogout(LogoutCallback cb) {
    _onLogout = cb;
  }

  InterceptorsWrapper _authInterceptor() {
    return InterceptorsWrapper(
      onRequest: (options, handler) async {
        final token = await _storage.read(AppConstants.kAccessToken);
        if (token != null && token.isNotEmpty) {
          options.headers['Authorization'] = 'Bearer $token';
        }
        // Device timezone offset (minutes east of UTC) so the backend can
        // interpret "remind me at 6pm" in the user's local time.
        options.headers['X-Timezone-Offset'] =
            DateTime.now().timeZoneOffset.inMinutes.toString();
        handler.next(options);
      },
      onError: (err, handler) async {
        final status = err.response?.statusCode;
        final path = err.requestOptions.path;
        final isAuthEndpoint = path.startsWith('/api/auth/');

        if (status == 401 && !isAuthEndpoint && !_refreshing) {
          _refreshing = true;
          try {
            final ok = await _tryRefresh();
            if (ok) {
              final retried = await _retry(err.requestOptions);
              return handler.resolve(retried);
            }
          } finally {
            _refreshing = false;
          }
          await _onLogout?.call();
        }
        handler.next(err);
      },
    );
  }

  Future<bool> _tryRefresh() async {
    final refresh = await _storage.read(AppConstants.kRefreshToken);
    if (refresh == null || refresh.isEmpty) return false;
    try {
      final res = await Dio(BaseOptions(baseUrl: AppConstants.apiBaseUrl))
          .post('/api/auth/refresh-token', data: {'refreshToken': refresh});
      final data = res.data as Map<String, dynamic>;
      await _storage.write(AppConstants.kAccessToken, data['accessToken'] as String);
      await _storage.write(AppConstants.kRefreshToken, data['refreshToken'] as String);
      return true;
    } catch (_) {
      return false;
    }
  }

  Future<Response<dynamic>> _retry(RequestOptions o) async {
    final token = await _storage.read(AppConstants.kAccessToken);
    return _dio.request(
      o.path,
      data: o.data,
      queryParameters: o.queryParameters,
      options: Options(
        method: o.method,
        headers: {...o.headers, if (token != null) 'Authorization': 'Bearer $token'},
      ),
    );
  }

  Future<dynamic> get(String path, {Map<String, dynamic>? query}) async {
    return _send(() => _dio.get(path, queryParameters: query));
  }

  Future<dynamic> post(String path, {Object? body}) async {
    return _send(() => _dio.post(path, data: body));
  }

  Future<dynamic> put(String path, {Object? body}) async {
    return _send(() => _dio.put(path, data: body));
  }

  Future<dynamic> delete(String path) async {
    return _send(() => _dio.delete(path));
  }

  Future<dynamic> _send(Future<Response<dynamic>> Function() fn) async {
    try {
      final r = await fn();
      return r.data;
    } on DioException catch (e) {
      throw _toApiException(e);
    }
  }

  ApiException _toApiException(DioException e) {
    final status = e.response?.statusCode;
    String message = e.message ?? 'Network error';

    final data = e.response?.data;
    if (data is Map && data['error'] is String) {
      message = data['error'] as String;
    } else if (e.type == DioExceptionType.connectionError ||
        e.type == DioExceptionType.connectionTimeout) {
      message = 'Cannot reach server. Is the backend running on '
          '${AppConstants.apiBaseUrl}?';
    }

    return ApiException(message, statusCode: status);
  }
}
