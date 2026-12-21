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
  const new({
    required this.kind,
    required this.fromUserId,
    required this.at,
    this.targetUserId,
  });

  /// Sự kiện `ReactionReceived`; [receivedAt] dùng làm mốc thời gian (giờ
  /// máy) để không phụ thuộc lệch đồng hồ server.
  static ClassReaction? tryParse(Object? raw, {required DateTime receivedAt}) {
    if (raw is! Map) return null;
    final kind = ReactionKind.parse(raw['kind']);
    final from = raw['fromUserId'];
    if (kind == null || from is! String) return null;
    final target = raw['targetUserId'];
    return ClassReaction(
      kind: kind,
      fromUserId: from,
      at: receivedAt,
      targetUserId: target is String ? target : null,
    );
  }

  final ReactionKind kind;
  final String fromUserId;
  final DateTime at;

  /// Lớp nhóm: học viên bị gia sư hạ tay (`null` = người gửi tự hạ / 1-1).
  final String? targetUserId;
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

/// Phía gia sư: giữ cảm xúc gần đây, ai đang giơ tay (lớp nhóm nhiều học
/// viên), phát luồng để vẽ biểu tượng bay lên. Phía học viên ([asTutor] =
/// false): nhớ mình đang giơ tay, bị gia sư hạ tay (cả lớp hoặc đúng mình).
class ReactionsController extends ChangeNotifier {
  new({DateTime Function()? now, this.asTutor = true, this.selfId})
    : _now = now ?? DateTime.now;

  final bool asTutor;

  /// Id của mình (học viên lớp nhóm: nhận ra lệnh hạ tay dành cho mình).
  final String? selfId;

  final DateTime Function() _now;
  final List<ClassReaction> _recent = [];
  final _floating = StreamController<ClassReaction>.broadcast();
  bool _handRaised = false;
  final List<String> _raisedBy = [];
  bool _disposed = false;

  /// Biểu tượng cần bay lên (chỉ "Đã hiểu", "Chậm lại", "Giơ tay").
  Stream<ClassReaction> get floating => _floating.stream;

  /// Có học viên đang giơ tay (gia sư) / mình đang giơ tay (học viên).
  bool get handRaised => _handRaised || (asTutor && _raisedBy.isNotEmpty);

  /// Những người đang giơ tay, theo thứ tự giơ (gia sư lớp nhóm).
  List<String> get raisedBy => List.unmodifiable(_raisedBy);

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
        if (!_raisedBy.contains(r.fromUserId)) _raisedBy.add(r.fromUserId);
      case ReactionKind.lowerHand:
        _lower(r);
      case ReactionKind.understood || ReactionKind.slowDown:
        break;
    }
    if (r.kind != ReactionKind.lowerHand && !_floating.isClosed) {
      _floating.add(r);
    }
    _notify();
  }

  void _lower(ClassReaction r) {
    final target = r.targetUserId;
    if (target != null) {
      _raisedBy.remove(target);
      if (target == selfId) _handRaised = false;
    } else if (_raisedBy.remove(r.fromUserId)) {
      // Học viên tự hạ tay.
    } else {
      // Gia sư hạ tay không chỉ định (buổi 1-1): hạ hết.
      _raisedBy.clear();
      _handRaised = false;
    }
  }

  /// Một người rời phòng (lớp nhóm): bỏ tay đang giơ của họ.
  void forget(String userId) {
    if (_raisedBy.remove(userId)) _notify();
  }

  /// Gia sư vừa hạ tay [userId] (cập nhật ngay, không chờ vọng lại).
  void lowered(String userId) {
    if (_raisedBy.remove(userId)) _notify();
  }

  /// Ghi nhận cảm xúc mình vừa gửi (học viên: trạng thái giơ tay của mình).
  void sent(ReactionKind kind) {
    if (kind == ReactionKind.raiseHand) _handRaised = true;
    if (kind == ReactionKind.lowerHand) {
      _handRaised = false;
      if (asTutor) _raisedBy.clear();
    }
    _notify();
  }

  /// Đối phương rời phòng: bỏ tín hiệu cũ (giơ tay, mức hiểu).
  void reset() {
    if (_recent.isEmpty && !_handRaised && _raisedBy.isEmpty) return;
    _recent.clear();
    _raisedBy.clear();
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
