// Các lệnh cấu hình WebViewController trả Future nhưng chỉ cần chạy tuần tự
// nội bộ trước khi tải trang; không có kết quả cần đợi.
// ignore_for_file: discarded_futures

import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/features/payments/domain/payment_url_guard.dart';
import 'package:webview_flutter/webview_flutter.dart';

/// Cấu hình trang web thanh toán do màn hình đưa vào; widget WebView thật
/// (hoặc bản giả khi test) chỉ báo lại các sự kiện điều hướng.
class PaymentWebViewConfig {
  const new({
    required this.initialUrl,
    required this.onNavigationRequest,
    required this.onPageStarted,
    required this.onLoaded,
    required this.onLoadError,
  });

  final Uri initialUrl;

  /// Trả `true` nếu cho phép tải url; `false` thì WebView bỏ qua điều hướng.
  final bool Function(String url) onNavigationRequest;

  /// Mọi trang bắt đầu tải (lưới an toàn khi redirect không qua
  /// [onNavigationRequest]). Trả `false` ⇒ WebView chuyển về `about:blank`.
  final bool Function(String url) onPageStarted;
  final VoidCallback onLoaded;
  final VoidCallback onLoadError;
}

typedef PaymentWebViewBuilder = Widget Function(
  BuildContext context,
  PaymentWebViewConfig config,
);

/// Provider để test thay WebView nền tảng bằng bản giả.
final paymentWebViewBuilderProvider = Provider<PaymentWebViewBuilder>(
  (ref) =>
      (context, config) => _PlatformPaymentWebView(config: config),
);

class _PlatformPaymentWebView extends StatefulWidget {
  const new({required this.config});

  final PaymentWebViewConfig config;

  @override
  State<_PlatformPaymentWebView> createState() =>
      _PlatformPaymentWebViewState();
}

class _PlatformPaymentWebViewState extends State<_PlatformPaymentWebView> {
  late final WebViewController _controller;

  @override
  void initState() {
    super.initState();
    final config = widget.config;
    _controller = WebViewController()
      // Trang giả lập/VNPay cần JS.
      ..setJavaScriptMode(JavaScriptMode.unrestricted)
      ..setNavigationDelegate(
        NavigationDelegate(
          onNavigationRequest: (request) =>
              config.onNavigationRequest(request.url)
              ? NavigationDecision.navigate
              : NavigationDecision.prevent,
          onPageStarted: (url) {
            if (!config.onPageStarted(url)) {
              unawaited(_controller.loadRequest(Uri.parse(aboutBlank)));
            }
          },
          onPageFinished: (_) => config.onLoaded(),
          onWebResourceError: (error) {
            if (error.isForMainFrame ?? true) config.onLoadError();
          },
        ),
      );
    // Dọn cookie/cache còn sót từ phiên trước TRƯỚC khi tải cổng thanh toán.
    unawaited(_cleanThenLoad(config.initialUrl));
  }

  Future<void> _cleanThenLoad(Uri url) async {
    try {
      await _controller.clearCache();
      await _controller.clearLocalStorage();
      await WebViewCookieManager().clearCookies();
    } on Object {
      // Nền tảng không hỗ trợ: vẫn tải trang.
    }
    if (mounted) await _controller.loadRequest(url);
  }

  @override
  void dispose() {
    // Không để lại phiên/cookie của cổng thanh toán.
    unawaited(_controller.clearCache());
    unawaited(_controller.clearLocalStorage());
    unawaited(WebViewCookieManager().clearCookies());
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => WebViewWidget(controller: _controller);
}
