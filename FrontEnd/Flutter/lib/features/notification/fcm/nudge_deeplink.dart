import 'package:flutter_riverpod/flutter_riverpod.dart';

/// One-shot signal: "open the assistant with this text in the input box".
/// Set by the FCM notification tap handler and the action-button "Log it"
/// handler; consumed by [AssistantScreen] on its next build.
///
/// We use a plain string + a counter so two consecutive nudges with the same
/// prefill text still trigger a refresh (counter goes up, listener fires).
class NudgeDeepLink {
  const NudgeDeepLink({required this.prefillText, required this.seq, this.nudgeKind});
  final String prefillText;
  final String? nudgeKind;
  final int seq;

  bool get isEmpty => prefillText.isEmpty;
  static const empty = NudgeDeepLink(prefillText: '', seq: 0);
}

class NudgeDeepLinkController extends StateNotifier<NudgeDeepLink> {
  NudgeDeepLinkController() : super(NudgeDeepLink.empty);
  int _seq = 0;

  void fire({required String prefillText, String? nudgeKind}) {
    _seq++;
    state = NudgeDeepLink(prefillText: prefillText, nudgeKind: nudgeKind, seq: _seq);
  }

  void clear() {
    state = NudgeDeepLink.empty;
  }
}

final nudgeDeepLinkProvider =
    StateNotifierProvider<NudgeDeepLinkController, NudgeDeepLink>(
  (ref) => NudgeDeepLinkController(),
);
