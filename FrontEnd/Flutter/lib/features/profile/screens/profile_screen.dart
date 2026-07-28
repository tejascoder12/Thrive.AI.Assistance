import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/providers.dart';
import '../../../shared/widgets/async_view.dart';
import '../../gamification/data/models/gamification_models.dart';
import '../../gamification/providers/gamification_providers.dart';
import '../data/models/profile_models.dart';
import '../providers/profile_providers.dart';

class ProfileScreen extends ConsumerWidget {
  const ProfileScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final profileAsync = ref.watch(profileProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Profile')),
      body: RefreshIndicator(
        onRefresh: () async {
          ref.invalidate(profileProvider);
          ref.invalidate(gamificationProvider);
        },
        child: AsyncView<ProfileModel>(
          value: profileAsync,
          onRetry: () => ref.invalidate(profileProvider),
          data: (p) => ListView(
            padding: const EdgeInsets.all(16),
            children: [
              _Header(profile: p),
              const SizedBox(height: 16),
              if (!p.isComplete) _CompleteProfileBanner(onEdit: () => _editProfile(context, ref, p)),
              _MetricsRow(profile: p),
              const SizedBox(height: 16),
              _GamificationSection(),
              const SizedBox(height: 16),
              _LinksSection(),
              const SizedBox(height: 24),
            ],
          ),
        ),
      ),
      floatingActionButton: profileAsync.maybeWhen(
        data: (p) => FloatingActionButton.extended(
          onPressed: () => _editProfile(context, ref, p),
          icon: const Icon(Icons.edit),
          label: const Text('Edit'),
        ),
        orElse: () => null,
      ),
    );
  }

  Future<void> _editProfile(BuildContext context, WidgetRef ref, ProfileModel p) async {
    final saved = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      builder: (_) => Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: _EditProfileForm(profile: p),
      ),
    );
    if (saved == true) {
      ref.invalidate(profileProvider);
      ref.invalidate(gamificationProvider);
    }
  }
}

class _Header extends StatelessWidget {
  const _Header({required this.profile});
  final ProfileModel profile;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final initial = profile.fullName.isNotEmpty ? profile.fullName[0].toUpperCase() : '?';
    return Row(
      children: [
        CircleAvatar(
          radius: 34,
          backgroundColor: cs.primaryContainer,
          child: Text(initial,
              style: TextStyle(fontSize: 30, fontWeight: FontWeight.bold, color: cs.onPrimaryContainer)),
        ),
        const SizedBox(width: 16),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(profile.fullName, style: Theme.of(context).textTheme.headlineSmall),
              Text(profile.email, style: Theme.of(context).textTheme.bodyMedium),
            ],
          ),
        ),
      ],
    );
  }
}

class _CompleteProfileBanner extends StatelessWidget {
  const _CompleteProfileBanner({required this.onEdit});
  final VoidCallback onEdit;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Card(
      color: cs.tertiaryContainer,
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Row(
          children: [
            Icon(Icons.info_outline, color: cs.onTertiaryContainer),
            const SizedBox(width: 12),
            Expanded(
              child: Text('Add your weight, height, age & gender for accurate calorie tracking.',
                  style: TextStyle(color: cs.onTertiaryContainer)),
            ),
            TextButton(onPressed: onEdit, child: const Text('Add')),
          ],
        ),
      ),
    );
  }
}

class _MetricsRow extends StatelessWidget {
  const _MetricsRow({required this.profile});
  final ProfileModel profile;

  @override
  Widget build(BuildContext context) {
    final cross = MediaQuery.sizeOf(context).width >= 600 ? 4 : 2;
    return GridView.count(
      shrinkWrap: true,
      physics: const NeverScrollableScrollPhysics(),
      crossAxisCount: cross,
      mainAxisSpacing: 12,
      crossAxisSpacing: 12,
      childAspectRatio: 1.35,
      children: [
        _MetricTile(icon: Icons.monitor_weight, label: 'Weight',
            value: profile.weightKg == null ? '—' : '${profile.weightKg!.toStringAsFixed(1)} kg'),
        _MetricTile(icon: Icons.height, label: 'Height',
            value: profile.heightCm == null ? '—' : '${profile.heightCm!.toStringAsFixed(0)} cm'),
        _MetricTile(icon: Icons.speed, label: 'BMI',
            value: profile.bmi == null ? '—' : '${profile.bmi}',
            sub: profile.bmiCategory),
        _MetricTile(icon: Icons.local_fire_department, label: 'BMR',
            value: profile.bmrCalories == null ? '—' : '${profile.bmrCalories}',
            sub: profile.bmrCalories == null ? null : 'kcal/day'),
      ],
    );
  }
}

