import 'package:fl_chart/fl_chart.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/providers.dart';
import '../../../shared/widgets/async_view.dart';
import '../../../shared/widgets/stat_card.dart';
import '../data/models/food_models.dart';
import '../providers/food_providers.dart';

class FoodScreen extends ConsumerWidget {
  const FoodScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final logs = ref.watch(foodLogsProvider);
    final summary = ref.watch(nutritionSummaryProvider);
    final rec = ref.watch(foodRecommendationProvider);

    return Scaffold(
      body: RefreshIndicator(
        onRefresh: () async {
          ref.invalidate(foodLogsProvider);
          ref.invalidate(nutritionSummaryProvider);
          ref.invalidate(foodRecommendationProvider);
        },
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            AsyncView<FoodRecommendation>(
              value: rec,
              data: (r) => Card(
                color: Theme.of(context).colorScheme.primaryContainer,
                child: ListTile(
                  leading: Icon(Icons.restaurant,
                      color: Theme.of(context).colorScheme.onPrimaryContainer),
                  title: Text(r.message),
                ),
              ),
            ),
            const SizedBox(height: 12),
            AsyncView<NutritionSummary>(
              value: summary,
              onRetry: () => ref.invalidate(nutritionSummaryProvider),
              data: (s) => Column(
                children: [
                  GridView.count(
                    shrinkWrap: true,
                    physics: const NeverScrollableScrollPhysics(),
                    crossAxisCount: MediaQuery.sizeOf(context).width >= 700 ? 3 : 2,
                    mainAxisSpacing: 12,
                    crossAxisSpacing: 12,
                    childAspectRatio: 1.6,
                    children: [
                      StatCard(title: 'Calories / 7d', value: '${s.totalCalories}'),
                      StatCard(title: 'Junk items', value: '${s.junkCount}'),
                      StatCard(title: 'Healthy items', value: '${s.healthyCount}'),
                    ],
                  ),
                  if (s.caloriesByMeal.isNotEmpty) ...[
                    const SizedBox(height: 16),
                    Text('Calories by meal', style: Theme.of(context).textTheme.titleMedium),
                    const SizedBox(height: 8),
                    SizedBox(height: 220, child: _MealPie(summary: s)),
                  ],
                ],
              ),
            ),
            const SizedBox(height: 20),
            Text('Recent logs', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            AsyncView<List<FoodEntry>>(
              value: logs,
              data: (list) => list.isEmpty
                  ? const EmptyState(icon: Icons.restaurant, message: 'No food logged yet.')
                  : Column(
                      children: list
                          .take(20)
                          .map((f) => Card(
                                child: ListTile(
                                  leading: CircleAvatar(
                                    backgroundColor: f.isJunk
                                        ? Theme.of(context).colorScheme.errorContainer
                                        : Theme.of(context).colorScheme.tertiaryContainer,
                                    child: Icon(f.isJunk ? Icons.warning : Icons.eco),
                                  ),
                                  title: Text(f.foodName),
                                  subtitle: Text('${f.mealType} • ${DateFormat('MMM d, h:mm a').format(f.loggedAt.toLocal())}'),
                                  trailing: Text('${f.calories} kcal'),
                                ),
                              ))
                          .toList(),
                    ),
            ),
          ],
        ),
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _showAdd(context, ref),
        icon: const Icon(Icons.add),
        label: const Text('Log food'),
      ),
    );
  }

  void _showAdd(BuildContext context, WidgetRef ref) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      builder: (_) => Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: _FoodForm(onSaved: () {
          ref.invalidate(foodLogsProvider);
          ref.invalidate(nutritionSummaryProvider);
          ref.invalidate(foodRecommendationProvider);
        }),
      ),
    );
  }
}

class _MealPie extends StatelessWidget {
  const _MealPie({required this.summary});
  final NutritionSummary summary;

