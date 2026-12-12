// Đợt 13: APK thử (debug) trỏ IP LAN của máy chạy demo (vd. 192.168.1.7).
// Cấu hình cũ chỉ cho cleartext tới 10.0.2.2/localhost ⇒ WebView thanh toán
// báo "Không tải được trang thanh toán." (đã tái hiện bằng integration_test).
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';

void main() {
  test('bản debug cho phép HTTP tới mọi host LAN (base-config)', () {
    final xml = File(
      'android/app/src/debug/res/xml/network_security_config.xml',
    ).readAsStringSync();
    expect(
      RegExp(r'<base-config\s+cleartextTrafficPermitted="true"').hasMatch(xml),
      isTrue,
    );
  });

  test('manifest chính không bật cleartext: bản release vẫn chặn HTTP', () {
    final manifest = File('android/app/src/main/AndroidManifest.xml')
        .readAsStringSync();
    expect(manifest, isNot(contains('usesCleartextTraffic="true"')));
    expect(manifest, isNot(contains('networkSecurityConfig')));
  });
}
