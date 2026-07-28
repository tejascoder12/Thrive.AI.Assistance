import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/gamification_models.dart';

final gamificationProvider = FutureProvider.autoDispose<Gamification>((ref) async {
  return ref.read(gamificationRepoProvider).get();
});
