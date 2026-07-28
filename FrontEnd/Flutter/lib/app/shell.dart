import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../features/auth/providers/auth_providers.dart';
import '../features/notification/widgets/notification_bell.dart';

class AppShell extends ConsumerWidget {
  const AppShell({required this.child, super.key});

  final Widget child;

  static const _tabs = [
    _TabSpec('/', Icons.dashboard_outlined, Icons.dashboard, 'Dashboard'),
    _TabSpec('/assistant', Icons.auto_awesome_outlined, Icons.auto_awesome, 'AI'),
    _TabSpec('/activity', Icons.timeline_outlined, Icons.timeline, 'Activity'),
    _TabSpec('/study', Icons.menu_book_outlined, Icons.menu_book, 'Study'),
    _TabSpec('/health', Icons.favorite_outline, Icons.favorite, 'Health'),
    _TabSpec('/food', Icons.restaurant_outlined, Icons.restaurant, 'Food'),
    _TabSpec('/analytics', Icons.insights_outlined, Icons.insights, 'Analytics'),
    _TabSpec('/goals', Icons.flag_outlined, Icons.flag, 'Goals'),
    _TabSpec('/reminder', Icons.notifications_outlined, Icons.notifications, 'Reminder'),
  ];

  int _indexFor(String location) {
    for (var i = _tabs.length - 1; i >= 0; i--) {
      final r = _tabs[i].route;
      if (r == '/' ? location == '/' : location.startsWith(r)) return i;
    }
    return 0;
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final location = GoRouterState.of(context).uri.toString();
    final selected = _indexFor(location);
    final wide = MediaQuery.sizeOf(context).width >= 900;
    final user = ref.watch(authControllerProvider).user;

    void goTab(int i) => context.go(_tabs[i].route);

    if (wide) {
      return Scaffold(
        appBar: _topBar(context, ref, user?.fullName),
        body: Row(
          children: [
            NavigationRail(
              selectedIndex: selected,
              onDestinationSelected: goTab,
              labelType: NavigationRailLabelType.all,
              destinations: _tabs
                  .map((t) => NavigationRailDestination(
                        icon: Icon(t.icon),
                        selectedIcon: Icon(t.selectedIcon),
                        label: Text(t.label),
                      ))
                  .toList(),
            ),
            const VerticalDivider(width: 1),
            Expanded(child: child),
          ],
        ),
      );
    }

    return Scaffold(
      appBar: _topBar(context, ref, user?.fullName),
      body: child,
      bottomNavigationBar: _ScrollableBottomNav(
        tabs: _tabs,
        selectedIndex: selected,
        onSelect: goTab,
      ),
    );
  }

  PreferredSizeWidget _topBar(BuildContext context, WidgetRef ref, String? name) {
    final cs = Theme.of(context).colorScheme;
    final initial = (name?.isNotEmpty ?? false) ? name![0].toUpperCase() : '?';
    return AppBar(
      leading: Padding(
        padding: const EdgeInsets.only(left: 8),
        child: IconButton(
          tooltip: 'Profile',
          onPressed: () => context.go('/profile'),
          icon: CircleAvatar(
            radius: 16,
            backgroundColor: cs.primaryContainer,
            child: Text(initial,
                style: TextStyle(fontSize: 15, fontWeight: FontWeight.bold, color: cs.onPrimaryContainer)),
          ),
        ),
      ),
      title: Text(name == null ? 'Thrive.AI' : 'Hi, ${name.split(' ').first}'),
      actions: [
        const NotificationBell(),
        IconButton(
          icon: const Icon(Icons.logout),
          tooltip: 'Logout',
          onPressed: () async {
            await ref.read(authControllerProvider.notifier).logout();
            if (context.mounted) context.go('/login');
          },
        ),
      ],
    );
  }
}

class _TabSpec {
  const _TabSpec(this.route, this.icon, this.selectedIcon, this.label);
  final String route;
  final IconData icon;
  final IconData selectedIcon;
  final String label;
}

/// Horizontally scrollable bottom navigation. Each item is a fixed-width
/// pill — selected items render with a filled accent background, others stay
/// icon-only. The selected tab auto-scrolls into view on every change so a
/// user landing on a route deep in the strip immediately sees it.
class _ScrollableBottomNav extends StatefulWidget {
  const _ScrollableBottomNav({
    required this.tabs,
    required this.selectedIndex,
    required this.onSelect,
  });

