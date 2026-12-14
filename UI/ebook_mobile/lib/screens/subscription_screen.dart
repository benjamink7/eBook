import 'package:flutter/material.dart';
import 'package:flutter_stripe/flutter_stripe.dart' show FailureCode, SetupPaymentSheetParameters, Stripe, StripeException;
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

import '../core/api_exception.dart';
import '../core/api_client.dart';
import '../core/auth_provider.dart';
import '../core/navigation.dart';
import '../models/models.dart';

class SubscriptionScreen extends StatefulWidget {
  const SubscriptionScreen({super.key});

  @override
  State<SubscriptionScreen> createState() => _SubscriptionScreenState();
}

class _SubscriptionScreenState extends State<SubscriptionScreen> {
  List<SubscriptionPlan> _plans = const [];
  Subscription? _current;
  bool _loading = true;
  bool _busy = false;
  String? _error;
  SubscriptionPlan? _failedPlan;
  String? _failureReason;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    final api = context.read<AuthProvider>().api;

    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final plans = await api.get('/api/Subscriptions/plans') as List;
      final current = await api.get('/api/Subscriptions/current');

      if (!mounted) {
        return;
      }

      setState(() {
        _plans = plans.map((p) => SubscriptionPlan.fromJson(p as Map<String, dynamic>)).toList();
        _current = current == null ? null : Subscription.fromJson(current as Map<String, dynamic>);
      });
    } on ApiException catch (e) {
      if (mounted) {
        setState(() => _error = e.message);
      }
    } finally {
      if (mounted) {
        setState(() => _loading = false);
      }
    }
  }

  Future<void> _buy(SubscriptionPlan plan) async {
    final api = context.read<AuthProvider>().api;

    setState(() {
      _busy = true;
      _failedPlan = null;
      _failureReason = null;
    });

    Object? subscriptionId;

    try {
      final checkout = await api.post('/api/Subscriptions/checkout', body: {'planId': plan.id}) as Map<String, dynamic>;
      subscriptionId = checkout['subscriptionId'];

      Stripe.publishableKey = checkout['publishableKey'] as String;
      await Stripe.instance.applySettings();
      await Stripe.instance.initPaymentSheet(
        paymentSheetParameters: SetupPaymentSheetParameters(
          paymentIntentClientSecret: checkout['paymentIntentClientSecret'] as String,
          merchantDisplayName: 'eBook',
        ),
      );
      await Stripe.instance.presentPaymentSheet();

      final confirmed =
          await api.post('/api/Subscriptions/${checkout['subscriptionId']}/confirm') as Map<String, dynamic>;

      showMessage(confirmed['status'] == 'Active'
          ? 'Plaćanje je uspjelo. Premium pretplata je aktivna.'
          : 'Plaćanje se obrađuje. Status će se uskoro ažurirati.');
      await _load();
    } on StripeException catch (e) {
      await _handleStripeStop(api, plan, subscriptionId, e);
    } on ApiException catch (e) {
      showMessage(e.message);
    } finally {
      if (mounted) {
        setState(() => _busy = false);
      }
    }
  }

  // Prozor za placanje se zatvara i kada je kartica odbijena (Stripe javlja samo "odustao"), pa se stanje provjerava na serveru.
  Future<void> _handleStripeStop(ApiClient api, SubscriptionPlan plan, Object? subscriptionId, StripeException e) async {
    var failed = e.error.code != FailureCode.Canceled;

    if (subscriptionId != null) {
      try {
        final confirmed = await api.post('/api/Subscriptions/$subscriptionId/confirm') as Map<String, dynamic>;

        if (confirmed['status'] == 'Active') {
          showMessage('Plaćanje je uspjelo. Premium pretplata je aktivna.');
          await _load();
          return;
        }

        failed = failed || confirmed['paymentStatus'] == 'Failed';
      } on ApiException {
        // Ako provjera ne uspije, ostaje se pri onome sto je javio Stripe.
      }
    }

    if (failed && mounted) {
      setState(() {
        _failedPlan = plan;
        _failureReason = e.error.code == FailureCode.Canceled ? null : e.error.localizedMessage;
      });
    }
  }

  Future<void> _cancel(Subscription subscription) async {
    final reason = await showDialog<String>(
      context: context,
      builder: (context) => _CancelDialog(endDate: subscription.endDate),
    );

    if (reason == null || !mounted) {
      return;
    }

    setState(() => _busy = true);

    try {
      await context
          .read<AuthProvider>()
          .api
          .post('/api/Subscriptions/${subscription.id}/cancel', body: {'reason': reason});
      showMessage('Pretplata je otkazana. Pristup ostaje do datuma isteka.');
      await _load();
    } on ApiException catch (e) {
      showMessage(e.message);
    } finally {
      if (mounted) {
        setState(() => _busy = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Pretplata')),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? Center(
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Text(_error!),
                      TextButton(onPressed: _load, child: const Text('Pokušaj ponovo')),
                    ],
                  ),
                )
              : ListView(
                  padding: const EdgeInsets.all(16),
                  children: [
                    if (_current != null && _current!.hasAccess) _currentCard(_current!),
                    if (_current == null || !_current!.hasAccess) ...[
                      if (_failedPlan != null) _failureCard(_failedPlan!),
                      Text('Odaberite plan', style: Theme.of(context).textTheme.titleMedium),
                      const SizedBox(height: 8),
                      for (final plan in _plans) _planCard(plan),
                    ],
                  ],
                ),
    );
  }

  Widget _currentCard(Subscription subscription) {
    final format = DateFormat('dd.MM.yyyy.');

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(Icons.workspace_premium, color: Colors.amber.shade800),
                const SizedBox(width: 8),
                Text(subscription.isCancelled ? 'Pretplata je otkazana' : 'Premium je aktivan',
                    style: Theme.of(context).textTheme.titleMedium),
              ],
            ),
            const SizedBox(height: 8),
            Text('Plan: ${subscription.planName}'),
            if (subscription.startDate != null) Text('Početak: ${format.format(subscription.startDate!)}'),
            if (subscription.endDate != null)
              Text(subscription.isCancelled
                  ? 'Pristup Premium sadržaju ostaje do: ${format.format(subscription.endDate!)}'
                  : 'Ističe: ${format.format(subscription.endDate!)}'),
            if (subscription.isActive) ...[
              const SizedBox(height: 12),
              OutlinedButton(
                onPressed: _busy ? null : () => _cancel(subscription),
                child: const Text('Otkaži pretplatu'),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _failureCard(SubscriptionPlan plan) {
    final scheme = Theme.of(context).colorScheme;

    return Card(
      color: scheme.errorContainer,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(Icons.error_outline, color: scheme.onErrorContainer),
                const SizedBox(width: 8),
                Text('Transakcija nije uspjela',
                    style: Theme.of(context).textTheme.titleMedium?.copyWith(color: scheme.onErrorContainer)),
              ],
            ),
            const SizedBox(height: 8),
            Text(
              'Plaćanje nije izvršeno, a pretplata "${plan.name}" nije aktivirana. '
              'Provjerite podatke kartice ili pokušajte s drugom karticom.',
              style: TextStyle(color: scheme.onErrorContainer),
            ),
            if (_failureReason != null) ...[
              const SizedBox(height: 4),
              Text('Razlog: $_failureReason', style: TextStyle(color: scheme.onErrorContainer)),
            ],
            const SizedBox(height: 12),
            FilledButton(
              onPressed: _busy ? null : () => _buy(plan),
              child: const Text('Pokušaj ponovo'),
            ),
          ],
        ),
      ),
    );
  }

  Widget _planCard(SubscriptionPlan plan) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(plan.name, style: Theme.of(context).textTheme.titleLarge),
            const SizedBox(height: 4),
            Text('${plan.price.toStringAsFixed(2)} ${plan.currency}', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 4),
            Text('Trajanje: ${plan.durationLabel}'),
            if (plan.description != null) ...[
              const SizedBox(height: 4),
              Text(plan.description!),
            ],
            const SizedBox(height: 8),
            const _Benefit('Čitanje svih Premium knjiga u katalogu'),
            const _Benefit('Obavijest prije isteka pretplate'),
            const SizedBox(height: 12),
            FilledButton(
              onPressed: _busy ? null : () => _buy(plan),
              child: _busy
                  ? const SizedBox(height: 20, width: 20, child: CircularProgressIndicator(strokeWidth: 2))
                  : const Text('Kupi'),
            ),
          ],
        ),
      ),
    );
  }
}

