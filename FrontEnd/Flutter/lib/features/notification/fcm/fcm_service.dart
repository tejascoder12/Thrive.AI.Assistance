import 'dart:io' show Platform;

import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/router.dart';
import '../../../core/providers.dart';
import '../../../firebase_options.dart';
import '../providers/notification_providers.dart';

/// FCM channel id — must match `default_notification_channel_id` in
/// AndroidManifest.xml AND the `android.notification.channel_id` sent by
/// the backend FcmService. Sound + importance live here, not on individual
/// notifications, per Android 8+ rules.
const String _kReminderChannelId = 'ai_assistant_reminders';
const String _kReminderChannelName = 'Reminders';
const String _kReminderChannelDescription =
    'Alerts when a reminder you set is due.';

/// Wraps Firebase Cloud Messaging + flutter_local_notifications so:
///  - the OS notification permission is asked correctly on Android 13+
///  - a notification *channel* with sound exists before any push arrives
///  - foreground pushes show a heads-up notification (FCM only does this in bg)
///  - the device token is always sent to the backend, including on app restart
class FcmClientService {
  FcmClientService(this._ref);
  final Ref _ref;

  static final FlutterLocalNotificationsPlugin _local =
      FlutterLocalNotificationsPlugin();

  bool _initialized = false;

  Future<void> init() async {
    if (_initialized) return;
    _initialized = true;

    if (Firebase.apps.isEmpty) {
      debugPrint('Firebase not initialized — push notifications unavailable.');
      return;
    }

    await _setupLocalNotifications();

    final messaging = FirebaseMessaging.instance;
    final settings = await messaging.requestPermission(
      alert: true,
      badge: true,
      sound: true,
    );
    if (settings.authorizationStatus == AuthorizationStatus.denied) {
      debugPrint('User denied notification permission.');
      return;
    }

    // Foreground display: show the system tray + sound even when app is open.
    // (FCM only auto-displays when app is background/quit.)
    await FirebaseMessaging.instance.setForegroundNotificationPresentationOptions(
      alert: true,
      badge: true,
      sound: true,
    );

    final token = kIsWeb
        ? await messaging.getToken(vapidKey: kFcmVapidKey)
        : await messaging.getToken();
    if (token == null) {
      debugPrint('No FCM token available.');
      return;
    }

    await _registerToken(token);
    messaging.onTokenRefresh.listen(_registerToken);

    FirebaseMessaging.onMessage.listen(_handleForegroundMessage);
    FirebaseMessaging.onMessageOpenedApp.listen((message) {
      try {
        _ref.read(notificationListControllerProvider.notifier).refresh(silent: true);
      } catch (_) {}
      _routeFromData(message.data);
    });

    // App launched from a terminated state by tapping a notification.
    final initial = await messaging.getInitialMessage();
    if (initial != null) {
      // Delay so the router/auth gate is ready before we navigate.
      Future.delayed(const Duration(milliseconds: 600), () => _routeFromData(initial.data));
    }
  }

  Future<void> _setupLocalNotifications() async {
    if (kIsWeb) return;

    const android = AndroidInitializationSettings('@mipmap/ic_launcher');
    const ios = DarwinInitializationSettings(
      requestAlertPermission: true,
      requestBadgePermission: true,
      requestSoundPermission: true,
    );
    await _local.initialize(
      const InitializationSettings(android: android, iOS: ios),
      onDidReceiveNotificationResponse: _onNotificationResponse,
    );

    // Pre-create the channel so the very first notification has correct
    // sound/importance — channels can never be modified after creation on the
    // device, only deleted and recreated.
    final androidImpl = _local.resolvePlatformSpecificImplementation<
        AndroidFlutterLocalNotificationsPlugin>();
    await androidImpl?.createNotificationChannel(
      const AndroidNotificationChannel(
        _kReminderChannelId,
        _kReminderChannelName,
        description: _kReminderChannelDescription,
        importance: Importance.high,
        playSound: true,
        enableVibration: true,
      ),
    );
    // Explicit permission request (plugin handles Android 13+ POST_NOTIFICATIONS).
    await androidImpl?.requestNotificationsPermission();
  }

