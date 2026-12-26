import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_manager.dart';
import 'package:tutorplatform/core/realtime/realtime_errors.dart';
import 'package:tutorplatform/features/classroom/domain/attendance.dart';
import 'package:tutorplatform/features/classroom/domain/break_timer.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/poll.dart';
import 'package:tutorplatform/features/classroom/domain/qna.dart';
import 'package:tutorplatform/features/classroom/domain/reactions.dart';
import 'package:tutorplatform/features/classroom/domain/whiteboard_state.dart';

/// Mã lỗi nghĩa là buổi học không còn vào được ⇒ màn "Buổi học đã kết thúc".
const Set<String> classroomEndedCodes = {
  'classroom.session_unavailable',
  'classroom.outside_window',
};

enum RoomNoticeKind { peerJoined, peerLeft, boardCleared, snapshotSaved, error }

/// Thông báo thoáng qua (snackbar); UI dịch sang tiếng Việt.
@immutable
class RoomNotice {
  const new(this.kind, {this.name, this.count, this.message});

  final RoomNoticeKind kind;
  final String? name;
  final int? count;

  /// Dành cho `error`: câu tiếng Việt đã dựng.
  final String? message;
}

/// Phòng học `/hubs/classroom` của một buổi: `JoinSession` khi hub kết nối (và
/// lại sau mỗi lần nối lại, vì kết nối mới chưa ở phòng nào), người trong
/// phòng, bảng trắng, chuyển tín hiệu WebRTC. Nét/undo đi qua hàng đợi <= 50
/// sự kiện/giây (server giới hạn 60).
class ClassroomRoomController extends ChangeNotifier {
  new({
    required this._hub,
    required this.sessionId,
    required this.myId,
    required this._onSignal,
    required this._onPeerChanged,
    void Function(BreakTimerConfig config)? onBreakTimer,
    void Function(ClassReaction reaction)? onReaction,
    void Function(List<Participant> peers)? onPeersChanged,
    void Function(String event, Map<Object?, Object?> payload)? onLiveQuiz,
    void Function()? onJoined,
    void Function(String name, String kind)? onGuestReaction,
    DateTime Function()? now,
  }) : _onGuestReaction = onGuestReaction ?? _ignore2,
       _onBreakTimer = onBreakTimer ?? _ignore,
       _onPeersChanged = onPeersChanged ?? _ignore,
       _onLiveQuiz = onLiveQuiz ?? _ignore2,
       _onJoined = onJoined ?? _ignore0,
       _onReaction = onReaction ?? _ignore,
       _now = now ?? DateTime.now {
    board = WhiteboardState(
      userId: myId,
      onStroke: (s) => _queue.push(_Outgoing.draw(s)),
      onUndo: (id) => _queue.push(_Outgoing.undo(id)),
    );
    _queue = RateLimitedQueue<_Outgoing>(_sendOutgoing);
  }

  final HubManager _hub;
  final String sessionId;
  final String myId;
  final void Function(SignalMessage message) _onSignal;
  final void Function({required bool present}) _onPeerChanged;
  final void Function(BreakTimerConfig config) _onBreakTimer;
  final void Function(ClassReaction reaction) _onReaction;
  final void Function(List<Participant> peers) _onPeersChanged;
  final void Function(String event, Map<Object?, Object?> payload) _onLiveQuiz;
  final void Function() _onJoined;

  /// Khách (mã QR, Đợt 16) thả cảm xúc: tên khách + `understood|slow_down`.
  final void Function(String name, String kind) _onGuestReaction;
  final DateTime Function() _now;

  static void _ignore(Object? _) {}
  static void _ignore2(Object? _, Object? _) {}
  static void _ignore0() {}

  late final WhiteboardState board;
  late final RateLimitedQueue<_Outgoing> _queue;

