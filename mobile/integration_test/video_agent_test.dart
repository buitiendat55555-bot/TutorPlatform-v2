// Đợt 19 — "tác tử quay video": app thật chạy trên máy ảo, nhận từng thao tác
// từ bộ đạo diễn trên máy dev (`tools/video/director.mjs`) qua HTTP và báo lại
// vị trí phần tử (để khi dựng video vẽ khung/mũi tên đúng chỗ đang nói tới).
//
// KHÔNG phải kiểm thử: chỉ build bằng `tools/video/build-agent-apk.sh` rồi cài
// lên máy ảo; `flutter test` của dự án không chạy tệp này (thư mục
// integration_test chỉ chạy khi gọi đích danh).
//
// Chế độ demo, KHÔNG sửa luồng thật của app: ba nguồn thu được thay bằng tệp
// mẫu đẩy sẵn vào máy ảo (adb push), qua override provider — giống cách test
// thay bản giả:
//   - micro ghi lời giảng ⇒ phát `loi-giang.wav` theo nhịp thời gian thực
//     (âm thanh vẫn đi trọn đường thật: tải khúc → Whisper → phụ đề);
//   - micro hỏi bằng giọng nói ⇒ trả `cau-hoi.wav`;
//   - chọn ảnh bài tập ⇒ trả `bai-tap.jpg`.
// Mật khẩu demo chỉ đi vào bằng --dart-define (script đọc tệp env, không in).
import 'dart:async';
import 'dart:convert';
import 'dart:io';
import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:home_widget/home_widget.dart';
import 'package:integration_test/integration_test.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:tutorplatform/app/app.dart';
import 'package:tutorplatform/core/audio/recorder.dart';
import 'package:tutorplatform/features/ai/data/homework_api.dart';
import 'package:tutorplatform/features/classroom/data/lecture_adapters.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';

import 'support/demo_driver.dart';

/// Địa chỉ bộ đạo diễn (máy dev nhìn từ máy ảo).
const String directorUrl = String.fromEnvironment(
  'VIDEO_DIRECTOR',
  defaultValue: 'http://10.0.2.2:7777',
);

/// Thư mục tệp mẫu trên máy ảo.
/// Tên package đọc từ tiến trình vì có thể cài hai bản với hậu tố khác nhau
/// (gia sư + học viên trên hai màn hình của cùng máy ảo).
/// Bộ đạo diễn phân vai theo package (`.va` học viên, `.vb` gia sư).
final String appPackage = File('/proc/self/cmdline')
    .readAsStringSync()
    .split('\u0000')
    .first
    .split(':')
    .first;

/// Bộ nhớ trong của app: `tools/video/emulator-up.sh` chép tệp mẫu vào bằng
/// `run-as` (thư mục ngoài do adb tạo thì app không đọc được — "Permission
/// denied").
final String mediaDir = '/data/user/0/$appPackage/files/video';

void main() {
  // fullyLive: app tự vẽ khung hình liên tục như bản thật (mặc định của
  // binding chỉ vẽ khi test gọi pump ⇒ màn đứng hình lúc tác tử chờ lệnh).
  // Chạm thật từ adb (nút trong WebView cổng thanh toán giả lập, hộp thoại
  // hệ thống) phải tới được app — mặc định binding bỏ sự kiện từ thiết bị.
  IntegrationTestWidgetsFlutterBinding.ensureInitialized()
    ..framePolicy = LiveTestWidgetsFlutterBindingFramePolicy.fullyLive
    ..shouldPropagateDevicePointerEvents = true;

  testWidgets('Tác tử quay video (Đợt 19)', (tester) async {
    await initializeDateFormatting('vi');
    runApp(
      ProviderScope(
        retry: (_, _) => null,
        overrides: [
          pcmStreamSourceFactoryProvider.overrideWithValue(
            () => WavPlaybackPcmSource(
              () => File('$mediaDir/loi-giang.wav').readAsBytes(),
            ),
          ),
          voiceRecorderProvider.overrideWith(
            (ref) => _FileVoiceRecorder('$mediaDir/cau-hoi.wav'),
          ),
          homeworkImagePickerProvider.overrideWithValue(
            _FileImagePicker('$mediaDir/bai-tap.jpg'),
          ),
        ],
        child: const TutorPlatformApp(),
      ),
    );
    final d = DemoDriver(tester);
    await d.idle(1500);
    await _Agent(d).run();
  }, timeout: const Timeout(Duration(hours: 3)));
}

/// "Micro" hỏi bằng giọng nói: trả nội dung tệp WAV mẫu.
class _FileVoiceRecorder implements VoiceRecorder {
  new(this.path);

  final String path;

  @override
  Future<void> start() async {}