  Future<void> _handleForegroundMessage(RemoteMessage message) async {
    // Always refresh the in-app list so the bell badge updates.
    try {
      _ref.read(notificationListControllerProvider.notifier).refresh(silent: true);
    } catch (_) {}

    final notif = message.notification;
    if (notif == null || kIsWeb) return;

    // The backend's "actions" payload (e.g. "done|snooze:10|snooze:60" or
    // "yes|no|snooze:30") drives reply-from-the-shade buttons.
    final actions = _parseActions(message.data['actions'] as String?);
    final notificationId = message.data['notificationId'] as String?;

    await _local.show(
      message.hashCode,
      notif.title ?? 'Thrive.AI',
      notif.body ?? '',
      NotificationDetails(
        android: AndroidNotificationDetails(
          _kReminderChannelId,
          _kReminderChannelName,
          channelDescription: _kReminderChannelDescription,
          importance: Importance.high,
          priority: Priority.high,
          playSound: true,
          enableVibration: true,
          icon: '@mipmap/ic_launcher',
          actions: actions,
        ),
        iOS: const DarwinNotificationDetails(
          presentAlert: true,
          presentBadge: true,
          presentSound: true,
        ),
      ),
      // Payload carries the backend notification id so the action handler can
      // call POST /api/notification/{id}/action.
      payload: notificationId,
    );
  }

  /// Builds Android action buttons from the backend "actions" token list.
  /// Tokens: "done" | "yes" | "no" | "snooze:<minutes>".
  static List<AndroidNotificationAction> _parseActions(String? raw) {
    if (raw == null || raw.isEmpty) return const [];
    final result = <AndroidNotificationAction>[];
    for (final token in raw.split('|')) {
      final t = token.trim();
      if (t.isEmpty) continue;
      final label = _actionLabel(t);
      result.add(AndroidNotificationAction(
        t, // actionId — parsed back in _onNotificationResponse
        label,
        showsUserInterface: false,
        cancelNotification: true,
      ));
    }
    return result;
  }

  static String _actionLabel(String token) {
    if (token.startsWith('snooze:')) {
      final mins = int.tryParse(token.substring('snooze:'.length)) ?? 30;
      return mins >= 60 && mins % 60 == 0 ? '${mins ~/ 60} hr' : '$mins min';
    }
    switch (token) {
      case 'done':
        return 'Done';
      case 'yes':
        return 'Yes';
      case 'no':
        return 'No';
      default:
        return token;
    }
  }

  /// Handles an action-button tap (or notification body tap) on a locally
  /// displayed notification.
  void _onNotificationResponse(NotificationResponse response) {
    final actionId = response.actionId;
    final payload = response.payload;
    final notificationId = int.tryParse(payload ?? '');

    // Body tap (no actionId): just refresh the in-app list.
    if (actionId == null || actionId.isEmpty || notificationId == null) {
      try {
        _ref.read(notificationListControllerProvider.notifier).refresh(silent: true);
      } catch (_) {}
      return;
    }

    String action = actionId;
    int? snoozeMinutes;
    if (actionId.startsWith('snooze:')) {
      action = 'snooze';
      snoozeMinutes = int.tryParse(actionId.substring('snooze:'.length));
    }

    () async {
      try {
        await _ref.read(notificationRepoProvider).action(
              id: notificationId,
              action: action,
              snoozeMinutes: snoozeMinutes,
            );
      } catch (e) {
        debugPrint('Notification action failed: $e');
      }
      try {
        _ref.read(notificationListControllerProvider.notifier).refresh(silent: true);
      } catch (_) {}
    }();
  }

  /// Deep-links to the screen named in the notification's `route` data field
  /// (set by the backend per nudge kind / weekly report), refreshing the list.
  void _routeFromData(Map<String, dynamic> data) {
    try {
      _ref.read(notificationListControllerProvider.notifier).refresh(silent: true);
    } catch (_) {}
    final route = data['route'];
    if (route is String && route.isNotEmpty) {
      deepLinkTo(route);
    }
  }

  Future<void> _registerToken(String token) async {
    try {
      await _ref.read(notificationRepoProvider).registerDeviceToken(
            token: token,
            platform: _platformName(),
            deviceName: null,
          );
    } catch (e) {
      debugPrint('Failed to register FCM token with backend: $e');
    }
  }

  static String _platformName() {
    if (kIsWeb) return 'web';
    try {
      if (Platform.isAndroid) return 'android';
      if (Platform.isIOS) return 'ios';
      if (Platform.isWindows) return 'windows';
      if (Platform.isMacOS) return 'macos';
      if (Platform.isLinux) return 'linux';
    } catch (_) {}
    return 'unknown';
  }
}

final fcmClientServiceProvider =
    Provider<FcmClientService>((ref) => FcmClientService(ref));