  final _notices = StreamController<RoomNotice>.broadcast();
  final List<void Function()> _cleanups = [];
  bool _started = false;
  bool _disposed = false;
  bool _joined = false;
  bool _joining = false;
  bool _saving = false;
  Object? _joinError;
  String? _endedCode;
  final Map<String, Participant> _peers = {};
  bool _lectureRecording = false;
  List<QnaQuestion> _qna = const [];
  Set<String> _qnaLiked = const {};
  ClassPoll? _poll;
  int? _myVote;
  AttendanceWatch _attendanceWatch = AttendanceWatch.off;
  final Map<String, StudentAttendance> _attendance = {};

  /// Ngưỡng nhắc treo máy gia sư đang đặt (ADR 0030).
  AttendanceWatch get attendanceWatch => _attendanceWatch;

  /// Báo cáo treo máy gần nhất theo học viên (chỉ máy gia sư nhận được).
  Map<String, StudentAttendance> get attendance =>
      Map.unmodifiable(_attendance);

  /// Hỏi đáp ẩn danh (Đợt 17): chưa trả lời trước, nhiều thích trước.
  List<QnaQuestion> get qna => _qna;

  /// Câu mình đã thích.
  Set<String> get qnaLiked => _qnaLiked;

  /// Số câu chưa trả lời (huy hiệu trên nút Hỏi đáp).
  int get qnaOpenCount => _qna.where((q) => !q.answered).length;

  /// Bình chọn nhanh hiện hành (Đợt 17), `null` nếu gia sư chưa mở.
  ClassPoll? get poll => _poll;

  /// Lựa chọn của mình trong bình chọn hiện hành.
  int? get myVote => _myVote;

  /// Có bình chọn đang mở mà mình (học viên) chưa chọn — chấm trên nút.
  bool get pollNeedsVote => _poll != null && !_poll!.closed && _myVote == null;

  Stream<RoomNotice> get notices => _notices.stream;
  bool get joined => _joined;
  bool get saving => _saving;
  Object? get joinError => _joinError;

  /// Mã lỗi khiến buổi học không còn vào được (nếu có).
  String? get endedCode => _endedCode;

  /// Người khác đầu tiên trong phòng (buổi 1-1: đối phương).
  Participant? get peer => _peers.values.firstOrNull;

  /// Mọi người khác đang trong phòng, theo thứ tự vào (lớp nhóm).
  List<Participant> get peers => List.unmodifiable(_peers.values);

  void _peersChanged() {
    _onPeerChanged(present: _peers.isNotEmpty);
    _onPeersChanged(peers);
  }

  /// Gia sư đang bật ghi lời giảng (hiện dải "Đang ghi" cho cả hai bên).
  bool get lectureRecording => _lectureRecording;

  /// Lúc (giờ máy) nhận đoạn lời giảng đã chép gần nhất
  /// (`LectureSegmentAdded`);
  /// `null` nếu từ lúc vào phòng chưa có đoạn nào.
  DateTime? get lastLectureAt => _lastLectureAt;
  DateTime? _lastLectureAt;

  /// Các đoạn lời giảng đã chép nhận được từ lúc vào phòng (Đợt 12: khung
  /// "lời giảng trực tiếp"), cũ trước mới sau, giữ tối đa [maxLectureLines].
  List<String> get lectureLines => List.unmodifiable(_lectureLines);
  final List<String> _lectureLines = [];
  final Set<String> _lectureSegmentIds = {};

  static const int maxLectureLines = 40;

  /// Có lời giảng trong [window] gần nhất (mặc định 3 phút, khớp server).
  bool hasRecentLecture([Duration window = const Duration(minutes: 3)]) {
    final at = _lastLectureAt;
    return at != null && _now().difference(at) <= window;
  }

  HubStatus get hubStatus => _hub.statusOf(HubName.classroom);

  void _notify() {
    if (!_disposed) notifyListeners();
  }

  void _emit(RoomNotice n) {
    if (!_disposed && !_notices.isClosed) _notices.add(n);
  }

  bool _mine(Object? e) => e is Map && e['sessionId'] == sessionId;