class _MetricTile extends StatelessWidget {
  const _MetricTile({required this.icon, required this.label, required this.value, this.sub});
  final IconData icon;
  final String label;
  final String value;
  final String? sub;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Icon(icon, color: cs.primary, size: 22),
            const Spacer(),
            FittedBox(child: Text(value, style: Theme.of(context).textTheme.titleLarge)),
            Text(sub ?? label, style: Theme.of(context).textTheme.bodySmall),
          ],
        ),
      ),
    );
  }
}

class _GamificationSection extends ConsumerWidget {
  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final g = ref.watch(gamificationProvider);
    return g.when(
      loading: () => const Card(child: Padding(padding: EdgeInsets.all(24), child: Center(child: CircularProgressIndicator()))),
      error: (_, __) => const SizedBox.shrink(),
      data: (game) => Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          _LevelCard(game: game),
          const SizedBox(height: 12),
          Text('Streaks', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          SizedBox(
            height: 96,
            child: ListView.separated(
              scrollDirection: Axis.horizontal,
              itemCount: game.streaks.length,
              separatorBuilder: (_, __) => const SizedBox(width: 10),
              itemBuilder: (_, i) => _StreakCard(streak: game.streaks[i]),
            ),
          ),
          const SizedBox(height: 16),
          Row(
            children: [
              Text('Achievements', style: Theme.of(context).textTheme.titleMedium),
              const Spacer(),
              Text('${game.unlockedCount}/${game.achievements.length}',
                  style: Theme.of(context).textTheme.bodySmall),
            ],
          ),
          const SizedBox(height: 8),
          Wrap(
            spacing: 10,
            runSpacing: 10,
            children: game.achievements.map((a) => _Badge(a: a)).toList(),
          ),
        ],
      ),
    );
  }
}

class _LevelCard extends StatelessWidget {
  const _LevelCard({required this.game});
  final Gamification game;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Row(
          children: [
            CircleAvatar(
              radius: 26,
              backgroundColor: cs.primary,
              child: Text('${game.level}',
                  style: TextStyle(color: cs.onPrimary, fontWeight: FontWeight.bold, fontSize: 20)),
            ),
            const SizedBox(width: 16),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Level ${game.level}', style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 6),
                  ClipRRect(
                    borderRadius: BorderRadius.circular(4),
                    child: LinearProgressIndicator(value: game.levelProgress, minHeight: 8),
                  ),
                  const SizedBox(height: 4),
                  Text('${game.xpIntoLevel}/${game.xpForNextLevel} XP to next level',
                      style: Theme.of(context).textTheme.bodySmall),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _StreakCard extends StatelessWidget {
  const _StreakCard({required this.streak});
  final StreakInfo streak;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Container(
      width: 130,
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: streak.activeToday ? cs.primaryContainer : cs.surfaceContainerHighest,
        borderRadius: BorderRadius.circular(14),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(children: [
            Text('🔥', style: TextStyle(fontSize: 18, color: streak.activeToday ? null : cs.outline)),
            const SizedBox(width: 4),
            Text('${streak.current}d',
                style: Theme.of(context).textTheme.titleLarge?.copyWith(
                    color: streak.activeToday ? cs.onPrimaryContainer : null)),
          ]),
          const Spacer(),
          Text(streak.label, maxLines: 2, overflow: TextOverflow.ellipsis,
              style: Theme.of(context).textTheme.bodySmall),
          Text('Best: ${streak.longest}d', style: Theme.of(context).textTheme.labelSmall),
        ],
      ),
    );
  }
}

