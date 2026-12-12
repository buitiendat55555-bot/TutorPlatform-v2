import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/auth/safe_next.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_user.dart';

AuthAuthenticated _user(List<String> roles, {AppRole? active}) =>
    AuthAuthenticated(
      user: AuthUser(id: '1', email: 'a@b.vn', fullName: 'A', roles: roles),
      activeRole: active ?? AppRole.tryParse(roles.first)!,
    );

String? _redirect(AuthState auth, String location) =>
    computeRedirect(auth, Uri.parse(location));

void main() {
  group('đặt lịch và thanh toán', () {
    test('khách vào /dat-lich => đăng nhập kèm next', () {
      expect(
        _redirect(const AuthAnonymous(), '/dat-lich/t-1'),
        '/dang-nhap?next=%2Fdat-lich%2Ft-1',
      );
      expect(
        _redirect(const AuthAnonymous(), '/payments/result?txnRef=X'),
        '/dang-nhap?next=%2Fpayments%2Fresult%3FtxnRef%3DX',
      );
    });

    test('chỉ học viên đặt lịch; gia sư thuần bị chặn', () {
      expect(_redirect(_user(['Student']), '/dat-lich/t-1'), isNull);
      expect(_redirect(_user(['Tutor']), '/dat-lich/t-1'), AppRoutes.forbidden);
    });

    test('Quiz Battle chỉ dành cho học viên', () {
      for (final path in ['/dau-tri', '/dau-tri/tran/m-1']) {
        expect(_redirect(_user(['Student']), path), isNull);
        expect(_redirect(_user(['Tutor']), path), AppRoutes.forbidden);
        expect(
          _redirect(const AuthAnonymous(), path),
          startsWith('/dang-nhap'),
        );
      }
    });

    test('khách vẫn xem được tìm kiếm và hồ sơ gia sư', () {
      expect(_redirect(const AuthAnonymous(), '/tim-gia-su?q=toan'), isNull);
      expect(_redirect(const AuthAnonymous(), '/gia-su/t-1'), isNull);
    });
  });

  group('khách', () {
    const guest = AuthAnonymous();

    test('route bảo vệ => /dang-nhap?next=<đường dẫn>', () {
      expect(
        _redirect(guest, '/bookings/42'),
        '/dang-nhap?next=%2Fbookings%2F42',
      );
      expect(
        _redirect(guest, '/hoc-vien/lich-hoc?tab=2'),
        '/dang-nhap?next=%2Fhoc-vien%2Flich-hoc%3Ftab%3D2',
      );
    });

    test('trang công khai không bị chuyển', () {
      for (final path in [
        '/',
        '/tim-gia-su',
        '/gia-su/abc',
        '/dang-nhap',
        '/dang-ky',
        '/quen-mat-khau',
        '/kiem-tra-email',
      ]) {
        expect(_redirect(guest, path), isNull, reason: path);
      }
    });

    test('tab cần đăng nhập (tin nhắn, ví, tài khoản) bị chặn', () {
      for (final path in ['/tin-nhan', '/vi', '/tai-khoan', '/thong-bao']) {
        expect(_redirect(guest, path), startsWith('/dang-nhap?next='));
      }
    });

    test('rời màn khởi động: quay lại đúng nơi định tới', () {
      expect(_redirect(guest, '/khoi-dong?next=%2Ftim-gia-su'), '/tim-gia-su');
      expect(_redirect(guest, '/khoi-dong'), '/');
    });
  });

  group('open redirect (next)', () {
    test('safeNext chỉ nhận đường dẫn nội bộ', () {
      expect(safeNext('/vi'), '/vi');
      expect(safeNext('/bookings/1?x=1'), '/bookings/1?x=1');
      expect(safeNext('//evil.com'), isNull);
      expect(safeNext(r'/\evil.com'), isNull);
      expect(safeNext('https://evil.com'), isNull);
      expect(safeNext('evil.com'), isNull);
      expect(safeNext('/a\nb'), isNull);
      expect(safeNext(r'/a\b'), isNull);
      expect(safeNext(null), isNull);
    });

    test('đã đăng nhập mà next độc hại => về trang chủ vai trò', () {
      final student = _user(['Student']);
      expect(_redirect(student, '/dang-nhap?next=%2F%2Fevil.com'), '/');
      expect(_redirect(student, '/dang-nhap?next=https%3A%2F%2Fevil.com'), '/');
    });

    test('đã đăng nhập, next hợp lệ => tới next', () {
      expect(
        _redirect(_user(['Student']), '/dang-nhap?next=%2Fbookings%2F42'),
        '/bookings/42',
      );
    });
  });

  group('đã đăng nhập', () {
    test('Đợt 12: next của tài khoản trước, vai trò mới không mở được => '
        'trang chủ vai trò', () {
      expect(
        _redirect(
          _user(['Student']),
          '/dang-nhap?next=%2Fgia-su-cua-toi%2Ftai-khoan',
        ),
        '/',
      );
      expect(
        _redirect(_user(['Tutor']), '/dang-nhap?next=%2Fhoc-vien%2Flich-hoc'),
        '/gia-su-cua-toi',
      );
      // Vai trò mở được thì vẫn giữ next.
      expect(
        _redirect(
          _user(['Tutor']),
          '/dang-nhap?next=%2Fgia-su-cua-toi%2Flich-day',
        ),
        '/gia-su-cua-toi/lich-day',
      );
    });

    test('next có mã % lạ vẫn chuyển hướng bình thường', () {
      // Phòng vệ: route guard đọc next bằng Uri.tryParse, chuỗi lạ không làm
      // router ném lỗi ("/%zz" hiện được Dart tự mã hoá lại).
      expect(
        () => _redirect(_user(['Student']), '/dang-nhap?next=%2F%25zz'),
        returnsNormally,
      );
    });

    test('vào trang khách => trang chủ theo vai trò', () {
      expect(_redirect(_user(['Student']), '/dang-nhap'), '/');
      expect(_redirect(_user(['Tutor']), '/dang-ky'), '/gia-su-cua-toi');
      expect(_redirect(_user(['Admin']), '/dang-nhap'), '/quan-tri');
    });

    test('sai vai trò => màn không có quyền', () {
      expect(
        _redirect(_user(['Student']), '/gia-su-cua-toi'),
        '/khong-co-quyen',
      );
      expect(
        _redirect(_user(['Student']), '/gia-su-cua-toi/lich-day'),
        '/khong-co-quyen',
      );
      expect(
        _redirect(_user(['Tutor']), '/hoc-vien/lich-hoc'),
        '/khong-co-quyen',
      );
      expect(_redirect(_user(['Student']), '/quan-tri'), '/khong-co-quyen');
    });

    test('đúng vai trò, hoặc có cả hai vai trò => cho qua', () {
      expect(_redirect(_user(['Tutor']), '/gia-su-cua-toi'), isNull);
      expect(_redirect(_user(['Student']), '/hoc-vien/lich-hoc'), isNull);
      final both = _user(['Student', 'Tutor'], active: AppRole.tutor);
      expect(_redirect(both, '/hoc-vien/lich-hoc'), isNull);
      expect(_redirect(both, '/gia-su-cua-toi'), isNull);
    });

    test('rút tiền chỉ dành cho gia sư; trợ giảng AI cần đăng nhập', () {
      expect(_redirect(_user(['Tutor']), '/vi/rut-tien'), isNull);
      expect(
        _redirect(_user(['Student']), '/vi/rut-tien'),
        AppRoutes.forbidden,
      );
      expect(
        _redirect(const AuthAnonymous(), '/tro-giang'),
        '/dang-nhap?next=%2Ftro-giang',
      );
      expect(_redirect(_user(['Student']), '/tro-giang'), isNull);
      expect(_redirect(_user(['Tutor']), '/tro-giang/c-1'), isNull);
      expect(_redirect(_user(['Student']), '/tim-gia-su/goi-y'), isNull);
      expect(
        _redirect(_user(['Tutor']), '/tim-gia-su/goi-y'),
        AppRoutes.forbidden,
      );
    });

    test('quản trị chỉ có một màn trên mobile', () {
      expect(_redirect(_user(['Admin']), '/tin-nhan'), '/quan-tri');
      expect(_redirect(_user(['Admin']), '/quan-tri'), isNull);
    });
  });

  group('đang khôi phục phiên', () {
    test('mọi đường dẫn đi qua màn khởi động và nhớ nơi định tới', () {
      expect(
        _redirect(const AuthUnknown(), '/bookings/9'),
        '/khoi-dong?next=%2Fbookings%2F9',
      );
      expect(_redirect(const AuthUnknown(), '/khoi-dong?next=%2F'), isNull);
    });

    test('khôi phục xong với tài khoản học viên => tới nơi định tới', () {
      expect(
        _redirect(_user(['Student']), '/khoi-dong?next=%2Fbookings%2F9'),
        '/bookings/9',
      );
      expect(_redirect(_user(['Tutor']), '/khoi-dong'), '/gia-su-cua-toi');
    });
  });

  test('loginLocation lọc next không an toàn', () {
    expect(loginLocation('//evil.com'), '/dang-nhap');
    expect(loginLocation('/vi'), '/dang-nhap?next=%2Fvi');
    expect(loginLocation(), '/dang-nhap');
  });
}