  /// Mở hub và vào phòng. Gọi một lần.
  void start() {
    if (_started) return;
    _started = true;
    _cleanups.add(_hub.acquire(HubName.classroom));
    void on(String event, void Function(Map<Object?, Object?> e) handler) {
      _cleanups.add(
        _hub.on(HubName.classroom, event, (args) {
          final e = args?.firstOrNull;
          if (e is Map && _mine(e)) handler(e);
        }),
      );
    }

    on('PeerJoined', (e) {
      final id = e['userId'];
      if (id is! String || id == myId) return;
      final p = Participant(
        userId: id,
        fullName: (e['fullName'] as String?) ?? '',
      );
      _peers[id] = p;
      _attendance.remove(id);
      _emit(RoomNotice(RoomNoticeKind.peerJoined, name: p.fullName));
      _peersChanged();
      _notify();
    });
    on('PeerLeft', (e) {
      final id = e['userId'];
      if (id == myId) return;
      final p = _peers.remove(id);
      if (p == null) return;
      // App ở nền quá 30 giây thì tự ngắt kết nối: giữ báo cáo "rời app" để
      // cảnh báo không biến mất đúng lúc cần.
      if (!(_attendance[id]?.report.leftApp ?? false)) _attendance.remove(id);
      _emit(RoomNotice(RoomNoticeKind.peerLeft, name: p.fullName));
      _peersChanged();
      _notify();
    });
    on('StrokeDrawn', (e) {
      final stroke = Stroke.tryParse(e['stroke']);
      if (stroke != null) board.add(stroke);
    });
    on('StrokeUndone', (e) {
      final id = e['strokeId'];
      if (id is String) board.remove([id]);
    });
    on('BoardCleared', (e) {
      board.clear();
      _emit(RoomNotice(RoomNoticeKind.boardCleared, name: peer?.fullName));
    });
    on('LectureRecordingChanged', (e) {
      final recording = e['recording'];
      if (recording is bool) {
        _applyLectureRecording(recording);
        _notify();
      }
    });
    on('LectureSegmentAdded', (e) {
      final text = e['text'];
      final id = e['id'];
      // Nối lại SignalR có thể phát lại cùng đoạn: bỏ qua đoạn đã có (theo id).
      if (id is String && !_lectureSegmentIds.add(id)) return;
      if (text is String && text.trim().isNotEmpty) {
        _lastLectureAt = _now();
        _lectureLines.add(text.trim());
        if (_lectureLines.length > maxLectureLines) _lectureLines.removeAt(0);
        _notify();
      }
    });
    on('BreakTimerChanged', (e) {
      final config = BreakTimerConfig.tryParse(e, receivedAt: _now());
      if (config != null) _onBreakTimer(config);
    });
    on('ReactionReceived', (e) {
      if (e['fromUserId'] == myId) return;
      final r = ClassReaction.tryParse(e, receivedAt: _now());
      if (r != null) _onReaction(r);
    });
    on('QnaChanged', (e) {
      final list = parseQnaQuestions(e);
      if (list != null) {
        _qna = list;
        _notify();
      }
    });
    on('PollChanged', (e) {
      final next = ClassPoll.tryParse(e);
      if (next == null) return;
      // Bình chọn mới ⇒ lựa chọn cũ không còn giá trị.
      if (_poll?.pollId != next.pollId) _myVote = null;
      _poll = next;
      _notify();
    });
    on('AttendanceWatchChanged', (e) {
      final next = AttendanceWatch.tryParse(e);
      if (next == null || next.revision <= _attendanceWatch.revision) return;
      _applyAttendanceWatch(next);
      _notify();
    });
    on('StudentAttendanceChanged', (e) {
      final s = StudentAttendance.tryParse(e, receivedAt: _now());
      if (s == null || !_attendanceWatch.enabled) return;
      _attendance[s.userId] = s;
      _notify();
    });
    on('GuestReactionReceived', (e) {
      final name = e['name'];
      final kind = e['kind'];
      if (name is String && kind is String) _onGuestReaction(name, kind);
    });
    for (final event in const [
      'LiveQuizStarted',
      'LiveQuizScoresChanged',
      'LiveQuizEnded',
    ]) {
      on(event, (e) => _onLiveQuiz(event, e));
    }
    on('SignalReceived', (e) {
      if (e['fromUserId'] == myId) return;
      final type = SignalType.parse(e['type']);
      if (type != null) {
        final from = e['fromUserId'];
        _onSignal(
          SignalMessage(
            type: type,
            payload: e['payload'],
            fromUserId: from is String ? from : null,
          ),
        );
      }
    });

    // Vào phòng mỗi khi hub (lại) kết nối: kết nối mới chưa ở phòng nào.
    final sub = _hub.statusChanges.listen((change) {
      if (change.$1 != HubName.classroom) return;
      if (change.$2 == HubStatus.connected) {
        unawaited(_join());
      } else {
        _joined = false;
        _notify();
      }
    });
    _cleanups.add(() => unawaited(sub.cancel()));
    if (_hub.isConnected(HubName.classroom)) unawaited(_join());
    _notify();
  }

