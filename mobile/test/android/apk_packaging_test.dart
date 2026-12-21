// Đợt 13: APK cài tay (GitHub Releases, thử LAN) nén thư viện native để file
// tải về nhỏ hơn — arm64-v8a 38,3 MB → 19,6 MB (đo trên bản release LAN).
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';

void main() {
  test('build.gradle.kts nén thư viện native trong APK', () {
    final gradle = File('android/app/build.gradle.kts').readAsStringSync();
    expect(
      RegExp(r'packaging\s*\{\s*jniLibs\s*\{\s*useLegacyPackaging = true')
          .hasMatch(gradle.replaceAll(RegExp(r'//[^\n]*'), '')),
      isTrue,
    );
  });

  test('script build bản LAN tách theo ABI và làm rối mã Dart', () {
    final script = File('scripts/build-lan-release-apk.sh').readAsStringSync();
    expect(script, contains('--split-per-abi'));
    expect(script, contains('--obfuscate'));
    expect(script, contains('--split-debug-info'));
    expect(script, isNot(contains('C:/DoAn/keys')));
  });
}
