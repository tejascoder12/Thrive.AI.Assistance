import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../../../shared/widgets/async_view.dart';
import '../data/models/goal_models.dart';
import '../providers/goal_providers.dart';

class GoalsScreen extends ConsumerWidget {
  const GoalsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final goals = ref.watch(goalProgressProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('My Goals')),
      body: RefreshIndicator(
        onRefresh: () async => ref.invalidate(goalProgressProvider),
        child: AsyncView<List<GoalProgress>>(
          value: goals,
          onRetry: () => ref.invalidate(goalProgressProvider),
          data: (list) {
            if (list.isEmpty) {
              return ListView(children: [
                const SizedBox(height: 80),
                EmptyState(
                  icon: Icons.flag_outlined,
                  message: 'No goals yet.\nTap + to set one, or just tell the AI\n"my goal is to run 20 km a week".',
                  actionLabel: 'Add goal',
                  onAction: () => _addGoal(context, ref),
                ),
              ]);
            }
            return ListView(
              padding: const EdgeInsets.all(16),
              children: [for (final g in list) _GoalCard(goal: g, onDelete: () => _delete(context, ref, g.goalId))],
            );
          },
        ),
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _addGoal(context, ref),
        icon: const Icon(Icons.add),
        label: const Text('Add goal'),
      ),
    );
  }

  Future<void> _delete(BuildContext context, WidgetRef ref, int id) async {
    await ref.read(goalRepoProvider).delete(id);
    ref.invalidate(goalProgressProvider);
  }

  Future<void> _addGoal(BuildContext context, WidgetRef ref) async {
    final added = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      builder: (_) => Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: const _AddGoalForm(),
      ),
    );
    if (added == true) ref.invalidate(goalProgressProvider);
  }
}

class _GoalCard extends StatelessWidget {
  const _GoalCard({required this.goal, required this.onDelete});
  final GoalProgress goal;
  final VoidCallback onDelete;

  IconData get _icon => switch (goal.category) {
        'study' => Icons.menu_book,
        'run' => Icons.directions_run,
        'walk' => Icons.directions_walk,
        'exercise' => Icons.fitness_center,
        'sleep' => Icons.bedtime,
        'water' => Icons.water_drop,
        'weight' => Icons.monitor_weight,
        'food' || 'calories' => Icons.restaurant,
        _ => Icons.flag,
      };

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final pct = goal.percentComplete / 100;
    final done = goal.percentComplete >= 100;
    String fmt(double v) => v.toStringAsFixed(v % 1 == 0 ? 0 : 1);

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                CircleAvatar(
                  backgroundColor: done ? Colors.green.withValues(alpha: 0.2) : cs.primaryContainer,
                  child: Icon(_icon, color: done ? Colors.green : cs.onPrimaryContainer),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('${goal.category[0].toUpperCase()}${goal.category.substring(1)} goal',
                          style: Theme.of(context).textTheme.titleMedium),
                      Text('${fmt(goal.currentValue)} / ${fmt(goal.targetValue)} ${goal.unit} · ${goal.period}',
                          style: Theme.of(context).textTheme.bodySmall),
                    ],
                  ),
                ),
                Text('${goal.percentComplete}%',
                    style: Theme.of(context).textTheme.titleMedium?.copyWith(
                        color: done ? Colors.green : cs.primary)),
                IconButton(icon: const Icon(Icons.delete_outline), onPressed: onDelete),
              ],
            ),
            const SizedBox(height: 8),
            ClipRRect(
              borderRadius: BorderRadius.circular(6),
              child: LinearProgressIndicator(
                value: pct.clamp(0, 1),
                minHeight: 10,
                backgroundColor: cs.surfaceContainerHighest,
                color: done ? Colors.green : cs.primary,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _AddGoalForm extends ConsumerStatefulWidget {
  const _AddGoalForm();

  @override
  ConsumerState<_AddGoalForm> createState() => _AddGoalFormState();
}

class _AddGoalFormState extends ConsumerState<_AddGoalForm> {
  String _category = 'study';
  String _period = 'daily';
  final _target = TextEditingController();
  bool _saving = false;

  // category -> default unit
  static const _units = {
    'study': 'minutes', 'run': 'km', 'walk': 'km', 'exercise': 'minutes',
    'sleep': 'hours', 'water': 'glasses', 'food': 'calories', 'calories': 'calories',
    'weight': 'kg',
  };

  @override
  void dispose() {
    _target.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    final target = double.tryParse(_target.text);
    if (target == null || target <= 0) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Enter a valid target')));
      return;
    }
    setState(() => _saving = true);
    try {
      await ref.read(goalRepoProvider).create(
            category: _category,
            targetValue: target,
            unit: _units[_category] ?? 'minutes',
            period: _period,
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
          Center(child: Container(width: 40, height: 4,
              decoration: BoxDecoration(color: Theme.of(context).colorScheme.outlineVariant,
                  borderRadius: BorderRadius.circular(2)))),
          const SizedBox(height: 16),
          Text('New goal', style: Theme.of(context).textTheme.titleLarge),
          const SizedBox(height: 16),
          DropdownButtonFormField<String>(
            initialValue: _category,
            decoration: const InputDecoration(labelText: 'Category'),
            items: _units.keys
                .map((c) => DropdownMenuItem(value: c, child: Text('${c[0].toUpperCase()}${c.substring(1)}')))
                .toList(),
            onChanged: (v) => setState(() => _category = v ?? 'study'),
          ),
          const SizedBox(height: 12),
          Row(children: [
            Expanded(
              child: TextField(
                controller: _target,
                keyboardType: TextInputType.number,
                decoration: InputDecoration(labelText: 'Target (${_units[_category]})'),
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: DropdownButtonFormField<String>(
                initialValue: _period,
                decoration: const InputDecoration(labelText: 'Period'),
                items: const [
                  DropdownMenuItem(value: 'daily', child: Text('Daily')),
                  DropdownMenuItem(value: 'weekly', child: Text('Weekly')),
                ],
                onChanged: (v) => setState(() => _period = v ?? 'daily'),
              ),
            ),
          ]),
          const SizedBox(height: 20),
          FilledButton(
            onPressed: _saving ? null : _save,
            child: _saving
                ? const SizedBox(height: 18, width: 18, child: CircularProgressIndicator(strokeWidth: 2))
                : const Text('Save goal'),
          ),
        ],
      ),
    );
  }
}
