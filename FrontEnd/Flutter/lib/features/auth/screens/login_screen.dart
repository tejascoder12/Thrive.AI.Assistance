import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/theme.dart';
import '../../../core/constants/app_constants.dart';
import '../providers/auth_providers.dart';
import '../providers/connection_provider.dart';

class LoginScreen extends ConsumerStatefulWidget {
  const LoginScreen({super.key});

  @override
  ConsumerState<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends ConsumerState<LoginScreen> {
  final _formKey = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _password = TextEditingController();
  bool _obscure = true;

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    await ref
        .read(authControllerProvider.notifier)
        .login(_email.text.trim(), _password.text);
    final state = ref.read(authControllerProvider);
    if (!mounted) return;
    if (state.isAuthenticated) {
      context.go('/');
    } else if (state.error != null) {
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(state.error!)));
    }
  }

  @override
  Widget build(BuildContext context) {
    final s = ref.watch(authControllerProvider);
    final ping = ref.watch(backendPingProvider);

    return Scaffold(
      body: DecoratedBox(
        decoration: const BoxDecoration(gradient: AppTheme.brandGradient),
        child: SafeArea(
          child: Center(
            child: SingleChildScrollView(
              padding: const EdgeInsets.all(24),
              child: ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 440),
                child: Card(
                  child: Padding(
                    padding: const EdgeInsets.all(28),
                    child: Form(
                      key: _formKey,
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          _Logo(),
                          const SizedBox(height: 8),
                          Text('Welcome back',
                              textAlign: TextAlign.center,
                              style: TextStyle(
                                  fontSize: 26,
                                  fontWeight: FontWeight.w800,
                                  color: AppTheme.brandPrimary)),
                          const SizedBox(height: 4),
                          Text('Sign in to track your day',
                              textAlign: TextAlign.center,
                              style: TextStyle(
                                  fontSize: 14,
                                  color: Colors.grey.shade600)),
                          const SizedBox(height: 20),
                          _ConnectionPill(ping: ping, onRetry: () {
                            ref.invalidate(backendPingProvider);
                          }),
                          const SizedBox(height: 24),
                          TextFormField(
                            controller: _email,
                            decoration: const InputDecoration(
                              labelText: 'Email',
                              prefixIcon: Icon(Icons.mail_outline),
                            ),
                            keyboardType: TextInputType.emailAddress,
                            autofillHints: const [AutofillHints.email],
                            validator: (v) =>
                                (v == null || !v.contains('@')) ? 'Enter a valid email' : null,
                          ),
                          const SizedBox(height: 14),
                          TextFormField(
                            controller: _password,
                            decoration: InputDecoration(
                              labelText: 'Password',
                              prefixIcon: const Icon(Icons.lock_outline),
                              suffixIcon: IconButton(
                                icon: Icon(_obscure ? Icons.visibility : Icons.visibility_off),
                                onPressed: () => setState(() => _obscure = !_obscure),
                              ),
                            ),
                            obscureText: _obscure,
                            autofillHints: const [AutofillHints.password],
                            validator: (v) => (v == null || v.length < 6) ? 'Min 6 chars' : null,
                          ),
                          const SizedBox(height: 22),
                          FilledButton(
                            onPressed: s.loading ? null : _submit,
                            child: s.loading
                                ? const SizedBox(
                                    height: 18,
                                    width: 18,
                                    child: CircularProgressIndicator(
                                      strokeWidth: 2,
                                      color: Colors.white,
                                    ),
                                  )
                                : const Text('Login'),
                          ),
                          const SizedBox(height: 14),
                          TextButton(
                            onPressed: () => context.go('/register'),
                            child: const Text("Don't have an account? Register"),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _Logo extends StatelessWidget {
  @override
  Widget build(BuildContext context) {
    return Container(
      width: 76,
      height: 76,
      margin: const EdgeInsets.only(bottom: 12),
      decoration: BoxDecoration(
        gradient: AppTheme.brandGradient,
        borderRadius: BorderRadius.circular(20),
        boxShadow: [
          BoxShadow(
            color: AppTheme.brandPrimary.withValues(alpha: 0.4),
            blurRadius: 20,
            offset: const Offset(0, 8),
          ),
        ],
      ),
      child: const Icon(Icons.psychology_alt, color: Colors.white, size: 40),
    );
  }
}

class _PillState {
  const _PillState({
    required this.color,
    required this.icon,
    required this.label,
    this.showRetry = false,
  });
  final Color color;
  final IconData icon;
  final String label;
  final bool showRetry;
}

class _ConnectionPill extends StatelessWidget {
  const _ConnectionPill({required this.ping, required this.onRetry});

  final AsyncValue<ConnectionResult> ping;
  final VoidCallback onRetry;

  _PillState _mapState() {
    return ping.when(
      data: (r) => r.state == BackendConnectionState.ok
          ? _PillState(
              color: AppTheme.brandSuccess,
              icon: Icons.cloud_done,
              label: r.detail ?? 'Connected',
            )
          : _PillState(
              color: Colors.red,
              icon: Icons.cloud_off,
              label: r.detail ?? 'Backend unreachable',
              showRetry: true,
            ),
      loading: () => const _PillState(
        color: AppTheme.brandWarn,
        icon: Icons.cloud_sync_outlined,
        label: 'Checking backend…',
      ),
      error: (e, _) => _PillState(
        color: Colors.red,
        icon: Icons.cloud_off,
        label: e.toString(),
        showRetry: true,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final s = _mapState();
    final url = AppConstants.apiBaseUrl;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
      decoration: BoxDecoration(
        color: s.color.withValues(alpha: 0.08),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: s.color.withValues(alpha: 0.3)),
      ),
      child: Row(
        children: [
          Icon(s.icon, size: 18, color: s.color),
          const SizedBox(width: 8),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(s.label,
                    style: TextStyle(
                      fontSize: 12,
                      fontWeight: FontWeight.w600,
                      color: s.color,
                    )),
                Text(url,
                    style: TextStyle(fontSize: 10, color: Colors.grey.shade600)),
              ],
            ),
          ),
          if (s.showRetry)
            IconButton(
              icon: const Icon(Icons.refresh, size: 18),
              padding: EdgeInsets.zero,
              constraints: const BoxConstraints(minWidth: 28, minHeight: 28),
              onPressed: onRetry,
            ),
        ],
      ),
    );
  }
}