  Future<void> _join() async {
    if (_joining || _disposed) return;
    _joining = true;
    try {
      final res = await _hub.invoke(HubName.classroom, 'JoinSession', [
        sessionId,
      ]);
      if (_disposed) return;
      final map = res is Map ? res : const <Object?, Object?>{};
      final strokes = <Stroke>[
        for (final s in (map['strokes'] as List?) ?? const <Object?>[])
          ?Stroke.tryParse(s),
      ];
      board.reset(strokes);
      final others = ((map['participants'] as List?) ?? const [])
          .whereType<Map<Object?, Object?>>()
          .map((p) => Participant.fromJson(p.cast<String, Object?>()))
          .where((p) => p.userId != myId);
      _peers
        ..clear()
        ..addEntries(others.map((p) => MapEntry(p.userId, p)));
      _lectureRecording = map['lectureRecording'] == true;
      final timer = BreakTimerConfig.tryParse(
        map['breakTimer'],
        receivedAt: _now(),
      );
      if (timer != null) _onBreakTimer(timer);
      _joined = true;
      _joinError = null;
      _peersChanged();
      unawaited(refreshQna());
      unawaited(refreshPoll());
      unawaited(refreshAttendance());
      _onJoined();
    } on Object catch (e) {
      if (_disposed) return;
      final code = realtimeErrorCode(e);
      if (code != null && classroomEndedCodes.contains(code)) {
        _endedCode = code;
      } else {
        _joinError = e;
      }
    } finally {
      _joining = false;
      _notify();
    }
  }

  /// Thử vào lại sau lỗi (nối lại hub nếu cần).
  void retry() {
    _joinError = null;
    _notify();
    if (_hub.isConnected(HubName.classroom)) {
      unawaited(_join());
    } else {
      _hub.retry(HubName.classroom);
    }
  }

  /// Gửi tín hiệu WebRTC tới đối phương (bỏ qua im lặng nếu hub đang nối lại).
  void sendSignal(Map<String, Object?> signal) {
    try {
      unawaited(
        _hub
            .invoke(HubName.classroom, 'SendSignal', [sessionId, signal])
            .then<void>((_) {})
            .catchError((Object e) => _fail(e, quiet: true)),
      );
    } on Object catch (e) {
      _fail(e, quiet: true);
    }
  }

  void _sendOutgoing(_Outgoing item) {
    final Future<Object?> call;
    try {
      call = item.stroke != null
          ? _hub.invoke(HubName.classroom, 'DrawStroke', [
              sessionId,
              item.stroke!.toJson(),
            ])
          : _hub.invoke(HubName.classroom, 'UndoStroke', [
              sessionId,
              item.undoId!,
            ]);
    } on Object catch (e) {
      _drawFailed(item, e);
      return;
    }
    unawaited(
      call.then<void>((_) {}).catchError((Object e) => _drawFailed(item, e)),
    );
  }

  void _drawFailed(_Outgoing item, Object error) {
    // Nét không lưu được (bảng đầy, quá nhanh, mất kết nối…) ⇒ gỡ khỏi bảng
    // cục bộ để hai bên khớp nhau.
    if (item.stroke != null) board.remove([item.stroke!.id]);
    _fail(error);
  }

