// Firebase per-platform options for ai-assistant-ed44f.
//
// Web + Android values come from Firebase Console; safe to ship in clients
// (these are public identifiers). They CAN and SHOULD be restricted in
// Google Cloud Console -> APIs & Services -> Credentials:
//   * Web API key -> restrict to HTTP referrers of your domains
//   * Android API key -> restrict to Android apps with package + SHA-1
//
// Do NOT add the service-account JSON here. That belongs only on the backend
// at AIAssistant.API/service-account.json.

import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/foundation.dart' show defaultTargetPlatform, kIsWeb, TargetPlatform;

class DefaultFirebaseOptions {
  DefaultFirebaseOptions._();

  static FirebaseOptions get currentPlatform {
    if (kIsWeb) return web;
    switch (defaultTargetPlatform) {
      case TargetPlatform.android:
        return android;
      default:
        throw UnsupportedError(
          'Firebase is configured for web + android only. '
          'Windows/macOS/Linux/iOS clients use in-app polling (see NotificationListController).',
        );
    }
  }

  static const FirebaseOptions web = FirebaseOptions(
    apiKey: 'put you api key',
    appId: 'api id',
    messagingSenderId: 'id',
    projectId: 'ai-assistant-ed44f',
    authDomain: 'ai-assistant-ed44f.firebaseapp.com',
    storageBucket: '',
    measurementId: 'G-15WRNCT03N',
  );

  static const FirebaseOptions android = FirebaseOptions(
    apiKey: 'api key',
    appId: '',
    messagingSenderId: '656813489740',
    projectId: 'ai-assistant-ed44f',
    storageBucket: 'ai-assistant-ed44f.firebasestorage.app',
  );
}

/// VAPID public key for web push (from Firebase Console -> Cloud Messaging
/// -> Web Push certificates). Passed to FirebaseMessaging.getToken(vapidKey:)
/// on web only.
const String kFcmVapidKey =
    '';
