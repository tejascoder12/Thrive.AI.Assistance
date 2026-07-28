import 'dart:math';

import 'package:flutter/material.dart';

class ProductivityGauge extends StatelessWidget {
  const ProductivityGauge({required this.score, super.key});

  final int score;

  Color _color(BuildContext context) {
    if (score >= 80) return Colors.green;
    if (score >= 60) return Theme.of(context).colorScheme.primary;
    if (score >= 40) return Colors.orange;
    return Colors.red;
  }

  @override
  Widget build(BuildContext context) {
    final color = _color(context);
    return Center(
      child: SizedBox(
        height: 180,
        width: 180,
        child: Stack(
          alignment: Alignment.center,
          children: [
            SizedBox(
              height: 180,
              width: 180,
              child: CustomPaint(
                painter: _GaugePainter(
                  progress: score / 100.0,
                  color: color,
                  trackColor: Theme.of(context).colorScheme.surfaceContainerHighest,
                ),
              ),
            ),
            Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text('$score',
                    style: Theme.of(context)
                        .textTheme
                        .displaySmall
                        ?.copyWith(color: color, fontWeight: FontWeight.bold)),
                Text('Productivity',
                    style: Theme.of(context).textTheme.labelMedium),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _GaugePainter extends CustomPainter {
  _GaugePainter({required this.progress, required this.color, required this.trackColor});
  final double progress;
  final Color color;
  final Color trackColor;

  @override
  void paint(Canvas canvas, Size size) {
    const strokeWidth = 14.0;
    final rect = Offset.zero & size;
    final track = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = strokeWidth
      ..strokeCap = StrokeCap.round
      ..color = trackColor;
    final fg = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = strokeWidth
      ..strokeCap = StrokeCap.round
      ..color = color;

    canvas.drawArc(rect.deflate(strokeWidth / 2), pi * 0.75, pi * 1.5, false, track);
    canvas.drawArc(
        rect.deflate(strokeWidth / 2), pi * 0.75, pi * 1.5 * progress, false, fg);
  }

  @override
  bool shouldRepaint(covariant _GaugePainter old) =>
      old.progress != progress || old.color != color;
}
