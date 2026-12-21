import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/release_error_widget.dart';

void main() {
  testWidgets('widget lỗi bản release hiện lời nhắn tiếng Việt, không xám', (
    tester,
  ) async {
    await tester.pumpWidget(
      releaseErrorWidget(FlutterErrorDetails(exception: Exception('x'))),
    );
    expect(find.textContaining('tạm không hiển thị'), findsOneWidget);
  });
}
