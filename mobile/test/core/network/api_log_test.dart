import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_client.dart';

import '../../support/fake_http.dart';

void main() {
  test('log yêu cầu không chứa token trong extra hay header', () async {
    final lines = <String>[];
    final dio = Dio()
      ..httpClientAdapter = FakeAdapter((_) => jsonBody({'ok': true}))
      ..interceptors.add(apiLogInterceptor((o) => lines.add('$o')));

    await dio.get<Object?>(
      'http://x.test/api/ping',
      options: Options(
        headers: {'Authorization': 'Bearer SECRET-TOKEN'},
        extra: {'sentToken': 'SECRET-TOKEN'},
      ),
    );

    expect(lines, isNotEmpty);
    expect(lines.join('\n'), isNot(contains('SECRET-TOKEN')));
  });
}