  void _fail(Object error, {bool quiet = false}) {
    final code = realtimeErrorCode(error);
    if (code != null && classroomEndedCodes.contains(code)) {
      _endedCode = code;
      _notify();
      return;
    }
    if (!quiet) {
      _emit(
        RoomNotice(RoomNoticeKind.error, message: realtimeErrorMessage(error)),
      );
    }
  }

  /// Gia sư đặt đồng hồ giải lao (chu kỳ học/nghỉ, phút). Kết quả về qua
  /// `BreakTimerChanged` (gửi cho mọi thiết bị, kể cả mình).
  Future<void> setBreakTimer({
    required int studyMinutes,
    required int breakMinutes,
  }) async {
    try {
      await _hub.invoke(HubName.classroom, 'SetBreakTimer', [
        sessionId,
        {'studyMinutes': studyMinutes, 'breakMinutes': breakMinutes},
      ]);
    } on Object catch (e) {
      _fail(e);
    }
  }

  Future<void> stopBreakTimer() async {
    try {
      await _hub.invoke(HubName.classroom, 'StopBreakTimer', [sessionId]);
    } on Object catch (e) {
      _fail(e);
    }
  }

  /// Lần ghi mới (tắt → bật): khung lời giảng bắt đầu trống, không lẫn câu
  /// của lần ghi trước.
  void _applyLectureRecording(bool recording) {
    if (recording && !_lectureRecording) {
      _lectureLines.clear();
      _lectureSegmentIds.clear();
    }
    _lectureRecording = recording;
  }

  /// Gia sư bật/tắt ghi lời giảng. `true` nếu server nhận.
  Future<bool> setLectureRecording({required bool recording}) async {
    try {
      await _hub.invoke(HubName.classroom, 'SetLectureRecording', [
        sessionId,
        recording,
      ]);
      _applyLectureRecording(recording);
      _notify();
      return true;
    } on Object catch (e) {
      _fail(e);
      return false;
    }
  }

  /// Thả cảm xúc nhanh. `true` nếu server nhận (quá nhanh ⇒ lỗi im lặng).
  Future<bool> sendReaction(ReactionKind kind) async {
    try {
      await _hub.invoke(HubName.classroom, 'SendReaction', [
        sessionId,
        kind.wire,
      ]);
      return true;
    } on Object catch (e) {
      _fail(e, quiet: realtimeErrorCode(e) == 'classroom.rate_limited');
      return false;
    }
  }

  void _applyQnaState(Object? res) {
    if (res is! Map) return;
    final list = parseQnaQuestions(res['qna']);
    if (list != null) _qna = list;
    final liked = res['liked'];
    if (liked is List) _qnaLiked = {...liked.whereType<String>()};
    _notify();
  }

  /// Lấy lại hỏi đáp (vào phòng/nối lại). Lỗi bỏ qua: lần sau thử lại.
  Future<void> refreshQna() async {
    try {
      _applyQnaState(
        await _hub.invoke(HubName.classroom, 'GetQna', [sessionId]),
      );
    } on Object catch (_) {}
  }

  /// Học viên gửi câu hỏi ẩn danh; trả câu lỗi tiếng Việt (`null` nếu gửi
  /// được).
  Future<String?> askQuestion(String text) async {
    try {
      final res = await _hub.invoke(HubName.classroom, 'AskQuestion', [
        sessionId,
        text,
      ]);
      final list = parseQnaQuestions(res);
      if (list != null) {
        _qna = list;
        _notify();
      }
      return null;
    } on Object catch (e) {
      return realtimeErrorMessage(e);
    }
  }

  /// Thích/bỏ thích; thất bại thì im lặng (danh sách tự cập nhật lại).
  Future<void> likeQuestion(String questionId, {required bool like}) async {
    try {
      _applyQnaState(
        await _hub.invoke(HubName.classroom, 'LikeQuestion', [
          sessionId,
          questionId,
          like,
        ]),
      );
    } on Object catch (e) {
      _fail(e, quiet: realtimeErrorCode(e) == 'classroom.rate_limited');
    }
  }

