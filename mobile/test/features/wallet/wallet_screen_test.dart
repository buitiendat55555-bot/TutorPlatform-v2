import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_transaction.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';
import 'package:tutorplatform/features/wallet/presentation/wallet_controllers.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

Map<String, Object?> _wallet({
  num available = 1250000,
  num escrow = 375000,
  num hold = 50000,
}) => {'available': available, 'escrow': escrow, 'withdrawalHold': hold};

TestBackend _backend({
  Map<String, Object?>? wallet,
  List<Map<String, Object?>>? txs,
  int totalCount = 0,
  List<RequestOptions>? txQueries,
  bool failTx = false,
  bool failBalance = false,
}) {
  final items = txs ?? const <Map<String, Object?>>[];
  return TestBackend(refreshToken: 'rt')
    ..refreshHandler = ((o) => jsonBody(authJson()))
    ..on(
      'GET /api/wallet',
      (_) => failBalance
          ? problemBody(500, title: 'boom')
          : jsonBody(wallet ?? _wallet()),
    )
    ..on('GET /api/wallet/transactions', (o) {
      txQueries?.add(o);
      if (failTx) return problemBody(500, title: 'boom');
      final page = o.queryParameters['page']! as int;
      final size = o.queryParameters['pageSize']! as int;
      final from = (page - 1) * size;
      final slice = from >= items.length
          ? <Map<String, Object?>>[]
          : items.sublist(from, (from + size).clamp(0, items.length));
      return jsonBody(
        paged(
          slice,
          page: page,
          pageSize: size,
          totalCount: totalCount == 0 ? items.length : totalCount,
        ),
      );
    });
}

