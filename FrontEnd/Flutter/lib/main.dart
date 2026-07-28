import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import 'app/app.dart';
import 'firebase_options.dart';

void main() async {
  WidgetsFlutterBinding.ensureInitialized();

  // Firebase init must run before any UI that might use messaging.
  // Wrapped in try/catch so a misconfigured Firebase never blocks the app
  // (in-app polling still works without push).
  try {
    await Firebase.initializeApp(options: DefaultFirebaseOptions.currentPlatform);
  } catch (e) {
    debugPrint('Firebase.initializeApp failed: $e (push notifications disabled).');
  }

  runApp(const ProviderScope(child: AIAssistantApp()));
}
