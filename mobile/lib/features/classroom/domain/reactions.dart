import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';

/// Cảm xúc nhanh trong phòng học (tên trên dây khớp `ClassroomReactionKinds`).
enum ReactionKind {
  understood('understood'),
  slowDown('slow_down'),
  raiseHand('raise_hand'),
  lowerHand('lower_hand');

  new(this.wire);

  final String wire;

  static ReactionKind? parse(Object? value) {
    for (final k in values) {
      if (k.wire == value) return k;
    }
    return null;
  }
}

@immutable
class ClassReaction {
  const new({required this.kind, required this.fromUserId, required this.at});

  /// Sự kiện `ReactionReceived`; [receivedAt] dùng làm mốc thời gian (giờ
  /// máy) để không phụ thuộc lệch đồng hồ server.
  static ClassReaction? tryParse(Object? raw, {required DateTime receivedAt}) {
    if (raw is! Map) return null;
    final kind = ReactionKind.parse(raw['kind']);
    final from = raw['fromUserId'];
    if (kind == null || from is! String) return null;
    return ClassReaction(kind: kind, fromUserId: from, at: receivedAt);
  }

  final ReactionKind kind;
  final String fromUserId;
  final DateTime at;
}

/// Thanh "mức hiểu bài" của lớp: trung bình có trọng số giảm dần theo thời
/// gian (nửa đời [halfLife]) giữa "Đã hiểu" (+) và "Chậm lại" (−), làm trơn
/// Laplace (thêm 1 ảo mỗi bên) để một tín hiệu đơn lẻ không đẩy thanh tới
/// 0 % hay 100 %. Không có tín hiệu trong [window] ⇒ `null` ("chưa có tín
/// hiệu").
abstract final class UnderstandingMeter {
  static const Duration halfLife = Duration(seconds: 90);
  static const Duration window = Duration(minutes: 5);

  static double? levelAt(Iterable<ClassReaction> reactions, DateTime now) {
    var up = 0.0;
    var down = 0.0;
    var any = false;
    for (final r in reactions) {
      final age = now.difference(r.at);
      if (age > window) continue;
      final w = math.pow(
        0.5,
        math.max(0, age.inMilliseconds) / halfLife.inMilliseconds,
      );
      switch (r.kind) {
        case ReactionKind.understood:
          up += w;
          any = true;
        case ReactionKind.slowDown:
          down += w;
          any = true;
        case ReactionKind.raiseHand || ReactionKind.lowerHand:
          break;
      }
    }
    if (!any) return null;
    return (up + 1) / (up + down + 2);
  }
}

/// Phía gia sư: giữ cảm xúc gần đây, trạng thái giơ tay, phát luồng để vẽ
/// biểu tượng bay lên. Phía học viên: nhớ mình đang giơ tay.
class ReactionsController extends ChangeNotifier {
  new({DateTime Function()? now}) : _now = now ?? DateTime.now;

  final DateTime Function() _now;
  final List<ClassReaction> _recent = [];
  final _floating = StreamController<ClassReaction>.broadcast();
  bool _handRaised = false;
  bool _disposed = false;

  /// Biểu tượng cần bay lên (chỉ "Đã hiểu", "Chậm lại", "Giơ tay").
  Stream<ClassReaction> get floating => _floating.stream;

  /// Có học viên đang giơ tay (gia sư) / mình đang giơ tay (học viên).
  bool get handRaised => _handRaised;

  /// Mức hiểu bài hiện tại 0..1, `null` nếu chưa có tín hiệu.
  double? get level => UnderstandingMeter.levelAt(_recent, _now());

  int countOf(ReactionKind kind) {
    final from = _now().subtract(UnderstandingMeter.window);
    return _recent.where((r) => r.kind == kind && r.at.isAfter(from)).length;
  }

  void _notify() {
    if (!_disposed) notifyListeners();
  }

  /// Nhận cảm xúc từ người khác.
  void receive(ClassReaction r) {
    if (_disposed) return;
    final cutoff = _now().subtract(UnderstandingMeter.window);
    _recent
      ..removeWhere((e) => e.at.isBefore(cutoff))
      ..add(r);
    switch (r.kind) {
      case ReactionKind.raiseHand:
        _handRaised = true;
      case ReactionKind.lowerHand:
        _handRaised = false;
      case ReactionKind.understood || ReactionKind.slowDown:
        break;
    }
    if (r.kind != ReactionKind.lowerHand && !_floating.isClosed) {
      _floating.add(r);
    }
    _notify();
  }

  /// Ghi nhận cảm xúc mình vừa gửi (học viên: trạng thái giơ tay của mình).
  void sent(ReactionKind kind) {
    if (kind == ReactionKind.raiseHand) _handRaised = true;
    if (kind == ReactionKind.lowerHand) _handRaised = false;
    _notify();
  }

  /// Đối phương rời phòng: bỏ tín hiệu cũ (giơ tay, mức hiểu).
  void reset() {
    if (_recent.isEmpty && !_handRaised) return;
    _recent.clear();
    _handRaised = false;
    _notify();
  }

  @override
  void dispose() {
    _disposed = true;
    unawaited(_floating.close());
    super.dispose();
  }
}