void main() {
  group('Ví', () {
    testWidgets('ba số dư: dùng được, đang giữ, chờ rút', (tester) async {
      await pumpApp(tester, backend: _backend(), location: '/vi');
      expect(find.text('1.250.000 ₫'), findsOneWidget);
      expect(find.text('375.000 ₫'), findsOneWidget);
      expect(find.text('50.000 ₫'), findsOneWidget);
      expect(find.text('Đang giữ'), findsOneWidget);
      expect(find.text('Chờ rút'), findsOneWidget);
    });

    testWidgets('chưa có giao dịch ⇒ trạng thái rỗng', (tester) async {
      await pumpApp(tester, backend: _backend(), location: '/vi');
      expect(find.text('Chưa có giao dịch nào'), findsOneWidget);
    });

    testWidgets('nhãn theo journalType và dấu số tiền', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(
          txs: [
            walletTxJson(),
            walletTxJson(
              id: 'tx-2',
              journalType: 'Release',
              account: 'Available',
              amount: 300000,
              description: 'Giải ngân buổi học',
              bookingId: null,
            ),
            walletTxJson(
              id: 'tx-3',
              journalType: 'Refund',
              account: 'Available',
              amount: -75000,
              description: 'Hoàn tiền',
              bookingId: null,
            ),
          ],
        ),
        location: '/vi',
      );
      // Mô tả hiển thị đúng; badge theo loại bút toán.
      expect(find.text('Thanh toán lịch học Toán'), findsOneWidget);
      expect(find.text('Đang giữ'), findsWidgets);
      expect(find.text('Đã giải ngân'), findsOneWidget);
      expect(find.text('+300.000 ₫'), findsOneWidget);
      // Giao dịch thứ ba nằm dưới màn đầu (dòng ví có vùng chạm 48dp).
      await tester.scrollUntilVisible(
        find.textContaining('-75.000'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Hoàn tiền'), findsWidgets);
      expect(find.text('-75.000 ₫'), findsOneWidget);
      // Chỉ bút toán có bookingId mới dẫn tới lịch học.
      expect(find.text('Xem lịch học'), findsOneWidget);
    });

    testWidgets('mọi journalType đều có nhãn riêng', (tester) async {
      for (final type in JournalType.values) {
        expect(
          WalletTransaction.fromJson(walletTxJson(journalType: _wire(type)))
              .journalType,
          type == JournalType.unknown ? JournalType.unknown : type,
        );
      }
    });

    testWidgets('phân trang: cuộn tới cuối tải trang 2', (tester) async {
      final queries = <RequestOptions>[];
      final txs = [
        for (var i = 0; i < 25; i++)
          walletTxJson(id: 'tx-$i', description: 'Giao dịch số $i'),
      ];
      await pumpApp(
        tester,
        backend: _backend(txs: txs, txQueries: queries),
        location: '/vi',
      );
      expect(queries.map((q) => q.queryParameters['page']), [1]);
      expect(queries.first.queryParameters['pageSize'], 20);

      final list = find.byType(Scrollable).first;
      await tester.dragUntilVisible(
        find.text('Giao dịch số 19'),
        list,
        const Offset(0, -300),
      );
      await tester.pumpAndSettle();
      await tester.drag(list, const Offset(0, -2000));
      await tester.pumpAndSettle();
      expect(queries.map((q) => q.queryParameters['page']), [1, 2]);
      expect(find.text('Giao dịch số 24'), findsOneWidget);
    });

    testWidgets('lỗi lịch sử ⇒ Thử lại; số dư vẫn hiển thị', (tester) async {
      var fail = true;
      final b = _backend(txs: [walletTxJson()])
        ..on(
          'GET /api/wallet/transactions',
          (_) => fail
              ? problemBody(500, title: 'boom')
              : jsonBody(paged([walletTxJson()])),
        );
      await pumpApp(tester, backend: b, location: '/vi');
      expect(find.text('1.250.000 ₫'), findsOneWidget);
      expect(find.text('Thử lại'), findsOneWidget);
      fail = false;
      await tester.tap(find.text('Thử lại'));
      await tester.pumpAndSettle();
      expect(find.text('Thanh toán lịch học Toán'), findsOneWidget);
    });

    testWidgets('lỗi số dư ⇒ Thử lại', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(failBalance: true),
        location: '/vi',
      );
      expect(find.text('Thử lại'), findsOneWidget);
    });

    testWidgets(
      'sau sự kiện Payout* (invalidate) ⇒ số dư và lịch sử cập nhật',
      (tester) async {
        var available = 1250000;
        final b = _backend()
          ..on(
            'GET /api/wallet',
            (_) => jsonBody(_wallet(available: available)),
          );
        final container = await pumpApp(tester, backend: b, location: '/vi');
        expect(find.text('1.250.000 ₫'), findsOneWidget);

        available = 1550000;
        container.read(walletRefresherProvider)();
        await tester.pumpAndSettle();
        expect(find.text('1.550.000 ₫'), findsOneWidget);
        expect(b.api.count('/api/wallet'), 2);
        expect(b.api.count('/api/wallet/transactions'), 2);
      },
    );

    testWidgets('kéo để làm mới tải lại cả số dư và lịch sử', (tester) async {
      final b = _backend(txs: [walletTxJson()]);
      await pumpApp(tester, backend: b, location: '/vi');
      await tester.fling(
        find.byType(Scrollable).first,
        const Offset(0, 400),
        1000,
      );
      await tester.pumpAndSettle();
      expect(b.api.count('/api/wallet'), 2);
      expect(b.api.count('/api/wallet/transactions'), 2);
    });
  });

  test('WalletTransaction đọc số tiền âm và journalType lạ', () {
    final tx = WalletTransaction.fromJson(
      walletTxJson(amount: -50000.0, journalType: 'SomethingNew'),
    );
    expect(tx.amount, -50000);
    expect(tx.journalType, JournalType.unknown);
  });

  test(
    'số dư ví tải lại khi đổi tài khoản (không giữ cache người cũ)',
    () async {
      final b = _backend();
      final c = ProviderContainer(overrides: b.overrides);
      addTearDown(c.dispose);
      c.read(authControllerProvider);
      for (var i = 0; i < 50; i++) {
        await Future<void>.delayed(Duration.zero);
        if (c.read(authControllerProvider) is AuthAuthenticated) break;
      }
      c.listen(walletBalanceProvider, (_, _) {});
      expect((await c.read(walletBalanceProvider.future)).available, 1250000);
      expect(b.api.count('/api/wallet'), 1);

      await c.read(authControllerProvider.notifier).signOut();
      await Future<void>.delayed(const Duration(milliseconds: 20));

      expect(b.api.count('/api/wallet'), 2);
    },
  );
}

String _wire(JournalType t) => switch (t) {
  JournalType.unknown => 'Whatever',
  _ => t.name[0].toUpperCase() + t.name.substring(1),
};
