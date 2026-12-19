import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:home_widget/home_widget.dart';
import 'package:tutorplatform/features/home_widget/domain/next_session_widget.dart';

/// Ghi dữ liệu cho `NextSessionWidgetProvider` (Kotlin) qua `home_widget`.
/// Khoá phải khớp với `NextSessionWidgetProvider.kt`.
class PluginHomeWidgetGateway implements HomeWidgetGateway {
  const new();

  static const androidProvider =
      'vn.edu.tutorplatform.NextSessionWidgetProvider';

  @override
  Future<void> show(NextSessionCard card) async {
    try {
      await Future.wait([
        HomeWidget.saveWidgetData<String>('tp_heading', card.heading),
        HomeWidget.saveWidgetData<String>('tp_title', card.title),
        HomeWidget.saveWidgetData<String>('tp_detail', card.detail),
        HomeWidget.saveWidgetData<String>(
          'tp_ends_at',
          card.endsAt?.millisecondsSinceEpoch.toString() ?? '',
        ),
        HomeWidget.saveWidgetData<String>('tp_route', card.route ?? ''),
      ]);
      await HomeWidget.updateWidget(qualifiedAndroidName: androidProvider);
    } on Object catch (e) {
      // iOS chưa cài widget / nền tảng không hỗ trợ: bỏ qua.
      debugPrint('HomeWidget: cannot update (${e.runtimeType})');
    }
  }

  @override
  Future<Uri?> initialLaunch() async {
    try {
      return await HomeWidget.initiallyLaunchedFromHomeWidget();
    } on Object {
      return null;
    }
  }

  @override
  Stream<Uri?> get clicks => HomeWidget.widgetClicked;
}

/// `null` ⇒ tắt đồng bộ widget (test widget mặc định, nền tảng không hỗ trợ).
final homeWidgetGatewayProvider = Provider<HomeWidgetGateway?>(
  (ref) => !kIsWeb && defaultTargetPlatform == TargetPlatform.android
      ? const PluginHomeWidgetGateway()
      : null,
);

final homeWidgetClockProvider = Provider<DateTime Function()>(
  (ref) => DateTime.now,
);
