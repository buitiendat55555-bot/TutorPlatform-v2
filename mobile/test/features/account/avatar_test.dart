import 'dart:typed_data';

import 'package:dio/dio.dart';

import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/features/account/domain/avatar_rules.dart';
import 'package:tutorplatform/features/chat/data/attachment_services.dart';

import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

class _FakePicker implements AttachmentPicker {
  const new(this.file);

  final PickedFile? file;

  @override
  Future<PickedFile?> pickImage() async => file;

  @override
  Future<PickedFile?> pickFile() async => file;
}

PickedFile _file(String name, int size) => PickedFile(
  name: name,
  size: size,
  read: () async => Uint8List.fromList(List.filled(size, 1)),
);

Map<String, Object?> _me({String? avatarUrl}) => {
  'id': '11111111-1111-1111-1111-111111111111',
  'email': 'minh@vidu.vn',
  'fullName': 'Nguyễn Minh Anh',
  'roles': ['Student'],
  'emailConfirmed': true,
  'createdAt': '2026-01-01T00:00:00Z',
  'avatarUrl': avatarUrl,
};

TestBackend _backend({String? avatarUrl}) => TestBackend(refreshToken: 'rt-old')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on('GET /api/users/me', (_) => jsonBody(_me(avatarUrl: avatarUrl)));

void main() {
  group('avatar_rules', () {
    test('chỉ nhận PNG/JPEG/WebP, tối đa 2 MB, không rỗng', () {
      expect(validateAvatar('a.png', 100), isNull);
      expect(validateAvatar('A.JPG', 100), isNull);
      expect(validateAvatar('a.webp', maxAvatarBytes), isNull);
      expect(validateAvatar('a.gif', 100), AvatarProblem.type);
      expect(validateAvatar('a.pdf', 100), AvatarProblem.type);
      expect(validateAvatar('a', 100), AvatarProblem.type);
      expect(
        validateAvatar('a.png', maxAvatarBytes + 1),
        AvatarProblem.tooLarge,
      );
      expect(validateAvatar('a.png', 0), AvatarProblem.empty);
      expect(avatarMimeType('x.PNG'), 'image/png');
      expect(avatarMimeType('x.webp'), 'image/webp');
      expect(avatarMimeType('x.jpeg'), 'image/jpeg');
    });
  });

  group('Tài khoản: ảnh đại diện', () {
    testWidgets('chưa có ảnh ⇒ "Thêm ảnh", không có "Xoá ảnh"', (tester) async {
      await pumpApp(tester, backend: _backend(), location: '/tai-khoan');
      expect(find.text('Thêm ảnh'), findsOneWidget);
      expect(find.text('Xoá ảnh'), findsNothing);
    });

    testWidgets('chọn ảnh hợp lệ ⇒ PUT multipart, cập nhật avatarUrl', (
      tester,
    ) async {
      final backend = _backend()
        ..on(
          'PUT /api/users/me/avatar',
          (_) => jsonBody({'avatarUrl': '/api/users/u/avatar?v=9'}),
        );
      final c = await pumpApp(
        tester,
        backend: backend,
        location: '/tai-khoan',
        extra: [
          attachmentPickerProvider.overrideWithValue(
            _FakePicker(_file('me.png', 1024)),
          ),
        ],
      );

      await tester.tap(find.text('Thêm ảnh'));
      await tester.pumpAndSettle();

      final put = backend.api.requests.singleWhere((r) => r.method == 'PUT');
      expect(put.path, '/api/users/me/avatar');
      expect(put.data, isA<FormData>());
      expect((put.data as FormData).files.single.key, 'file');
      final state = c.read(authControllerProvider) as AuthAuthenticated;
      expect(state.user.avatarUrl, '/api/users/u/avatar?v=9');
      expect(find.text('Đã cập nhật ảnh đại diện.'), findsOneWidget);
      expect(find.text('Đổi ảnh'), findsOneWidget);
      expect(find.text('Xoá ảnh'), findsOneWidget);
    });

    testWidgets('ảnh quá 2 MB hoặc sai loại ⇒ báo lỗi, không gọi API', (
      tester,
    ) async {
      final backend = _backend();
      await pumpApp(
        tester,
        backend: backend,
        location: '/tai-khoan',
        extra: [
          attachmentPickerProvider.overrideWithValue(
            _FakePicker(_file('big.png', maxAvatarBytes + 1)),
          ),
        ],
      );
      await tester.tap(find.text('Thêm ảnh'));
      await tester.pumpAndSettle();
      expect(
        find.text('Ảnh vượt quá 2 MB. Hãy chọn ảnh nhỏ hơn.'),
        findsOneWidget,
      );
      expect(backend.api.requests.where((r) => r.method == 'PUT'), isEmpty);
    });

    testWidgets('sai loại tệp (gif) ⇒ báo định dạng', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(),
        location: '/tai-khoan',
        extra: [
          attachmentPickerProvider.overrideWithValue(
            _FakePicker(_file('a.gif', 10)),
          ),
        ],
      );
      await tester.tap(find.text('Thêm ảnh'));
      await tester.pumpAndSettle();
      expect(find.text('Chỉ nhận ảnh PNG, JPEG hoặc WebP.'), findsOneWidget);
    });

    testWidgets('server từ chối (ProblemDetails) ⇒ hiện câu tiếng Việt', (
      tester,
    ) async {
      final backend = _backend()
        ..on(
          'PUT /api/users/me/avatar',
          (_) => problemBody(400, code: 'avatar.invalid_type'),
        );
      await pumpApp(
        tester,
        backend: backend,
        location: '/tai-khoan',
        extra: [
          attachmentPickerProvider.overrideWithValue(
            _FakePicker(_file('fake.png', 10)),
          ),
        ],
      );
      await tester.tap(find.text('Thêm ảnh'));
      await tester.pumpAndSettle();
      expect(find.text('Chỉ nhận ảnh PNG, JPEG hoặc WebP.'), findsOneWidget);
    });

    testWidgets('có ảnh ⇒ "Xoá ảnh" gọi DELETE rồi về "Thêm ảnh"', (
      tester,
    ) async {
      final backend = _backend(avatarUrl: '/api/users/u/avatar?v=1')
        ..on('DELETE /api/users/me/avatar', (_) => jsonBody(null, status: 204));
      final c = await pumpApp(tester, backend: backend, location: '/tai-khoan');
      expect(find.text('Xoá ảnh'), findsOneWidget);

      await tester.tap(find.text('Xoá ảnh'));
      await tester.pumpAndSettle();

      expect(
        backend.api.requests.where((r) => r.method == 'DELETE'),
        hasLength(1),
      );
      final state = c.read(authControllerProvider) as AuthAuthenticated;
      expect(state.user.avatarUrl, isNull);
      expect(find.text('Thêm ảnh'), findsOneWidget);
    });
  });
}
