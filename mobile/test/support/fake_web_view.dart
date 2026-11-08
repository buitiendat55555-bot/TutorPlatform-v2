import 'package:flutter/material.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:tutorplatform/features/payments/presentation/payment_web_view.dart';

/// WebView giả: ghi cấu hình và cho test "bắn" điều hướng như WebView thật.
class FakeWebViewHost {
  PaymentWebViewConfig? config;
  int builds = 0;

  Override get override =>
      paymentWebViewBuilderProvider.overrideWithValue((context, config) {
        builds++;
        this.config = config;
        return Center(child: Text('webview:${config.initialUrl}'));
      });

  /// Giống `NavigationDelegate.onNavigationRequest`; trả `true` nếu được tải.
  bool navigate(String url) => config!.onNavigationRequest(url);

  Uri get loaded => config!.initialUrl;
}