  @override
  Stream<double> levels(Duration interval) {
    var i = 0;
    // Mức âm giả lập nhấp nhô như đang nói (chỉ để thanh sóng chuyển động).
    return Stream<double>.periodic(interval, (_) {
      i++;
      return 0.35 + 0.3 * ((i * 7) % 5) / 4;
    });
  }

  @override
  Future<Uint8List?> stop() => File(path).readAsBytes();

  @override
  Future<void> cancel() async {}

  @override
  Future<void> dispose() async {}
}

class _FileImagePicker implements HomeworkImagePicker {
  const new(this.path);

  final String path;

  @override
  Future<Uint8List?> pick(HomeworkImageSource source) =>
      File(path).readAsBytes();
}

/// Vòng lặp nhận lệnh: GET /cmd (chờ dài) → làm → POST /done.
class _Agent {
  new(this.d);

  final DemoDriver d;
  final HttpClient _http = HttpClient()
    ..connectionTimeout = const Duration(seconds: 5);
  final String _id = DateTime.now().microsecondsSinceEpoch.toRadixString(36);

  WidgetTester get t => d.t;

  Future<void> run() async {
    debugPrint('VIDEO-AGENT: bắt đầu, id $_id');
    while (true) {
      Map<String, Object?>? cmd;
      try {
        cmd = await _get('/cmd?agent=$_id&pkg=$appPackage');
      } on Object catch (e) {
        debugPrint('VIDEO-AGENT: chưa nối được đạo diễn ($e)');
        await d.idle(2000);
        continue;
      }
      if (cmd == null || cmd['op'] == null) {
        await d.idle(100);
        continue;
      }
      if (cmd['op'] == 'quit') return;
      final watch = Stopwatch()..start();
      final result = <String, Object?>{'id': cmd['id']};
      try {
        result.addAll(await _do(cmd, watch));
        result['ok'] = true;
      } on Object catch (e) {
        result['ok'] = false;
        result['error'] = e.toString();
        result['texts'] = _texts();
      }
      result['ms'] = watch.elapsedMilliseconds;
      try {
        await _post('/done?agent=$_id&pkg=$appPackage', result);
      } on Object catch (e) {
        debugPrint('VIDEO-AGENT: không gửi được kết quả ($e)');
      }
    }
  }

  Future<Map<String, Object?>?> _get(String path) async {
    final req = await _http.getUrl(Uri.parse('$directorUrl$path'));
    final res = await req.close().timeout(const Duration(seconds: 40));
    final body = await res.transform(utf8.decoder).join();
    if (res.statusCode != 200 || body.isEmpty) return null;
    return jsonDecode(body) as Map<String, Object?>;
  }

  Future<void> _post(String path, Map<String, Object?> body) async {
    final req = await _http.postUrl(Uri.parse('$directorUrl$path'));
    req.headers.contentType = ContentType.json;
    req.write(jsonEncode(body));
    await (await req.close()).drain<void>();
  }

  // ───────────────────────────── Tìm phần tử ─────────────────────────────

  /// Bộ chọn: {by: text|textContains|tooltip|tooltipPrefix|sem|semRegex|
  /// type|hint, value, index?, last?, inDialog?, inSheet?}.
  Finder _finder(Object? spec) {
    final s = (spec! as Map).cast<String, Object?>();
    final value = s['value'] as String? ?? '';
    Finder f;
    switch (s['by']) {
      case 'text':
        f = find.text(value);
      case 'textContains':
        f = find.textContaining(value);
      case 'tooltip':
        f = find.byTooltip(value);
      case 'tooltipPrefix':
        f = find.byWidgetPredicate(
          (w) => w is Tooltip && (w.message ?? '').startsWith(value),
        );
      case 'sem':
        f = find.bySemanticsLabel(value);
      case 'semRegex':
        f = find.bySemanticsLabel(RegExp(value));
      case 'type':
        f = switch (value) {
          'TextField' => find.byType(TextField),
          'FilledButton' => find.byType(FilledButton),
          'NavigationBar' => find.byType(NavigationBar),
          _ => throw ArgumentError('kiểu chưa hỗ trợ: $value'),
        };
      case 'hint':
        f = find.byWidgetPredicate(
          (w) => w is TextField && (w.decoration?.hintText ?? '') == value,
        );
      case 'buttonText':
        f = find.ancestor(
          of: find.text(value),
          matching: find.byWidgetPredicate(
            (w) => w is ButtonStyleButton || w is InkWell,
          ),
        );
      default:
        throw ArgumentError('bộ chọn lạ: ${s['by']}');
    }
    if (s['inDialog'] == true) {
      f = find.descendant(of: find.byType(AlertDialog), matching: f);
    }
    if (s['inSheet'] == true) {
      f = find.descendant(of: find.byType(BottomSheet), matching: f);
    }
    if (s['inNav'] == true) {
      f = find.descendant(of: find.byType(NavigationBar), matching: f);
    }
    if (s['last'] == true) return f.last;
    final index = s['index'] as int?;
    return index == null ? f : f.at(index);
  }

