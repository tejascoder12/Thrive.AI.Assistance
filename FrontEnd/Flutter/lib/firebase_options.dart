// Firebase per-platform options for ai-assistant-ed44f.
//
// Web + Android values come from Firebase Console; safe to ship in clients
// (these are public identifiers). They CAN and SHOULD be restricted in
// Google Cloud Console -> APIs & Services -> Credentials:
//   * Web API key -> restrict to HTTP referrers of your domains
//   * Android API key -> restrict to Android apps with package + SHA-1
//
// Do NOT add the service-account JSON here. That belongs only on the backend
// at AIAssistant.API/fcm-service-account.json.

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
    apiKey: 'AIzaSyB7CFkC9IQPmFtPipT2q-vx178mBM_aep8',
    appId: '1:656813489740:web:b39a9969382bcb3ffa3ee9',
    messagingSenderId: '656813489740',
    projectId: 'ai-assistant-ed44f',
    authDomain: 'ai-assistant-ed44f.firebaseapp.com',
    storageBucket: 'ai-assistant-ed44f.firebasestorage.app',
    measurementId: 'G-15WRNCT03N',
  );

  static const FirebaseOptions android = FirebaseOptions(
    apiKey: 'AIzaSyAvY3xJRQmA7RNVY04x2JHzKYt8Ivavllo',
    appId: '1:656813489740:android:1a1bc6ddcc57782efa3ee9',
    messagingSenderId: '656813489740',
    projectId: 'ai-assistant-ed44f',
    storageBucket: 'ai-assistant-ed44f.firebasestorage.app',
  );
}

/// VAPID public key for web push (from Firebase Console -> Cloud Messaging
/// -> Web Push certificates). Passed to FirebaseMessaging.getToken(vapidKey:)
/// on web only.
const String kFcmVapidKey =
    'BMLBTuTPsxNghiYF5fgrTcNpvFuZKaA_TaWwS2OM9J012toOsjKC--R4_bd42o_3YGNfcqfStFzxxVSkjHPJrHg';