  final List<_TabSpec> tabs;
  final int selectedIndex;
  final ValueChanged<int> onSelect;

  @override
  State<_ScrollableBottomNav> createState() => _ScrollableBottomNavState();
}

class _ScrollableBottomNavState extends State<_ScrollableBottomNav> {
  static const double _itemWidth = 92; // selected pill — wide enough for label
  static const double _iconOnlyWidth = 56;
  static const double _gap = 6;
  static const double _hPad = 12;

  final _scroll = ScrollController();

  @override
  void didUpdateWidget(covariant _ScrollableBottomNav old) {
    super.didUpdateWidget(old);
    if (old.selectedIndex != widget.selectedIndex) {
      WidgetsBinding.instance.addPostFrameCallback((_) => _scrollToSelected());
    }
  }

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => _scrollToSelected());
  }

  void _scrollToSelected() {
    if (!_scroll.hasClients) return;
    // Approximate offset of selected pill: each prior item is icon-only width
    // + gap, selected itself is the wider pill.
    final i = widget.selectedIndex;
    final preceding = i * (_iconOnlyWidth + _gap);
    final viewport = _scroll.position.viewportDimension;
    final selectedCenter = preceding + (_itemWidth / 2) + _hPad;
    final target = (selectedCenter - viewport / 2)
        .clamp(0.0, _scroll.position.maxScrollExtent);
    _scroll.animateTo(target,
        duration: const Duration(milliseconds: 280), curve: Curves.easeOut);
  }

  @override
  void dispose() {
    _scroll.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final accent = theme.colorScheme.primary;
    final inactive = theme.colorScheme.onSurface.withValues(alpha: 0.65);

    return SafeArea(
      top: false,
      child: Container(
        decoration: BoxDecoration(
          color: theme.colorScheme.surface,
          border: Border(
            top: BorderSide(
              color: theme.dividerColor.withValues(alpha: 0.5),
              width: 0.5,
            ),
          ),
          boxShadow: [
            BoxShadow(
              color: Colors.black.withValues(alpha: 0.05),
              blurRadius: 8,
              offset: const Offset(0, -2),
            ),
          ],
        ),
        child: SizedBox(
          height: 64,
          child: ListView.separated(
            controller: _scroll,
            scrollDirection: Axis.horizontal,
            padding: const EdgeInsets.symmetric(horizontal: _hPad, vertical: 8),
            itemCount: widget.tabs.length,
            separatorBuilder: (_, __) => const SizedBox(width: _gap),
            itemBuilder: (context, i) {
              final t = widget.tabs[i];
              final isSelected = i == widget.selectedIndex;
              return _NavPill(
                icon: isSelected ? t.selectedIcon : t.icon,
                label: t.label,
                isSelected: isSelected,
                width: isSelected ? _itemWidth : _iconOnlyWidth,
                accent: accent,
                inactive: inactive,
                onTap: () => widget.onSelect(i),
              );
            },
          ),
        ),
      ),
    );
  }
}

class _NavPill extends StatelessWidget {
  const _NavPill({
    required this.icon,
    required this.label,
    required this.isSelected,
    required this.width,
    required this.accent,
    required this.inactive,
    required this.onTap,
  });

  final IconData icon;
  final String label;
  final bool isSelected;
  final double width;
  final Color accent;
  final Color inactive;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return AnimatedContainer(
      duration: const Duration(milliseconds: 200),
      curve: Curves.easeOut,
      width: width,
      decoration: BoxDecoration(
        color: isSelected ? accent.withValues(alpha: 0.14) : Colors.transparent,
        borderRadius: BorderRadius.circular(24),
      ),
      child: Material(
        color: Colors.transparent,
        child: InkWell(
          onTap: onTap,
          borderRadius: BorderRadius.circular(24),
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 10),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                Icon(icon, size: 22, color: isSelected ? accent : inactive),
                if (isSelected) ...[
                  const SizedBox(width: 6),
                  Flexible(
                    child: Text(
                      label,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: TextStyle(
                        color: accent,
                        fontWeight: FontWeight.w600,
                        fontSize: 13,
                      ),
                    ),
                  ),
                ],
              ],
            ),
          ),
        ),
      ),
    );
  }
}