  Map<String, Object?> _rect(Finder f) {
    final r = t.getRect(f.first);
    final dpr = t.view.devicePixelRatio;
    return {
      'x': (r.left * dpr).round(),
      'y': (r.top * dpr).round(),
      'w': (r.width * dpr).round(),
      'h': (r.height * dpr).round(),
    };
  }

  Map<String, Object?> _screen() {
    final size = t.view.physicalSize;
    return {'w': size.width.round(), 'h': size.height.round()};
  }

  // ─────────────────────────────── Thao tác ──────────────────────────────

  Future<Map<String, Object?>> _do(
    Map<String, Object?> c,
    Stopwatch watch,
  ) async {
    final timeout = Duration(seconds: (c['timeout'] as num?)?.toInt() ?? 30);
    final scroll = c['scroll'] == true;
    switch (c['op']) {
      case 'ping':
        return {'screen': _screen()};
      case 'dump':
        return {'texts': _texts(), 'tooltips': _tooltips()};
      case 'idle':
        await d.idle((c['ms'] as num?)?.toInt() ?? 500);
        return {};
      case 'locate':
        final f = _finder(c['target']);
        if (scroll) {
          await d.reveal(f);
        } else {
          await d.waitFor(f, timeout: timeout);
        }
        await d.idle(200);
        return {'rect': _rect(f), 'screen': _screen()};
      case 'tap':
        final f = _finder(c['target']);
        if (scroll) {
          await d.reveal(f);
        } else {
          await d.waitFor(f, timeout: timeout);
          await t.ensureVisible(f.first);
          await d.idle(150);
        }
        final rect = _rect(f);
        final at = watch.elapsedMilliseconds;
        await t.tap(f.first, warnIfMissed: false);
        await d.idle();
        return {'rect': rect, 'actAt': at, 'screen': _screen()};
      case 'hold':
        // Giữ nút (micro "Giữ nút để nói") trong `ms` rồi thả.
        final f = _finder(c['target']);
        await d.waitFor(f, timeout: timeout);
        final rect = _rect(f);
        final at = watch.elapsedMilliseconds;
        final g = await t.startGesture(t.getCenter(f.first));
        final holdMs = (c['ms'] as num?)?.toInt() ?? 3000;
        final end = DateTime.now().add(Duration(milliseconds: holdMs));
        while (DateTime.now().isBefore(end)) {
          await d.idle(100);
        }
        await g.up();
        await d.idle();
        return {'rect': rect, 'actAt': at, 'screen': _screen()};
      case 'pinWidget':
        // Nhờ launcher ghim widget "Buổi học tới" thật của app (hộp xác nhận
        // của hệ thống do bộ đạo diễn bấm bằng adb).
        await HomeWidget.requestPinWidget(
          qualifiedAndroidName:
              'vn.edu.tutorplatform.NextSessionWidgetProvider',
        );
        return {};
      case 'type':
        // Gõ từng chữ cho giống người thật (enterText theo tiền tố).
        final f = _finder(c['target']);
        await d.waitFor(f, timeout: timeout);
        await t.ensureVisible(f.first);
        final rect = _rect(f);
        await t.tap(f.first, warnIfMissed: false);
        await d.idle(200);
        final text = c['text']! as String;
        final perChar = (c['charMs'] as num?)?.toInt() ?? 55;
        final at = watch.elapsedMilliseconds;
        final runes = text.runes.toList();
        for (var i = 1; i <= runes.length; i++) {
          await t.enterText(f.first, String.fromCharCodes(runes.take(i)));
          await t.pump();
          await Future<void>.delayed(Duration(milliseconds: perChar));
        }
        await d.idle(200);
        if (c['done'] == true) {
          await t.testTextInput.receiveAction(TextInputAction.done);
          await d.idle();
        }
        return {'rect': rect, 'actAt': at, 'screen': _screen()};
      case 'wait':
        final targets = (c['any']! as List).map(_finder).toList();
        final i = await d.waitForAny(
          targets,
          timeout: timeout,
          why: c['why'] as String?,
        );
        Map<String, Object?>? rect;
        try {
          rect = _rect(targets[i]);
        } on Object {
          rect = null;
        }
        return {'index': i, 'rect': rect, 'screen': _screen()};
      case 'waitGone':
        await d.waitGone(_finder(c['target']), timeout: timeout);
        return {};
      case 'exists':
        return {'exists': d.exists(_finder(c['target']))};
      case 'back':
        await d.back();
        return {};
      case 'toShell':
        await d.toShell();
        return {};
      case 'tab':
        final f = find.descendant(
          of: find.byType(NavigationBar),
          matching: find.text(c['label']! as String),
        );
        await d.waitFor(f, timeout: timeout);
        final rect = _rect(f);
        final at = watch.elapsedMilliseconds;
        await t.tap(f.first, warnIfMissed: false);
        await d.idle(500);
        return {'rect': rect, 'actAt': at, 'screen': _screen()};
      case 'drag':
        final f = _finder(c['target']);
        await d.waitFor(f, timeout: timeout);
        final at = watch.elapsedMilliseconds;
        await t.drag(
          f.first,
          Offset(
            (c['dx'] as num?)?.toDouble() ?? 0,
            (c['dy'] as num?)?.toDouble() ?? 0,
          ),
          warnIfMissed: false,
        );
        await d.idle(400);
        return {'actAt': at};
      case 'scroll':
        // Cuộn vùng nội dung chính (dy âm = kéo lên, xem phần dưới).
        await t.drag(
          d.mainScrollable().first,
          Offset(0, (c['dy'] as num?)?.toDouble() ?? -300),
          warnIfMissed: false,
        );
        await d.idle(400);
        return {};
      case 'reveal':
        await d.reveal(_finder(c['target']));
        return {'rect': _rect(_finder(c['target']))};
      case 'login':
        await _login(c['email']! as String);
        return {};
      case 'logout':
        await _logout();
        return {};
      default:
        throw ArgumentError('lệnh lạ: ${c['op']}');
    }
  }

