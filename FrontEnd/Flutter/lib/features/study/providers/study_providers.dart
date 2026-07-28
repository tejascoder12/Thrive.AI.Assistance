import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/study_models.dart';

final studyAnalyticsProvider =
    FutureProvider.autoDispose<StudyAnalytics>((ref) async {
  return ref.read(studyRepoProvider).getAnalytics();
});

final studySessionsProvider =
    FutureProvider.autoDispose<List<StudySession>>((ref) async {
  return ref.read(studyRepoProvider).listSessions();
});

final studyRecommendationProvider =
    FutureProvider.autoDispose<StudyRecommendation>((ref) async {
  return ref.read(studyRepoProvider).getRecommendation();
});