class _Benefit extends StatelessWidget {
  const _Benefit(this.text);

  final String text;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(top: 2),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Icon(Icons.check, size: 18, color: Theme.of(context).colorScheme.primary),
          const SizedBox(width: 6),
          Expanded(child: Text(text)),
        ],
      ),
    );
  }
}

class _CancelDialog extends StatefulWidget {
  const _CancelDialog({required this.endDate});

  final DateTime? endDate;

  @override
  State<_CancelDialog> createState() => _CancelDialogState();
}

class _CancelDialogState extends State<_CancelDialog> {
  final _formKey = GlobalKey<FormState>();
  final _reason = TextEditingController();

  @override
  void dispose() {
    _reason.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: const Text('Otkazivanje pretplate'),
      content: Form(
        key: _formKey,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(widget.endDate == null
                ? 'Novac se ne vraća automatski.'
                : 'Pristup Premium sadržaju ostaje do ${DateFormat('dd.MM.yyyy.').format(widget.endDate!)}, '
                    'a novac se ne vraća automatski.'),
            const SizedBox(height: 12),
            TextFormField(
          controller: _reason,
          maxLines: 3,
          decoration: const InputDecoration(labelText: 'Razlog otkazivanja'),
          validator: (value) {
            final text = value?.trim() ?? '';

            if (text.length < 3) {
              return 'Razlog mora imati najmanje 3 znaka.';
            }

            return text.length > 500 ? 'Razlog može imati najviše 500 znakova.' : null;
          },
            ),
          ],
        ),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: const Text('Odustani')),
        FilledButton(
          onPressed: () {
            if (_formKey.currentState!.validate()) {
              Navigator.pop(context, _reason.text.trim());
            }
          },
          child: const Text('Otkaži pretplatu'),
        ),
      ],
    );
  }
}