class _Badge extends StatelessWidget {
  const _Badge({required this.a});
  final Achievement a;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Tooltip(
      message: '${a.description}${a.unlocked ? "" : " (${a.progress}%)"}',
      child: Opacity(
        opacity: a.unlocked ? 1 : 0.4,
        child: Container(
          width: 92,
          padding: const EdgeInsets.symmetric(vertical: 10, horizontal: 6),
          decoration: BoxDecoration(
            color: a.unlocked ? cs.secondaryContainer : cs.surfaceContainerHighest,
            borderRadius: BorderRadius.circular(12),
          ),
          child: Column(
            children: [
              Text(a.icon, style: const TextStyle(fontSize: 26)),
              const SizedBox(height: 4),
              Text(a.title, textAlign: TextAlign.center, maxLines: 2, overflow: TextOverflow.ellipsis,
                  style: Theme.of(context).textTheme.labelSmall),
            ],
          ),
        ),
      ),
    );
  }
}

class _LinksSection extends StatelessWidget {
  @override
  Widget build(BuildContext context) {
    return Card(
      child: Column(
        children: [
          ListTile(
            leading: const Icon(Icons.flag),
            title: const Text('My Goals'),
            trailing: const Icon(Icons.chevron_right),
            onTap: () => context.go('/goals'),
          ),
          const Divider(height: 1),
          ListTile(
            leading: const Icon(Icons.insights),
            title: const Text('Analytics'),
            trailing: const Icon(Icons.chevron_right),
            onTap: () => context.go('/analytics'),
          ),
          const Divider(height: 1),
          ListTile(
            leading: const Icon(Icons.calendar_month),
            title: const Text('Weekly Report'),
            trailing: const Icon(Icons.chevron_right),
            onTap: () => context.go('/reports/weekly'),
          ),
        ],
      ),
    );
  }
}

class _EditProfileForm extends ConsumerStatefulWidget {
  const _EditProfileForm({required this.profile});
  final ProfileModel profile;

  @override
  ConsumerState<_EditProfileForm> createState() => _EditProfileFormState();
}

class _EditProfileFormState extends ConsumerState<_EditProfileForm> {
  late final TextEditingController _weight;
  late final TextEditingController _height;
  late final TextEditingController _age;
  String? _gender;
  bool _saving = false;

  @override
  void initState() {
    super.initState();
    _weight = TextEditingController(text: widget.profile.weightKg?.toString() ?? '');
    _height = TextEditingController(text: widget.profile.heightCm?.toString() ?? '');
    _age = TextEditingController(text: widget.profile.age?.toString() ?? '');
    _gender = widget.profile.gender;
  }

  @override
  void dispose() {
    _weight.dispose();
    _height.dispose();
    _age.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      await ref.read(profileRepoProvider).update(
            weightKg: double.tryParse(_weight.text),
            heightCm: double.tryParse(_height.text),
            age: int.tryParse(_age.text),
            gender: _gender,
          );
      if (mounted) Navigator.of(context).pop(true);
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
        setState(() => _saving = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 24),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Center(
            child: Container(width: 40, height: 4,
              decoration: BoxDecoration(color: Theme.of(context).colorScheme.outlineVariant,
                  borderRadius: BorderRadius.circular(2))),
          ),
          const SizedBox(height: 16),
          Text('Edit profile', style: Theme.of(context).textTheme.titleLarge),
          const SizedBox(height: 16),
          Row(children: [
            Expanded(child: TextField(controller: _weight, keyboardType: TextInputType.number,
                decoration: const InputDecoration(labelText: 'Weight (kg)'))),
            const SizedBox(width: 12),
            Expanded(child: TextField(controller: _height, keyboardType: TextInputType.number,
                decoration: const InputDecoration(labelText: 'Height (cm)'))),
          ]),
          const SizedBox(height: 12),
          Row(children: [
            Expanded(child: TextField(controller: _age, keyboardType: TextInputType.number,
                decoration: const InputDecoration(labelText: 'Age'))),
            const SizedBox(width: 12),
            Expanded(
              child: DropdownButtonFormField<String>(
                value: _gender,
                decoration: const InputDecoration(labelText: 'Gender'),
                items: const [
                  DropdownMenuItem(value: 'male', child: Text('Male')),
                  DropdownMenuItem(value: 'female', child: Text('Female')),
                  DropdownMenuItem(value: 'other', child: Text('Other')),
                ],
                onChanged: (v) => setState(() => _gender = v),
              ),
            ),
          ]),
          const SizedBox(height: 20),
          FilledButton(
            onPressed: _saving ? null : _save,
            child: _saving
                ? const SizedBox(height: 18, width: 18, child: CircularProgressIndicator(strokeWidth: 2))
                : const Text('Save'),
          ),
        ],
      ),
    );
  }
}