  /// Gia sư: đã trả lời / chưa trả lời / ẩn.
  Future<void> moderateQuestion(String questionId, QnaAction action) async {
    try {
      final res = await _hub.invoke(HubName.classroom, 'ModerateQuestion', [
        sessionId,
        questionId,
        action.wire,
      ]);
      final list = parseQnaQuestions(res);
      if (list != null) {
        _qna = list;
        _notify();
      }
    } on Object catch (e) {
      _fail(e);
    }
  }

  void _applyPollState(Object? res) {
    if (res is! Map) return;
    _poll = ClassPoll.tryParse(res['poll']);
    final mine = res['myVote'];
    _myVote = mine is num ? mine.toInt() : null;
    _notify();
  }

  /// Lấy lại bình chọn (vào phòng/nối lại). Lỗi bỏ qua.
  Future<void> refreshPoll() async {
    try {
      _applyPollState(
        await _hub.invoke(HubName.classroom, 'GetPoll', [sessionId]),
      );
    } on Object catch (_) {}
  }

  /// Gia sư mở bình chọn; trả câu lỗi tiếng Việt (`null` nếu mở được).
  Future<String?> startPoll(String question, List<String> options) async {
    try {
      _applyPollState(
        await _hub.invoke(HubName.classroom, 'StartPoll', [
          sessionId,
          question,
          options,
        ]),
      );
      return null;
    } on Object catch (e) {
      return realtimeErrorMessage(e);
    }
  }

  /// Học viên chọn/đổi lựa chọn.
  Future<void> votePoll(int index) async {
    final current = _poll;
    if (current == null) return;
    try {
      _applyPollState(
        await _hub.invoke(HubName.classroom, 'VotePoll', [
          sessionId,
          current.pollId,
          index,
        ]),
      );
    } on Object catch (e) {
      _fail(e, quiet: realtimeErrorCode(e) == 'classroom.rate_limited');
    }
  }

  /// Gia sư đóng bình chọn (kết quả giữ trên màn).
  Future<void> closePoll() async {
    final current = _poll;
    if (current == null) return;
    try {
      _applyPollState(
        await _hub.invoke(HubName.classroom, 'ClosePoll', [
          sessionId,
          current.pollId,
        ]),
      );
    } on Object catch (e) {
      _fail(e);
    }
  }

  /// Đổi ngưỡng ⇒ báo cáo theo ngưỡng cũ không còn giá trị.
  void _applyAttendanceWatch(AttendanceWatch next) {
    if (next != _attendanceWatch) _attendance.clear();
    _attendanceWatch = next;
  }

  /// Lấy lại ngưỡng và báo cáo (vào phòng/nối lại). Kết quả của server thắng
  /// cả khi số hiệu nhỏ hơn (server khởi động lại thì đếm từ đầu), trừ khi có
  /// thay đổi mới tới trong lúc chờ. Lỗi bỏ qua: gia sư đổi ngưỡng hoặc nối lại
  /// thì có dữ liệu.
  Future<void> refreshAttendance() async {
    final before = _attendanceWatch;
    final askedAt = _now().toUtc();
    try {
      final state = parseAttendanceState(
        await _hub.invoke(HubName.classroom, 'GetAttendance', [sessionId]),
        receivedAt: _now(),
      );
      if (state == null || _disposed) return;
      if (_attendanceWatch != before &&
          state.watch.revision < _attendanceWatch.revision) {
        return;
      }
      _applyAttendanceWatch(state.watch);
      // Server không còn giữ ⇒ bỏ, trừ báo cáo vừa tới trong lúc chờ.
      final known = {for (final s in state.students) s.userId};
      _attendance.removeWhere(
        (id, s) => !known.contains(id) && s.reportedAt.isBefore(askedAt),
      );
      for (final s in state.students) {
        final current = _attendance[s.userId];
        if (current == null || !current.reportedAt.isAfter(s.reportedAt)) {
          _attendance[s.userId] = s;
        }
      }
      _notify();
    } on Object catch (_) {}
  }

