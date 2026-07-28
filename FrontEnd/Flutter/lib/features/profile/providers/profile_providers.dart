import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/profile_models.dart';

final profileProvider = FutureProvider.autoDispose<ProfileModel>((ref) async {
  return ref.read(profileRepoProvider).get();
});
