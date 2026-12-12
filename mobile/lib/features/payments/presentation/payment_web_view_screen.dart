import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/features/payments/data/payments_api.dart';
import 'package:tutorplatform/features/payments/domain/payment_url_guard.dart';
import 'package:tutorplatform/features/payments/presentation/payment_web_view.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Tham số mở cổng thanh toán (truyền qua `extra` của go_router).
class PaymentWebViewArgs {
  const new({required this.paymentUrl, required this.txnRef});

  final String paymentUrl;
  final String txnRef;
}

/// `/payments/gateway`: trang cổng thanh toán trong WebView. Bắt điều hướng
/// tới `/payments/result` để đi tới màn kết quả (bỏ qua `status` trên URL),
/// chặn scheme/host lạ, hỏi lại khi người dùng thoát giữa chừng.
class PaymentWebViewScreen extends ConsumerStatefulWidget {
  const new({required this.args, super.key});

  final PaymentWebViewArgs? args;

  @override
  ConsumerState<PaymentWebViewScreen> createState() =>
      _PaymentWebViewScreenState();
}

class _PaymentWebViewScreenState extends ConsumerState<PaymentWebViewScreen> {
  bool _finished = false;
  bool _loading = true;
  bool _failed = false;
  int _attempt = 0;

  Uri get _apiBase => ref.read(paymentApiBaseProvider);

  /// Đi tới màn kết quả đúng một lần.
  void _finish(String txnRef) {
    if (_finished || !mounted) return;
    _finished = true;
    context.go('/payments/result?txnRef=${Uri.encodeQueryComponent(txnRef)}');
  }

  bool _onNavigation(String url) {
    final decision = decidePaymentNavigation(url, apiBase: _apiBase);
    switch (decision.kind) {
      case PaymentNavKind.allow:
        return true;
      case PaymentNavKind.finish:
        // Luôn dùng txnRef của chính giao dịch này, không tin tham số trên URL.
        _finish(widget.args!.txnRef);
        return false;
      case PaymentNavKind.block:
        if (mounted) {
          ScaffoldMessenger.of(context)
            ..hideCurrentSnackBar()
            ..showSnackBar(SnackBar(content: Text(context.l10n.payWebBlocked)));
        }
        return false;
    }
  }

  /// Trả `false` nếu trang bắt đầu tải nằm ngoài allowlist (lưới an toàn khi
  /// redirect lọt qua `onNavigationRequest`): WebView sẽ chuyển về about:blank.
  bool _onPageStarted(String url) {
    final decision = decidePaymentNavigation(url, apiBase: _apiBase);
    if (decision.kind == PaymentNavKind.block) {
      if (mounted) {
        setState(() => _loading = false);
        ScaffoldMessenger.of(context)
          ..hideCurrentSnackBar()
          ..showSnackBar(SnackBar(content: Text(context.l10n.payWebBlocked)));
      }
      return false;
    }
    if (mounted) setState(() => _loading = true);
    if (decision.kind == PaymentNavKind.finish) {
      _finish(widget.args!.txnRef);
    }
    return true;
  }

  Future<void> _confirmLeave() async {
    final l10n = context.l10n;
    final leave = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l10n.payWebLeaveTitle),
        content: Text(l10n.payWebLeaveBody),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: Text(l10n.payWebStay),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: Text(l10n.payWebLeave),
          ),
        ],
      ),
    );
    if (leave ?? false) _finish(widget.args!.txnRef);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final args = widget.args;
    final unsafe =
        args == null || !isSafePaymentUrl(args.paymentUrl, apiBase: _apiBase);
    if (unsafe) {
      return Scaffold(
        appBar: AppBar(),
        body: EmptyState(
          icon: AppIcons.shieldWarning,
          title: l10n.checkoutUnsafeUrl,
          actionLabel: l10n.commonBack,
          onAction: () => context.go(AppRoutes.studentSchedule),
        ),
      );
    }
    final build = ref.watch(paymentWebViewBuilderProvider);
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) unawaited(_confirmLeave());
      },
      child: Scaffold(
        appBar: AppBar(
          title: Text(l10n.payWebTitle),
          leading: IconButton(
            tooltip: l10n.payWebClose,
            icon: const Icon(AppIcons.close),
            onPressed: () => unawaited(_confirmLeave()),
          ),
        ),
        body: SafeArea(
          child: Stack(
            children: [
              KeyedSubtree(
                key: ValueKey(_attempt),
                child: build(
                  context,
                  PaymentWebViewConfig(
                    initialUrl: paymentLoadUri(
                      args.paymentUrl,
                      apiBase: _apiBase,
                    ),
                    onNavigationRequest: _onNavigation,
                    onPageStarted: _onPageStarted,
                    onLoaded: () {
                      if (mounted) setState(() => _loading = false);
                    },
                    onLoadError: () {
                      if (mounted) {
                        setState(() {
                          _failed = true;
                          _loading = false;
                        });
                      }
                    },
                  ),
                ),
              ),
              if (_loading && !_failed)
                const Align(
                  alignment: Alignment.topCenter,
                  child: LinearProgressIndicator(),
                ),
              if (_failed)
                ColoredBox(
                  color: Theme.of(context).scaffoldBackgroundColor,
                  child: EmptyState(
                    icon: AppIcons.wifiSlash,
                    title: l10n.payWebLoadFailed,
                    actionLabel: l10n.commonRetry,
                    onAction: () => setState(() {
                      _failed = false;
                      _loading = true;
                      _attempt++;
                    }),
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }
}