  /// Gia sư đặt ngưỡng nhắc treo máy (`null` = không theo dõi mục đó); trả câu
  /// lỗi tiếng Việt (`null` nếu đặt được).
  Future<String?> setAttendanceWatch({
    required int? cameraMinutes,
    required int? idleMinutes,
    required bool appExit,
  }) async {
    try {
      final next = AttendanceWatch.tryParse(
        await _hub.invoke(HubName.classroom, 'SetAttendanceWatch', [
          sessionId,
          {
            'cameraMinutes': cameraMinutes,
            'idleMinutes': idleMinutes,
            'appExit': appExit,
          },
        ]),
      );
      if (next != null && next.revision > _attendanceWatch.revision) {
        _applyAttendanceWatch(next);
        _notify();
      }
      return null;
    } on Object catch (e) {
      return realtimeErrorMessage(e);
    }
  }

  /// Máy học viên báo tình trạng của chính mình. Chạy ngầm nên lỗi im lặng;
  /// `false` ⇒ báo lại sau.
  Future<bool> reportAttendance(AttendanceReport report) async {
    if (!_joined) return false;
    try {
      await _hub.invoke(HubName.classroom, 'ReportAttendance', [
        sessionId,
        report.toJson(),
      ]);
      return true;
    } on Object catch (_) {
      return false;
    }
  }

  /// Kiểm tra nhanh: học viên trả lời (ném lỗi hub để controller hiện).
  Future<Object?> answerLiveQuiz(
    String quizId,
    int questionIndex,
    int choice,
  ) => _hub.invoke(HubName.classroom, 'AnswerLiveQuiz', [
    sessionId,
    quizId,
    questionIndex,
    choice,
  ]);

  /// Kiểm tra nhanh gần nhất của phòng (`null` nếu không có).
  Future<Object?> getLiveQuiz() =>
      _hub.invoke(HubName.classroom, 'GetLiveQuiz', [sessionId]);

  /// Gia sư dừng kiểm tra nhanh.
  Future<void> stopLiveQuiz() async {
    await _hub.invoke(HubName.classroom, 'StopLiveQuiz', [sessionId]);
  }

  /// Lớp nhóm: gia sư hạ tay một học viên.
  Future<bool> lowerHandOf(String studentId) async {
    try {
      await _hub.invoke(HubName.classroom, 'LowerHandOf', [
        sessionId,
        studentId,
      ]);
      return true;
    } on Object catch (e) {
      _fail(e, quiet: realtimeErrorCode(e) == 'classroom.rate_limited');
      return false;
    }
  }

  Future<void> clearBoard() async {
    try {
      await _hub.invoke(HubName.classroom, 'ClearBoard', [sessionId]);
      board.clear();
    } on Object catch (e) {
      _fail(e);
    }
  }

  Future<void> saveSnapshot() async {
    _saving = true;
    _notify();
    try {
      final res = await _hub.invoke(HubName.classroom, 'SaveSnapshot', [
        sessionId,
      ]);
      final count = res is Map ? (res['strokeCount'] as num?)?.toInt() : null;
      _emit(
        RoomNotice(
          RoomNoticeKind.snapshotSaved,
          count: count ?? board.strokeCount,
        ),
      );
    } on Object catch (e) {
      _fail(e);
    } finally {
      _saving = false;
      _notify();
    }
  }

  /// Rời phòng: `LeaveSession` (nếu còn kết nối) rồi nhả hub.
  Future<void> leave() async {
    if (_hub.isConnected(HubName.classroom)) {
      try {
        await _hub.invoke(HubName.classroom, 'LeaveSession', [sessionId]);
      } on Object {
        // Đã rời / mất kết nối: server tự dọn khi ngắt.
      }
    }
    _release();
  }

  void _release() {
    for (final c in _cleanups) {
      c();
    }
    _cleanups.clear();
  }

  @override
  void dispose() {
    _disposed = true;
    _queue.dispose();
    _release();
    board.dispose();
    unawaited(_notices.close());
    super.dispose();
  }
}

class _Outgoing {
  const new draw(Stroke this.stroke) : undoId = null;
  const new undo(String this.undoId) : stroke = null;

  final Stroke? stroke;
  final String? undoId;
}