  @override
  Widget build(BuildContext context) {
    final palette = [
      Theme.of(context).colorScheme.primary,
      Theme.of(context).colorScheme.tertiary,
      Theme.of(context).colorScheme.secondary,
      Theme.of(context).colorScheme.error,
    ];
    final entries = summary.caloriesByMeal.entries.toList();
    final total = entries.fold<int>(0, (s, e) => s + e.value);
    if (total == 0) return const SizedBox.shrink();

    return Row(
      children: [
        Expanded(
          child: PieChart(
            PieChartData(
              sections: [
                for (var i = 0; i < entries.length; i++)
                  PieChartSectionData(
                    color: palette[i % palette.length],
                    value: entries[i].value.toDouble(),
                    title: '${((entries[i].value / total) * 100).round()}%',
                    radius: 60,
                    titleStyle: const TextStyle(
                        color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                  ),
              ],
              centerSpaceRadius: 32,
            ),
          ),
        ),
        const SizedBox(width: 12),
        Expanded(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              for (var i = 0; i < entries.length; i++)
                Padding(
                  padding: const EdgeInsets.symmetric(vertical: 4),
                  child: Row(
                    children: [
                      Container(width: 12, height: 12, color: palette[i % palette.length]),
                      const SizedBox(width: 8),
                      Expanded(child: Text(entries[i].key, overflow: TextOverflow.ellipsis)),
                      Text('${entries[i].value}'),
                    ],
                  ),
                ),
            ],
          ),
        ),
      ],
    );
  }
}

class _FoodForm extends ConsumerStatefulWidget {
  const _FoodForm({required this.onSaved});
  final VoidCallback onSaved;

  @override
  ConsumerState<_FoodForm> createState() => _FoodFormState();
}

class _FoodFormState extends ConsumerState<_FoodForm> {
  final _form = GlobalKey<FormState>();
  final _name = TextEditingController();
  final _calories = TextEditingController();
  int _quantity = 1;
  String _meal = 'snack';
  bool? _isJunk;
  bool _saving = false;

  @override
  void dispose() {
    _name.dispose();
    _calories.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    setState(() => _saving = true);
    try {
      await ref.read(foodRepoProvider).log(
            foodName: _name.text.trim(),
            quantity: _quantity,
            mealType: _meal,
            calories: int.tryParse(_calories.text) ?? 0,
            isJunk: _isJunk,
          );
      if (!mounted) return;
      Navigator.of(context).pop();
      widget.onSaved();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
      }
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 16),
      child: Form(
        key: _form,
        child: SingleChildScrollView(
          child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Center(
              child: Container(
                width: 40,
                height: 4,
                decoration: BoxDecoration(
                  color: Theme.of(context).colorScheme.outlineVariant,
                  borderRadius: BorderRadius.circular(2),
                ),
              ),
            ),
            const SizedBox(height: 12),
            Text('Log food', style: Theme.of(context).textTheme.titleLarge),
            const SizedBox(height: 16),
            TextFormField(
              controller: _name,
              decoration: const InputDecoration(labelText: 'Food name *'),
              validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
            ),
            const SizedBox(height: 12),
            Row(
              children: [
                Expanded(
                  child: DropdownButtonFormField<String>(
                    value: _meal,
                    decoration: const InputDecoration(labelText: 'Meal'),
                    items: const [
                      DropdownMenuItem(value: 'breakfast', child: Text('breakfast')),
                      DropdownMenuItem(value: 'lunch', child: Text('lunch')),
                      DropdownMenuItem(value: 'dinner', child: Text('dinner')),
                      DropdownMenuItem(value: 'snack', child: Text('snack')),
                    ],
                    onChanged: (v) => setState(() => _meal = v ?? 'snack'),
                  ),
                ),
                const SizedBox(width: 12),
                SizedBox(
                  width: 100,
                  child: Row(
                    children: [
                      IconButton(
                        onPressed: () => setState(() => _quantity = (_quantity - 1).clamp(1, 100)),
                        icon: const Icon(Icons.remove),
                      ),
                      Text('$_quantity'),
                      IconButton(
                        onPressed: () => setState(() => _quantity = (_quantity + 1).clamp(1, 100)),
                        icon: const Icon(Icons.add),
                      ),
                    ],
                  ),
                ),
              ],
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _calories,
              decoration: const InputDecoration(
                  labelText: 'Calories (leave blank for auto)'),
              keyboardType: TextInputType.number,
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<bool?>(
              value: _isJunk,
              decoration: const InputDecoration(labelText: 'Healthy or junk?'),
              items: const [
                DropdownMenuItem(value: null, child: Text('auto detect')),
                DropdownMenuItem(value: false, child: Text('healthy')),
                DropdownMenuItem(value: true, child: Text('junk')),
              ],
              onChanged: (v) => setState(() => _isJunk = v),
            ),
            const SizedBox(height: 20),
            FilledButton(
              onPressed: _saving ? null : _save,
              child: _saving
                  ? const SizedBox(height: 18, width: 18, child: CircularProgressIndicator(strokeWidth: 2))
                  : const Text('Save'),
            ),
          ],
          ),
        ),
      ),
    );
  }
}
