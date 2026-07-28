import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/constants/app_constants.dart';
import '../../../core/providers.dart';
import '../data/models/dashboard_models.dart';

/// AsyncNotifier-style controller that auto-polls the backend so the
/// dashboard always shows fresh data.
class DashboardController extends StateNotifier<AsyncValue<DashboardData>> {
  DashboardController(this._ref) : super(const AsyncValue.loading()) {
    refresh();
    _timer = Timer.periodic(AppConstants.dashboardPollInterval, (_) => refresh(silent: true));
  }

  final Ref _ref;
  Timer? _timer;

  Future<void> refresh({bool silent = false}) async {
    if (!silent) state = const AsyncValue.loading();
    try {
      final data = await _ref.read(dashboardRepoProvider).get();
      state = AsyncValue.data(data);
    } catch (e, st) {
      if (!silent || state is! AsyncData) {
        state = AsyncValue.error(e, st);
      }
    }
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }
}

final dashboardControllerProvider =
    StateNotifierProvider.autoDispose<DashboardController, AsyncValue<DashboardData>>(
        (ref) => DashboardController(ref));