  List<String> _texts() {
    final out = <String>[];
    for (final e in find.byType(Text).evaluate()) {
      final w = e.widget as Text;
      final s = w.data ?? w.textSpan?.toPlainText();
      if (s != null && s.trim().isNotEmpty) out.add(s.replaceAll('\n', ' '));
    }
    // Đường dẫn màn trình chiếu trên thẻ mời là SelectableText.
    for (final e in find.byType(SelectableText).evaluate()) {
      final w = e.widget as SelectableText;
      final s = w.data ?? w.textSpan?.toPlainText();
      if (s != null && s.trim().isNotEmpty) out.add(s.replaceAll('\n', ' '));
    }
    return out.take(140).toList();
  }

  List<String> _tooltips() => [
    for (final e in find.byType(Tooltip).evaluate())
      ?(e.widget as Tooltip).message,
  ];

  // Như integration_test/demo_flow_test.dart (đăng nhập/đăng xuất). Bộ đạo
  // diễn KHÔNG quay màn hình trong lúc này.
  Future<void> _login(String email) async {
    final loginForm = find.textContaining('Chào mừng bạn quay lại');
    await d.waitForAny(
      [find.byType(NavigationBar), find.text('Đăng nhập')],
      timeout: const Duration(seconds: 60),
      why: 'màn đầu tiên sau khi mở app',
    );
    await d.idle(2000);
    final skip = find.widgetWithText(TextButton, 'Bỏ qua');
    if (d.exists(find.textContaining('Bước 1/3')) && d.exists(skip)) {
      await d.tap(skip);
      await d.idle(1500);
    }
    if (d.exists(find.byType(NavigationBar)) && !d.exists(loginForm)) {
      await _logout();
    }
    if (!d.exists(loginForm)) await d.tap(find.text('Đăng nhập'));
    await d.waitFor(find.byType(TextField), why: 'form đăng nhập');
    await d.enter(find.byType(TextField).at(0), email);
    await d.enter(find.byType(TextField).at(1), demoPassword);
    await t.testTextInput.receiveAction(TextInputAction.done);
    await d.idle(500);
    final submit = find.widgetWithText(FilledButton, 'Đăng nhập');
    if (d.exists(submit)) await d.tap(submit);
    await d.waitFor(
      find.text('Tài khoản'),
      timeout: const Duration(seconds: 45),
      why: 'thanh tab sau khi đăng nhập',
    );
  }

  Future<void> _logout() async {
    await d.tab('Tài khoản');
    await d.idle(1500);
    if (d.exists(find.textContaining('Chào mừng bạn quay lại'))) return;
    try {
      await d.reveal(find.text('Đăng xuất'));
    } on TestFailure {
      return;
    }
    await d.tap(find.text('Đăng xuất'));
    final confirm = find.descendant(
      of: find.byType(AlertDialog),
      matching: find.text('Đăng xuất'),
    );
    if (d.exists(confirm)) await d.tap(confirm);
    await d.waitFor(
      find.text('Đăng nhập'),
      timeout: const Duration(seconds: 20),
      why: 'màn khách sau khi đăng xuất',
    );
  }
}
