import 'dart:async';

import 'package:flutter/gestures.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/core/platform/url_opener.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_providers.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/pressable.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/classroom/data/break_alerts_plugin.dart';
import 'package:tutorplatform/features/classroom/data/classroom_api.dart';
import 'package:tutorplatform/features/classroom/data/lecture_adapters.dart';
import 'package:tutorplatform/features/classroom/data/live_quiz_port.dart';
import 'package:tutorplatform/features/classroom/domain/attendance_monitor.dart';
import 'package:tutorplatform/features/classroom/domain/break_timer.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_assistant_controller.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_room_controller.dart';
import 'package:tutorplatform/features/classroom/domain/group_call_controller.dart';
import 'package:tutorplatform/features/classroom/domain/lecture_recorder.dart';
import 'package:tutorplatform/features/classroom/domain/live_quiz.dart';
import 'package:tutorplatform/features/classroom/domain/lobby_controller.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/reactions.dart';
import 'package:tutorplatform/features/classroom/domain/video_call_controller.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/attendance_widgets.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/break_timer_widgets.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/classroom_assistant_sheet.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/group_video_grid.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/guest_invite_sheet.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/live_quiz_widgets.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/live_transcript_panel.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/media_widgets.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/poll_sheet.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/qna_sheet.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/reaction_widgets.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/whiteboard_view.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Phòng học: tab Video (video đối phương toàn khung + video mình thu nhỏ +
/// điều khiển) và tab Bảng trắng. Sở hữu [VideoCallController] và
/// [ClassroomRoomController]; rời lớp dọn mọi track/PeerConnection/hub.
class RoomView extends ConsumerStatefulWidget {
  const new({
    required this.info,
    required this.myId,
    required this.media,
    required this.onLeft,
    this.initialTab = 0,
    super.key,
  });

  final ClassroomSessionInfo info;
  final String myId;

  /// Luồng xem trước chuyển từ sảnh (có thể null: vào lớp không media).
  final MediaStreamHandle? media;
  final VoidCallback onLeft;
  final int initialTab;

  @override
  ConsumerState<RoomView> createState() => _RoomViewState();
}

/// Thông báo nổi phía trên thanh điều khiển (không che nút mic/camera).
SnackBar _snack(Widget content, {SnackBarAction? action}) => SnackBar(
  content: content,
  action: action,
  behavior: SnackBarBehavior.floating,
  margin: const EdgeInsets.fromLTRB(16, 0, 16, 104),
);

class _RoomViewState extends ConsumerState<RoomView>
    with WidgetsBindingObserver {
  /// Buổi 1-1: [VideoCallController]; lớp nhóm: [GroupCallController] (mesh).
  late final ClassCall _call;
  VideoCallController? _oneToOne;
  GroupCallController? _group;
  late final ClassroomRoomController _room;
  late final BreakTimerController _breakTimer;
  late final ReactionsController _reactions;
  late final LiveQuizController _liveQuiz;

  /// Ghi lời giảng (chỉ gia sư, Đợt 2).
  LectureRecorderController? _lecture;

  /// Nhắc treo máy (chỉ học viên, ADR 0030).
  AttendanceMonitor? _attendance;
  BreakAlertTexts? _alertTexts;
  late final ScreenWakelock _wakelock;
  StreamSubscription<RoomNotice>? _notices;
  late int _tab = widget.initialTab;
  bool _leaving = false;
  ModalBottomSheetRoute<void>? _aiRoute;
  NavigatorState? _aiNav;

  @override
  void initState() {
    super.initState();
    _wakelock = ref.read(wakelockProvider);
    unawaited(_wakelock.enable());
    final audio = ref.read(audioRouterProvider);
    unawaited(audio.setSpeakerOn(on: true));
    final info = widget.info;
    if (info.isGroup) {
      _call = _group = GroupCallController(
        myId: widget.myId,
        tutorId: info.isTutor ? widget.myId : info.counterpartId,
        iceServers: info.iceServers,
        portFactory: ref.read(peerPortFactoryProvider),
        sendSignal: (to, s) => _room.sendSignal({
          'type': s.type.name,
          if (s.payload != null) 'payload': s.payload,
          'toUserId': to,
        }),
        localMedia: widget.media,
        audio: audio,
      );
    } else {
      _call = _oneToOne = VideoCallController(
        polite: info.polite,
        iceServers: info.iceServers,
        portFactory: ref.read(peerPortFactoryProvider),
        sendSignal: (s) => _room.sendSignal({
          'type': s.type.name,
          if (s.payload != null) 'payload': s.payload,
        }),
        localMedia: widget.media,
        audio: audio,
      );
    }
    final now = ref.read(nowProvider);
    _breakTimer = BreakTimerController(
      alerts: ref.read(breakAlertsFactoryProvider)(
        () => _alertTexts ?? _fallbackTexts,
      ),
      haptic: ref.read(breakHapticProvider),
      now: now,
      notifyUntil: widget.info.canJoinUntil,
    );
    _reactions = ReactionsController(
      now: now,
      asTutor: info.isTutor,
      selfId: widget.myId,
    );
    _liveQuiz = LiveQuizController(
      port: RoomLiveQuizPort(
        repository: ref.read(classroomRepositoryProvider),
        room: () => _room,
        sessionId: info.sessionId,
      ),
      asTutor: info.isTutor,
      myId: widget.myId,
      now: now,
      haptic: ref.read(liveQuizHapticProvider),
    );
    if (widget.info.myRole == 'Tutor') {
      _lecture = LectureRecorderController(
        source: ref.read(pcmStreamSourceFactoryProvider)(),
        uploader: ref.read(lectureUploaderProvider),
        sessionId: widget.info.sessionId,
      )..addListener(_onLectureChanged);
    }
    if (_lecture != null) unawaited(_checkSampleLecture());
    _room = ClassroomRoomController(
      hub: ref.read(hubManagerProvider),
      sessionId: widget.info.sessionId,
      myId: widget.myId,
      onSignal: (m) =>
          unawaited(_group?.handleSignal(m) ?? _oneToOne!.handleSignal(m)),
      onPeerChanged: ({required present}) {
        // Học viên rời (mất mạng khi đang giơ tay…) ⇒ không giữ tín hiệu cũ.
        if (!present) _reactions.reset();
        unawaited(_oneToOne?.setPeerPresent(present: present));
      },
      onPeersChanged: (peers) {
        final group = _group;
        if (group == null) return;
        final ids = {for (final p in peers) p.userId};
        for (final id in _reactions.raisedBy) {
          if (!ids.contains(id)) _reactions.forget(id);
        }
        unawaited(group.setPeers(ids));
      },
      onBreakTimer: _breakTimer.apply,
      onReaction: _reactions.receive,
      onLiveQuiz: (event, payload) => switch (event) {
        'LiveQuizStarted' => _liveQuiz.applyStarted(payload),
        'LiveQuizScoresChanged' => _liveQuiz.applyScores(payload),
        _ => _liveQuiz.applyEnded(payload),
      },
      // Vào muộn / nối lại: lấy bài kiểm tra đang chạy (nếu có).
      onJoined: () {
        unawaited(_liveQuiz.refresh());
        _attendance?.resend();
      },
      onGuestReaction: _showGuestReaction,
      now: now,
    );
    _notices = _room.notices.listen(_showNotice);
    if (!_isTutor) {
      _room.addListener(_checkLectureConsent);
      _attendance = AttendanceMonitor(
        now: now,
        detector: ref.read(facePresenceDetectorFactoryProvider)(),
        camera: _liveCamera,
        // Giải lao thì được rời máy. Máy đã nhường cuộc gọi cho thiết bị khác
        // của chính học viên thì để không là bình thường.
        paused: () =>
            _breakTimer.status.phase == BreakPhase.rest || _call.displaced,
        send: _room.reportAttendance,
      )..addListener(_onAttendancePrompt);
      _room.addListener(_applyAttendanceWatch);
      // Mọi chạm trong app đều tính, kể cả trong hộp thoại và ngăn kéo.
      GestureBinding.instance.pointerRouter.addGlobalRoute(_onPointer);
    }
    _room.addListener(_watchReconnect);
    WidgetsBinding.instance.addObserver(this);
    _room.start();
  }

  void _onPointer(PointerEvent event) {
    if (event is PointerDownEvent || event is PointerMoveEvent) {
      _attendance?.activity();
    }
  }

  void _applyAttendanceWatch() => _attendance?.apply(_room.attendanceWatch);

  void _onAttendancePrompt() {
    if (_attendance?.prompt != AttendancePrompt.none) AppHaptics.important();
  }

  /// Camera đang phát tới lớp; `null` nếu tắt, không có hoặc đã gác máy.
  MediaTrackHandle? _liveCamera() => _call.camOn && !_call.hungUp
      ? _call.localStream?.firstTrack(MediaKind.video)
      : null;

  /// Bật camera từ lời nhắc: đang có thì mở lại, chưa có thì xin quyền.
  void _turnOnCamera() {
    if (_call.hungUp) {
      _call.callAgain().ignore();
    } else if (_call.hasLocalVideo) {
      if (!_call.camOn) _call.toggleCamera();
    } else {
      unawaited(_enableDevices());
    }
  }

  /// Học viên của buổi để hiện trong bảng nhắc treo máy.
  List<Participant> get _students {
    final info = widget.info;
    if (info.isGroup) {
      return [
        for (final m in info.members)
          if (m.userId != widget.myId) m,
      ];
    }
    return [
      Participant(userId: info.counterpartId, fullName: info.counterpartName),
    ];
  }

  void _openAttendance() =>
      unawaited(showAttendanceSheet(context, room: _room, students: _students));

  /// Đợt 10: đã rớt mạng (hub nối lại/mất) ⇒ khi vào lại phòng thì báo ngắn
  /// "Đã kết nối lại" để người dùng biết lớp đã đồng bộ.
  var _wasDown = false;

  void _watchReconnect() {
    final status = _room.hubStatus;
    if (status == HubStatus.reconnecting || status == HubStatus.disconnected) {
      _wasDown = true;
    } else if (_wasDown && status == HubStatus.connected && _room.joined) {
      _wasDown = false;
      if (!mounted) return;
      ScaffoldMessenger.of(context)
        ..hideCurrentSnackBar()
        ..showSnackBar(
          SnackBar(
            content: Text(context.l10n.classroomReconnected),
            duration: const Duration(seconds: 3),
          ),
        );
    }
  }

  /// Chỉ dùng nếu thông báo được dựng trước khi có l10n (không xảy ra thực tế).
  static const _fallbackTexts = BreakAlertTexts(
    channelName: '',
    channelDescription: '',
    restTitle: '',
    restBody: '',
    studyTitle: '',
    studyBody: '',
  );

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    final l10n = context.l10n;
    _alertTexts = BreakAlertTexts(
      channelName: l10n.breakNotifChannel,
      channelDescription: l10n.breakNotifChannelDesc,
      restTitle: l10n.breakNotifRestTitle,
      restBody: l10n.breakNotifRestBody,
      studyTitle: l10n.breakNotifStudyTitle,
      studyBody: l10n.breakNotifStudyBody,
    );
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    // Ở nền ⇒ hẹn thông báo đổi pha; quay lại ⇒ app tự reo.
    switch (state) {
      case AppLifecycleState.resumed:
        _breakTimer.setForeground(foreground: true);
        _attendance?.setForeground(foreground: true);
      case AppLifecycleState.paused || AppLifecycleState.hidden:
        _breakTimer.setForeground(foreground: false);
        _attendance?.setForeground(foreground: false);
      case AppLifecycleState.inactive || AppLifecycleState.detached:
        break;
    }
  }

  bool get _isTutor => widget.info.isTutor;

  /// Số học viên của buổi (lớp nhóm: theo danh sách thành viên).
  int get _studentCount {
    final info = widget.info;
    if (!info.isGroup) return 1;
    final tutorId = info.isTutor ? widget.myId : info.counterpartId;
    return info.members.where((m) => m.userId != tutorId).length;
  }

  /// Tên một người trong phòng (lớp nhóm): danh sách thành viên hoặc người
  /// đang có mặt.
  String _nameOf(String userId) {
    for (final p in [...widget.info.members, ..._room.peers]) {
      if (p.userId == userId && p.fullName.isNotEmpty) return p.fullName;
    }
    return context.l10n.groupMemberUnknown;
  }

  /// Khách (mã QR) thả cảm xúc ⇒ gia sư thấy một dòng thông báo ngắn.
  void _showGuestReaction(String name, String kind) {
    if (!_isTutor || !mounted) return;
    final l10n = context.l10n;
    final text = kind == 'slow_down'
        ? l10n.guestReactionSlowDown(name)
        : l10n.guestReactionUnderstood(name);
    ScaffoldMessenger.maybeOf(context)
      ?..hideCurrentSnackBar()
      ..showSnackBar(
        SnackBar(content: Text(text), duration: const Duration(seconds: 2)),
      );
  }

  Future<void> _openGuestInvite() => showGuestInviteSheet(
    context,
    repository: ref.read(classroomRepositoryProvider),
    sessionId: widget.info.sessionId,
  );

  Future<void> _openBreakTimer() => showBreakTimerSheet(
    context,
    isTutor: _isTutor,
    timer: _breakTimer,
    onStart: (study, rest) =>
        _room.setBreakTimer(studyMinutes: study, breakMinutes: rest),
    onStop: _room.stopBreakTimer,
  );

  bool _consentAsked = false;

  /// Học viên: lần đầu thấy lớp đang ghi lời giảng (theo buổi, nhớ trên máy)
  /// ⇒ hộp xác nhận; chọn "Rời lớp" thì rời ngay.
  void _checkLectureConsent() {
    if (_consentAsked || !_room.lectureRecording || !mounted) return;
    _consentAsked = true;
    unawaited(_askLectureConsent());
  }

  Future<void> _askLectureConsent() async {
    final store = ref.read(lectureConsentStoreProvider);
    final sessionId = widget.info.sessionId;
    if (await store.acknowledged(sessionId) || !mounted) return;
    final l10n = context.l10n;
    final stay = await showDialog<bool>(
      context: context,
      barrierDismissible: false,
      builder: (ctx) => AlertDialog(
        icon: const Icon(AppIcons.microphone),
        title: Text(l10n.lectureConsentTitle),
        content: Text(l10n.lectureConsentBody),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: Text(l10n.lectureConsentLeave),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(l10n.lectureConsentAccept),
          ),
        ],
      ),
    );
    if (!mounted) return;
    if (stay ?? false) {
      await store.acknowledge(sessionId);
    } else {
      await _leave(confirm: false);
    }
  }

  String? _lectureError;

  void _onLectureChanged() {
    final lecture = _lecture;
    if (lecture == null || !mounted) return;
    // Server từ chối dứt điểm (tắt ghi ở máy khác, hết giờ…) ⇒ báo một lần.
    final code = lecture.errorCode;
    if (code != null && code != _lectureError && !lecture.recording) {
      _lectureError = code;
      _showNotice(
        RoomNotice(RoomNoticeKind.error, message: context.l10n.lectureStopped),
      );
    }
  }

  /// Gia sư bật/tắt ghi lời giảng: báo phòng trước (học viên thấy dải "Đang
  /// ghi"), rồi mới mở micro; không mở được ⇒ tắt lại và báo.
  Future<void> _toggleLecture() async {
    final lecture = _lecture;
    if (lecture == null) return;
    final l10n = context.l10n;
    final messenger = ScaffoldMessenger.of(context);
    unawaited(HapticFeedback.selectionClick());
    if (lecture.recording) {
      await lecture.stop();
      await _room.setLectureRecording(recording: false);
      return;
    }
    _lectureError = null;
    if (!await _room.setLectureRecording(recording: true)) return;
    if (!await lecture.start()) {
      await _room.setLectureRecording(recording: false);
      messenger
        ..hideCurrentSnackBar()
        ..showSnackBar(_snack(Text(l10n.lectureMicFailed)));
    }
  }

  /// "Em chưa hiểu": gia sư thấy tín hiệu "Chậm lại" (không thấy nội dung),
  /// học viên nhận lời giải thích riêng dựa trên lời giảng 3 phút gần nhất.
  /// Chưa có lời giảng trong 3 phút gần nhất ⇒ KHÔNG im lặng: báo rõ lý do
  /// (gia sư chưa bật ghi / đang chờ đoạn đầu được chép) và cho hỏi trợ giảng
  /// bằng câu của mình; gia sư vẫn nhận tín hiệu "Chậm lại".
  Future<void> _notUnderstood() async {
    unawaited(HapticFeedback.selectionClick());
    final l10n = context.l10n;
    final messenger = ScaffoldMessenger.of(context);
    if (_room.hasRecentLecture()) {
      _openAssistant(
        askNow: l10n.notUnderstoodQuestion,
        lectureSessionId: widget.info.sessionId,
      );
    } else {
      final reason = _room.lectureRecording
          ? l10n.notUnderstoodWaitingLecture
          : l10n.notUnderstoodNoLecture;
      messenger
        ..hideCurrentSnackBar()
        ..showSnackBar(
          _snack(
            Text(reason),
            action: SnackBarAction(
              label: l10n.notUnderstoodAskAnyway,
              onPressed: _openAssistant,
            ),
          ),
        );
    }
    if (await _room.sendReaction(ReactionKind.slowDown)) {
      _reactions.sent(ReactionKind.slowDown);
    }
  }

  /// Lời giảng mẫu có trong bản build (gia sư; kiểm một lần lúc vào phòng).
  bool _sampleAvailable = false;
  bool _usingSample = false;

  Future<void> _checkSampleLecture() async {
    final bytes = await ref.read(sampleLectureLoaderProvider)();
    if (bytes != null && mounted) setState(() => _sampleAvailable = true);
  }

  /// Micro im lặng (máy ảo) ⇒ phát lời giảng mẫu thay micro, vẫn qua Whisper.
  Future<void> _useSampleLecture() async {
    final lecture = _lecture;
    if (lecture == null) return;
    final l10n = context.l10n;
    final messenger = ScaffoldMessenger.of(context);
    final loader = ref.read(sampleLectureLoaderProvider);
    final ok = await lecture.useSource(
      WavPlaybackPcmSource(() async {
        final bytes = await loader();
        if (bytes == null) throw StateError('no sample');
        return bytes;
      }),
    );
    if (!mounted) return;
    setState(() => _usingSample = ok);
    messenger
      ..hideCurrentSnackBar()
      ..showSnackBar(
        _snack(Text(ok ? l10n.lectureSampleOn : l10n.lectureMicFailed)),
      );
  }

  void _openAssistant({String? askNow, String? lectureSessionId}) {
    if (_aiRoute?.isActive ?? false) return;
    final nav = Navigator.of(context);
    final route = classroomAssistantRoute(
      context,
      bookingId: widget.info.isGroup
          ? classroomAssistantGroupKey(
              context.l10n.groupAssistantTitle(
                widget.info.groupTitle ?? widget.info.subjectName,
              ),
            )
          : widget.info.bookingId,
      askNow: askNow,
      lectureSessionId: lectureSessionId,
    );
    _aiNav = nav;
    _aiRoute = route;
    nav.push(route).ignore();
  }

  /// Gỡ ngăn trợ giảng (đang mở) để huỷ luồng; phòng học vẫn giữ nguyên.
  void _closeAssistant({bool deferred = false}) {
    final route = _aiRoute;
    final nav = _aiNav;
    _aiRoute = null;
    if (route == null || nav == null) return;
    void remove() {
      if (route.isActive && nav.mounted) nav.removeRoute(route);
    }

    // Trong dispose/build không được thao tác Navigator: dời sang cuối khung.
    if (deferred) {
      WidgetsBinding.instance.addPostFrameCallback((_) => remove());
    } else {
      remove();
    }
  }

  @override
  void dispose() {
    _closeAssistant(deferred: true);
    unawaited(_notices?.cancel());
    unawaited(_wakelock.disable());
    // Rời trang không qua nút "Rời lớp" (vd. đăng xuất): vẫn dọn sạch.
    if (!_leaving) unawaited(_room.leave());
    WidgetsBinding.instance.removeObserver(this);
    if (_attendance case final attendance?) {
      GestureBinding.instance.pointerRouter.removeGlobalRoute(_onPointer);
      attendance.dispose();
    }
    _room
      ..removeListener(_checkLectureConsent)
      ..removeListener(_applyAttendanceWatch)
      ..removeListener(_watchReconnect)
      ..dispose();
    _call.dispose();
    _breakTimer.dispose();
    _reactions.dispose();
    _liveQuiz.dispose();
    _lecture
      ?..removeListener(_onLectureChanged)
      ..dispose();
    super.dispose();
  }

  void _showNotice(RoomNotice n) {
    if (!mounted) return;
    final l10n = context.l10n;
    final text = switch (n.kind) {
      RoomNoticeKind.peerJoined => l10n.classroomPeerJoined(n.name ?? ''),
      RoomNoticeKind.peerLeft => l10n.classroomPeerLeft(n.name ?? ''),
      RoomNoticeKind.boardCleared => l10n.classroomBoardCleared,
      RoomNoticeKind.snapshotSaved => l10n.classroomSaved(n.count ?? 0),
      RoomNoticeKind.error => n.message ?? '',
    };
    if (text.isEmpty) return;
    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(_snack(Text(text)));
  }

  Future<void> _leave({bool confirm = true}) async {
    if (_leaving) return;
    if (confirm) {
      final l10n = context.l10n;
      final ok = await showDialog<bool>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: Text(l10n.classroomLeaveTitle),
          content: Text(l10n.classroomLeaveBody),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: Text(l10n.classroomLeaveStay),
            ),
            FilledButton(
              onPressed: () => Navigator.pop(ctx, true),
              child: Text(l10n.classroomLeave),
            ),
          ],
        ),
      );
      if (!(ok ?? false)) return;
    }
    _leaving = true;
    _closeAssistant();
    await _lecture?.stop();
    await _call.close();
    await _room.leave();
    if (mounted) widget.onLeft();
  }

  /// Bật mic/cam khi đang vào lớp không media: giải thích lý do, xin quyền,
  /// rồi thay track trong phiên đang chạy.
  Future<void> _enableDevices() async {
    final l10n = context.l10n;
    final messenger = ScaffoldMessenger.of(context);
    final service = ref.read(mediaPermissionServiceProvider);
    final devices = LobbyController(
      permissions: service,
      source: ref.read(localMediaSourceProvider),
    );
    try {
      await devices.init();
      if (devices.needsPermission && !devices.needsSettings && mounted) {
        if (await showMediaRationale(context)) await devices.requestAccess();
      }
      final stream = devices.takeMedia();
      if (stream != null) {
        await _call.adoptLocalMedia(stream);
      } else if (devices.needsSettings) {
        messenger
          ..hideCurrentSnackBar()
          ..showSnackBar(
            _snack(
              Text(l10n.classroomPermDeniedTitle),
              action: SnackBarAction(
                label: l10n.classroomOpenSettings,
                onPressed: () => unawaited(service.openSettings()),
              ),
            ),
          );
      }
    } on Object {
      messenger.showSnackBar(_snack(Text(l10n.classroomMediaMissing)));
    } finally {
      devices.dispose();
    }
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: Listenable.merge([_room, _call, ?_lecture]),
      builder: (context, _) {
        if (_room.endedCode != null) {
          _closeAssistant(deferred: true);
          return _EndedView(
            unavailable: _room.endedCode == 'classroom.session_unavailable',
            onBack: widget.onLeft,
          );
        }
        return PopScope<void>(
          canPop: false,
          onPopInvokedWithResult: (didPop, _) {
            if (!didPop) unawaited(_leave());
          },
          child: _scaffold(context),
        );
      },
    );
  }

  Widget _scaffold(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final info = widget.info;
    return Scaffold(
      appBar: AppBar(
        leading: IconButton(
          tooltip: l10n.classroomLeave,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: _leave,
        ),
        titleSpacing: 0,
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              info.isGroup
                  ? info.groupTitle ?? info.subjectName
                  : l10n.classroomTitleLine(
                      info.subjectName,
                      info.counterpartName,
                    ),
              overflow: TextOverflow.ellipsis,
              style: theme.textTheme.titleMedium,
            ),
            TickingNow(
              builder: (context, now) {
                final minutes = info.endsAt.difference(now).inMinutes;
                final left = minutes >= 0
                    ? l10n.classroomRemaining(minutes)
                    : l10n.classroomOvertime(-minutes);
                // Đợt 12: số người ở dòng phụ để tên lớp nhóm có trọn dòng
                // tiêu đề (trước đây "Ôn tập phương trình · 4 ng…").
                return Text(
                  [
                    '${formatTime(info.startsAt)} – ${formatTime(info.endsAt)}',
                    if (info.isGroup)
                      l10n.groupRoomPeople(_room.peers.length + 1),
                    left,
                  ].join(' · '),
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: context.appColors.muted,
                  ),
                );
              },
            ),
          ],
        ),
        actions: [
          if (_lecture case final lecture?)
            _ClassToolsMenu(
              lecture: lecture,
              onToggleLecture: () => unawaited(_toggleLecture()),
              onOpenBreakTimer: _openBreakTimer,
              onStartQuiz: () => unawaited(_liveQuiz.start()),
              onInviteGuests: () => unawaited(_openGuestInvite()),
              onOpenPoll: () => unawaited(
                showPollSheet(context, room: _room, isTutor: _isTutor),
              ),
              onOpenAttendance: _openAttendance,
            ),
          // Học viên: nút bình chọn chỉ hiện khi gia sư đã mở bình chọn; chấm
          // xanh khi còn mở mà em chưa chọn.
          if (!_isTutor)
            ListenableBuilder(
              listenable: _room,
              builder: (context, _) {
                if (_room.poll == null) return const SizedBox.shrink();
                return IconButton(
                  tooltip: _room.pollNeedsVote ? l10n.pollBadge : l10n.pollOpen,
                  constraints: const BoxConstraints(
                    minWidth: 48,
                    minHeight: 48,
                  ),
                  icon: Badge(
                    isLabelVisible: _room.pollNeedsVote,
                    smallSize: 8,
                    child: const Icon(AppIcons.chartBarHorizontal),
                  ),
                  onPressed: () => unawaited(
                    showPollSheet(context, room: _room, isTutor: false),
                  ),
                );
              },
            ),
          ListenableBuilder(
            listenable: _room,
            builder: (context, _) {
              final open = _room.qnaOpenCount;
              return IconButton(
                tooltip: l10n.qnaBadge(open),
                constraints: const BoxConstraints(minWidth: 48, minHeight: 48),
                icon: Badge(
                  isLabelVisible: open > 0,
                  label: Text('$open'),
                  child: const Icon(AppIcons.chatCircleText),
                ),
                onPressed: () => unawaited(
                  showQnaSheet(context, room: _room, isTutor: _isTutor),
                ),
              );
            },
          ),
          _StatusDot(
            room: _room,
            child: IconButton(
              tooltip: l10n.classroomAiOpen,
              constraints: const BoxConstraints(minWidth: 48, minHeight: 48),
              icon: const Icon(AppIcons.robot),
              onPressed: _openAssistant,
            ),
          ),
        ],
      ),
      body: SafeArea(
        child: Stack(
          children: [
            Column(
              children: [
                _Banners(
                  room: _room,
                  call: _call,
                  info: info,
                  lecture: _lecture,
                  usingSample: _usingSample,
                  attendance: _isTutor
                      ? AttendanceAlertBanner(
                          room: _room,
                          nameOf: (id) =>
                              info.isGroup ? _nameOf(id) : info.counterpartName,
                          onOpen: _openAttendance,
                        )
                      : AttendanceNoticeBanner(watch: _room.attendanceWatch),
                  onUseSample: _sampleAvailable && !_usingSample
                      ? () => unawaited(_useSampleLecture())
                      : null,
                ),
                _TabSwitcher(
                  index: _tab,
                  onChanged: (i) => setState(() => _tab = i),
                ),
                Expanded(
                  child: Stack(
                    children: [
                      Positioned.fill(
                        child: IndexedStack(
                          index: _tab,
                          children: [
                            if (_group case final group?)
                              GroupVideoGrid(
                                room: _room,
                                call: group,
                                info: info,
                                myId: widget.myId,
                                reactions: _reactions,
                                nameOf: _nameOf,
                                controls: _CallControls(
                                  call: group,
                                  onEnableDevices: _enableDevices,
                                ),
                              )
                            else
                              _VideoTab(
                                room: _room,
                                call: _oneToOne!,
                                info: info,
                                onEnableDevices: _enableDevices,
                              ),
                            SingleChildScrollView(
                              child: WhiteboardView(room: _room),
                            ),
                          ],
                        ),
                      ),
                      if (_isTutor)
                        Positioned.fill(
                          child: FloatingReactionsLayer(reactions: _reactions),
                        ),
                    ],
                  ),
                ),
                Padding(
                  padding: const EdgeInsets.fromLTRB(
                    AppSpacing.lg,
                    0,
                    AppSpacing.lg,
                    AppSpacing.md,
                  ),
                  child: _isTutor
                      ? UnderstandingPanel(
                          reactions: _reactions,
                          studentName: info.counterpartName,
                          nameOf: info.isGroup ? _nameOf : null,
                          onLowerHandOf: info.isGroup
                              ? (id) async {
                                  if (await _room.lowerHandOf(id)) {
                                    _reactions.lowered(id);
                                  }
                                }
                              : null,
                          onLowerHand: () async {
                            if (await _room.sendReaction(
                              ReactionKind.lowerHand,
                            )) {
                              _reactions.sent(ReactionKind.lowerHand);
                            }
                          },
                        )
                      : info.isGroup
                      // Đợt 12: lớp nhóm chật chỗ cho lưới video ⇒ một hàng
                      // gọn, "Em chưa hiểu" là nút icon cuối hàng.
                      ? ReactionBar(
                          reactions: _reactions,
                          onSend: _room.sendReaction,
                          trailing: IconButton.filledTonal(
                            onPressed: _notUnderstood,
                            tooltip: l10n.notUnderstoodButton,
                            icon: const Icon(AppIcons.lightbulb, size: 22),
                          ),
                        )
                      : Column(
                          mainAxisSize: MainAxisSize.min,
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            ReactionBar(
                              reactions: _reactions,
                              onSend: _room.sendReaction,
                            ),
                            TextButton.icon(
                              onPressed: _notUnderstood,
                              icon: const Icon(AppIcons.lightbulb, size: 20),
                              label: Text(l10n.notUnderstoodButton),
                            ),
                          ],
                        ),
                ),
              ],
            ),
            // Chỉ lớp phủ phụ thuộc đồng hồ dựng lại theo nhịp giây; video và
            // bảng trắng phía dưới không bị dựng lại.
            Positioned.fill(
              child: ListenableBuilder(
                listenable: _breakTimer,
                builder: (context, _) => Stack(
                  children: [
                    if (_breakTimer.running)
                      Positioned.fill(
                        child: FloatingBreakTimer(
                          timer: _breakTimer,
                          onTap: _openBreakTimer,
                        ),
                      ),
                    if (_breakTimer.showBreakScreen)
                      Positioned.fill(
                        child: BreakScreen(
                          timer: _breakTimer,
                          onClose: _breakTimer.dismissBreakScreen,
                        ),
                      ),
                    Positioned.fill(
                      child: BreakFlashOverlay(active: _breakTimer.flashing),
                    ),
                    Positioned.fill(
                      child: BreakAlertIssuesCard(timer: _breakTimer),
                    ),
                  ],
                ),
              ),
            ),
            if (_attendance case final attendance?)
              Positioned.fill(
                child: ListenableBuilder(
                  listenable: attendance,
                  builder: (context, _) => AttendancePromptCard(
                    prompt: attendance.prompt,
                    onStillHere: attendance.activity,
                    onTurnOnCamera: _turnOnCamera,
                  ),
                ),
              ),
            // Kiểm tra nhanh phủ lên mọi thứ (kể cả màn giải lao).
            Positioned.fill(
              child: ListenableBuilder(
                listenable: _liveQuiz,
                builder: (context, _) => _liveQuiz.visible
                    ? LiveQuizOverlay(
                        quiz: _liveQuiz,
                        studentCount: _studentCount,
                      )
                    : const SizedBox.shrink(),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

/// Chấm trạng thái kết nối đậu trên nút trợ giảng (thay chữ "Đã kết nối" để
/// tiêu đề không bị cắt ở 360dp); nhãn nằm ở Semantics.
class _StatusDot extends StatelessWidget {
  const new({required this.room, required this.child});

  final ClassroomRoomController room;
  final Widget child;
  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final colors = context.appColors;
    final status = room.hubStatus;
    final (label, color) = switch (status) {
      HubStatus.connected when room.joined => (
        l10n.classroomStatusConnected,
        colors.success,
      ),
      HubStatus.reconnecting => (
        l10n.classroomStatusReconnecting,
        colors.warning,
      ),
      HubStatus.disconnected || HubStatus.limited => (
        l10n.classroomStatusDisconnected,
        Theme.of(context).colorScheme.error,
      ),
      _ => (l10n.classroomStatusConnecting, colors.warning),
    };
    return Semantics(
      label: label,
      child: Stack(
        children: [
          child,
          Positioned(
            top: 9,
            right: 9,
            child: IgnorePointer(
              child: Container(
                width: 11,
                height: 11,
                decoration: BoxDecoration(
                  color: color,
                  shape: BoxShape.circle,
                  border: Border.all(
                    color: Theme.of(context).colorScheme.surface,
                    width: 1.5,
                  ),
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

/// Chọn tab Video / Bảng trắng: hai viên nằm trong thanh lõm `surfaceAlt`.
class _TabSwitcher extends StatelessWidget {
  const new({required this.index, required this.onChanged});

  final int index;
  final ValueChanged<int> onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    Widget tab(int i, IconData icon, String label) {
      final selected = index == i;
      return Expanded(
        child: Semantics(
          button: true,
          selected: selected,
          child: Pressable(
            onTap: () => onChanged(i),
            borderRadius: BorderRadius.circular(AppRadius.pill),
            child: AnimatedContainer(
              duration: AppMotion.short,
              curve: AppMotion.emphasized,
              height: 44,
              decoration: BoxDecoration(
                color: selected ? scheme.surface : Colors.transparent,
                borderRadius: BorderRadius.circular(AppRadius.pill),
                border: Border.all(
                  color: selected ? scheme.primary : Colors.transparent,
                  width: 1.5,
                ),
              ),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  Icon(
                    icon,
                    size: 20,
                    color: selected ? scheme.primary : colors.muted,
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  Flexible(
                    child: Text(
                      label,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.labelLarge?.copyWith(
                        color: selected ? scheme.primary : colors.muted,
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      );
    }

    return Padding(
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.sm,
        AppSpacing.lg,
        0,
      ),
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: colors.surfaceAlt,
          borderRadius: BorderRadius.circular(AppRadius.pill),
        ),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.xs),
          child: Row(
            children: [
              tab(0, AppIcons.videoCamera, l10n.classroomTabVideo),
              tab(1, AppIcons.chalkboard, l10n.classroomTabBoard),
            ],
          ),
        ),
      ),
    );
  }
}

class _Banners extends ConsumerWidget {
  const new({
    required this.room,
    required this.call,
    required this.info,
    required this.attendance,
    this.lecture,
    this.usingSample = false,
    this.onUseSample,
  });

  final ClassroomRoomController room;
  final ClassCall call;
  final ClassroomSessionInfo info;

  /// Dải nhắc treo máy, đứng đầu để không bị cuộn khuất. Tự ẩn khi không có gì
  /// để báo.
  final Widget attendance;
  final LectureRecorderController? lecture;

  /// Đang phát lời giảng mẫu thay micro.
  final bool usingSample;

  /// Có lời giảng mẫu và chưa dùng ⇒ nút "Dùng lời giảng mẫu" ở dải mic im
  /// lặng.
  final VoidCallback? onUseSample;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final items = <Widget>[];
    Widget banner(
      String text, {
      bool warn = false,
      bool recording = false,
      Widget? action,
    }) => Padding(
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.sm,
        AppSpacing.lg,
        0,
      ),
      child: Container(
        padding: const EdgeInsets.all(AppSpacing.md),
        decoration: BoxDecoration(
          color: warn
              ? context.appColors.warning.withValues(alpha: 0.12)
              : Theme.of(context).colorScheme.surface,
          borderRadius: BorderRadius.circular(AppRadius.card),
          border: Border.all(
            color: warn
                ? context.appColors.warning
                : recording
                ? Theme.of(context).colorScheme.error.withValues(alpha: 0.6)
                : Theme.of(context).colorScheme.outline,
          ),
        ),
        child: Row(
          children: [
            if (recording) ...[
              const _RecDot(),
              const SizedBox(width: AppSpacing.sm),
            ],
            Expanded(
              child: Text(text, style: Theme.of(context).textTheme.bodySmall),
            ),
            ?action,
          ],
        ),
      ),
    );

    if (room.hubStatus == HubStatus.limited) {
      items.add(banner(l10n.classroomStatusLimited, warn: true));
    }
    // Đợt 10: rớt mạng giữa buổi ⇒ nói rõ app đang tự nối lại và điều gì sẽ
    // tự đồng bộ, thay vì chỉ đổi màu chấm trạng thái.
    if (room.hubStatus == HubStatus.reconnecting) {
      items.add(banner(l10n.classroomReconnectingBanner, warn: true));
    } else if (room.hubStatus == HubStatus.disconnected) {
      items.add(
        banner(
          l10n.classroomDisconnectedBanner,
          warn: true,
          action: TextButton(
            onPressed: room.retry,
            child: Text(l10n.commonRetry),
          ),
        ),
      );
    }
    if (call.videoReconnecting) {
      items.add(banner(l10n.classroomVideoReconnecting, warn: true));
    }
    if (room.joinError != null) {
      items.add(
        banner(
          l10n.classroomErrorTitle,
          warn: true,
          action: TextButton(
            onPressed: room.retry,
            child: Text(l10n.commonRetry),
          ),
        ),
      );
    }
    if (call.videoLost) {
      final url = info.fallbackMeetingUrl;
      items.add(
        banner(
          l10n.classroomVideoLost,
          warn: true,
          action: url == null
              ? null
              : TextButton(
                  onPressed: () {
                    final uri = Uri.tryParse(url);
                    if (uri != null) ref.read(urlOpenerProvider)(uri).ignore();
                  },
                  child: Text(l10n.classroomFallbackLink),
                ),
        ),
      );
    }
    if (call.unsupported) items.add(banner(l10n.classroomVideoUnsupported));
    if (call.displaced) items.add(banner(l10n.classroomVideoElsewhere));
    // Gia sư thấy cảnh báo micro/lời giảng mẫu thì thôi dải "Đang ghi" (gọn
    // màn hình điện thoại; gia sư biết mình đang ghi).
    final tutorLectureNotice =
        (lecture?.recording ?? false) && (usingSample || lecture!.micSilent);
    if (room.lectureRecording && !tutorLectureNotice) {
      // Đợt 12: khung lời giảng trực tiếp (thu gọn được) thay dải chữ đỏ.
      items.add(
        Padding(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.lg,
            AppSpacing.sm,
            AppSpacing.lg,
            0,
          ),
          child: LiveTranscriptPanel(
            lines: room.lectureLines,
            privacyNote: l10n.lectureRecordingBanner,
            recDot: const _RecDot(),
            // Mở sẵn: lời nhắc riêng tư luôn hiện khi bắt đầu ghi.
            initiallyExpanded: true,
          ),
        ),
      );
    }
    if (lecture?.retrying ?? false) {
      items.add(banner(l10n.lectureRetrying, warn: true));
    }
    if (usingSample && (lecture?.recording ?? false)) {
      items.add(banner(l10n.lectureSampleBanner, recording: true));
    } else if ((lecture?.recording ?? false) && lecture!.micSilent) {
      final use = onUseSample;
      items.add(
        banner(
          use == null ? l10n.lectureMicSilent : l10n.lectureMicSilentWithSample,
          warn: true,
          action: use == null
              ? null
              : TextButton(onPressed: use, child: Text(l10n.lectureUseSample)),
        ),
      );
    }
    // Nhiều dải cùng lúc (mất mạng + đang ghi + micro im lặng…) không được đẩy
    // video/bảng ra khỏi màn: tối đa ~1/3 chiều cao, phần dư cuộn được.
    return ConstrainedBox(
      constraints: BoxConstraints(
        maxHeight: MediaQuery.sizeOf(context).height * 0.34,
      ),
      child: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [attendance, ...items],
        ),
      ),
    );
  }
}

class _VideoTab extends ConsumerWidget {
  const new({
    required this.room,
    required this.call,
    required this.info,
    required this.onEnableDevices,
  });

  final ClassroomRoomController room;
  final VideoCallController call;
  final ClassroomSessionInfo info;
  final VoidCallback onEnableDevices;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final view = ref.watch(videoViewBuilderProvider);
    final remote = call.remoteStream;
    final peer = room.peer;
    final String? status;
    if (call.displaced) {
      status = l10n.classroomVideoElsewhere;
    } else if (call.hungUp) {
      status = l10n.classroomCallEnded;
    } else if (peer == null) {
      status = l10n.classroomPeerWaiting(info.counterpartName);
    } else if (call.peerVideoOn == false) {
      // Đợt 19: đối phương tắt camera ⇒ chân dung, không còn khung đen.
      status = l10n.groupTileCameraOff;
    } else if (remote == null || !remote.hasVideo) {
      status = call.connecting || remote == null
          ? l10n.classroomVideoConnecting
          : l10n.classroomNoVideoFromPeer(peer.fullName);
    } else {
      status = null;
    }
    final showRemote =
        remote != null &&
        remote.hasVideo &&
        !call.hungUp &&
        call.peerVideoOn != false;

    return Padding(
      padding: const EdgeInsets.all(AppSpacing.lg),
      child: Column(
        children: [
          Expanded(
            child: VideoFrame(
              child: Stack(
                fit: StackFit.expand,
                children: [
                  if (showRemote)
                    view(context, remote)
                  else
                    // Đợt 12: trang vở + chân dung vẽ tay + tên viết tay.
                    NoVideoCard(name: info.counterpartName, status: status),
                  if (showRemote)
                    Positioned(
                      left: AppSpacing.md,
                      top: AppSpacing.md,
                      child: NamePill(info.counterpartName),
                    ),
                  Positioned(
                    right: AppSpacing.md,
                    bottom: AppSpacing.md,
                    width: 96,
                    height: 128,
                    child: _SelfView(call: call, view: view),
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: AppSpacing.lg),
          _CallControls(call: call, onEnableDevices: onEnableDevices),
        ],
      ),
    );
  }
}

/// Hàng nút mic/camera/loa/gác máy (dùng chung buổi 1-1 và lớp nhóm).
class _CallControls extends StatelessWidget {
  const new({required this.call, required this.onEnableDevices});

  final ClassCall call;
  final VoidCallback onEnableDevices;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final hasAudio = call.hasLocalAudio;
    final hasVideo = call.hasLocalVideo;
    return Wrap(
      alignment: WrapAlignment.center,
      spacing: AppSpacing.md,
      runSpacing: AppSpacing.md,
      children: [
        RoundControl(
          icon: call.micOn ? AppIcons.microphone : AppIcons.microphoneSlash,
          label: call.micOn ? l10n.classroomMicMute : l10n.classroomMicUnmute,
          off: !call.micOn,
          onPressed: hasAudio ? call.toggleMic : onEnableDevices,
        ),
        RoundControl(
          icon: call.camOn ? AppIcons.videoCamera : AppIcons.videoCameraSlash,
          label: call.camOn ? l10n.classroomCamOff : l10n.classroomCamOn,
          off: !call.camOn,
          onPressed: hasVideo ? call.toggleCamera : onEnableDevices,
        ),
        RoundControl(
          icon: AppIcons.cameraRotate,
          label: l10n.classroomSwitchCamera,
          onPressed: hasVideo ? () => call.switchCamera().ignore() : null,
        ),
        RoundControl(
          icon: AppIcons.speakerHigh,
          label: call.speakerOn
              ? l10n.classroomSpeakerOff
              : l10n.classroomSpeakerOn,
          off: !call.speakerOn,
          onPressed: () => call.toggleSpeaker().ignore(),
        ),
        if (call.hungUp)
          RoundControl(
            icon: AppIcons.videoCamera,
            label: l10n.classroomCallAgain,
            onPressed: () => call.callAgain().ignore(),
          )
        else
          RoundControl(
            icon: AppIcons.phoneDisconnect,
            label: l10n.classroomHangup,
            danger: true,
            onPressed: () => call.hangup().ignore(),
          ),
      ],
    );
  }
}

class _SelfView extends StatelessWidget {
  const new({required this.call, required this.view});

  final ClassCall call;
  final VideoViewBuilder view;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final scheme = Theme.of(context).colorScheme;
    final show = call.hasLocalVideo && call.camOn;
    return VideoFrame(
      radius: AppRadius.control,
      borderColor: scheme.primary,
      borderWidth: 2,
      child: Stack(
        fit: StackFit.expand,
        children: [
          if (show)
            view(context, call.localStream, mirror: true)
          else
            Center(
              child: Icon(
                AppIcons.videoCameraSlash,
                color: context.appColors.muted,
              ),
            ),
          Positioned(
            left: AppSpacing.xs,
            bottom: AppSpacing.xs,
            child: NamePill(l10n.classroomYou),
          ),
        ],
      ),
    );
  }
}

class _EndedView extends StatelessWidget {
  const new({required this.unavailable, required this.onBack});

  final bool unavailable;
  final VoidCallback onBack;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Scaffold(
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.xl),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Icon(AppIcons.check, size: 40, color: theme.colorScheme.primary),
              const SizedBox(height: AppSpacing.lg),
              Text(l10n.classroomEndedTitle, style: theme.textTheme.titleLarge),
              const SizedBox(height: AppSpacing.sm),
              Text(
                unavailable
                    ? l10n.classroomEndedUnavailable
                    : l10n.classroomEndedBody,
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
              const SizedBox(height: AppSpacing.xl),
              FilledButton(
                onPressed: onBack,
                child: Text(l10n.classroomBackToSchedule),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

/// Menu "Công cụ lớp" của gia sư: ghi lời giảng + đồng hồ giải lao (gom lại
/// cho thanh tiêu đề không chật). Đang ghi ⇒ chấm đỏ trên biểu tượng menu.
class _ClassToolsMenu extends StatelessWidget {
  const new({
    required this.lecture,
    required this.onToggleLecture,
    required this.onOpenBreakTimer,
    required this.onStartQuiz,
    required this.onInviteGuests,
    required this.onOpenPoll,
    required this.onOpenAttendance,
  });

  final LectureRecorderController lecture;
  final VoidCallback onToggleLecture;
  final VoidCallback onOpenBreakTimer;
  final VoidCallback onStartQuiz;
  final VoidCallback onInviteGuests;
  final VoidCallback onOpenPoll;
  final VoidCallback onOpenAttendance;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final scheme = Theme.of(context).colorScheme;
    return ListenableBuilder(
      listenable: lecture,
      builder: (context, _) {
        final recording = lecture.recording;
        return PopupMenuButton<_ClassTool>(
          tooltip: l10n.classToolsMenu,
          icon: Badge(
            isLabelVisible: recording,
            backgroundColor: scheme.error,
            smallSize: 8,
            child: const Icon(AppIcons.slidersHorizontal),
          ),
          onSelected: (tool) => switch (tool) {
            _ClassTool.lecture => onToggleLecture(),
            _ClassTool.breakTimer => onOpenBreakTimer(),
            _ClassTool.quiz => onStartQuiz(),
            _ClassTool.guests => onInviteGuests(),
            _ClassTool.poll => onOpenPoll(),
            _ClassTool.attendance => onOpenAttendance(),
          },
          itemBuilder: (context) => [
            PopupMenuItem(
              value: _ClassTool.lecture,
              child: ListTile(
                contentPadding: EdgeInsets.zero,
                leading: Icon(
                  recording ? AppIcons.microphoneSlash : AppIcons.microphone,
                  color: recording ? scheme.error : null,
                ),
                title: Text(
                  recording ? l10n.lectureRecordStop : l10n.lectureRecordStart,
                ),
              ),
            ),
            PopupMenuItem(
              value: _ClassTool.breakTimer,
              child: ListTile(
                contentPadding: EdgeInsets.zero,
                leading: const Icon(AppIcons.timer),
                title: Text(l10n.breakTimerOpen),
              ),
            ),
            PopupMenuItem(
              value: _ClassTool.quiz,
              child: ListTile(
                contentPadding: EdgeInsets.zero,
                leading: const Icon(AppIcons.lightning),
                title: Text(l10n.liveQuizMenu),
              ),
            ),
            PopupMenuItem(
              value: _ClassTool.poll,
              child: ListTile(
                contentPadding: EdgeInsets.zero,
                leading: const Icon(AppIcons.chartBarHorizontal),
                title: Text(l10n.pollTitle),
              ),
            ),
            PopupMenuItem(
              value: _ClassTool.attendance,
              child: ListTile(
                contentPadding: EdgeInsets.zero,
                leading: const Icon(AppIcons.eye),
                title: Text(l10n.attendanceTitle),
              ),
            ),
            PopupMenuItem(
              value: _ClassTool.guests,
              child: ListTile(
                contentPadding: EdgeInsets.zero,
                leading: const Icon(AppIcons.qrCode),
                title: Text(l10n.guestInviteMenu),
              ),
            ),
          ],
        );
      },
    );
  }
}

enum _ClassTool { lecture, breakTimer, quiz, poll, attendance, guests }

/// Chấm đỏ "đang ghi" nhấp nháy; giảm chuyển động ⇒ đứng yên.
class _RecDot extends StatefulWidget {
  const new();

  @override
  State<_RecDot> createState() => _RecDotState();
}

class _RecDotState extends State<_RecDot> with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 900),
  );

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (MediaQuery.disableAnimationsOf(context)) {
      _c
        ..stop()
        ..value = 1;
    } else if (!_c.isAnimating) {
      _c.repeat(reverse: true);
    }
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final color = Theme.of(context).colorScheme.error;
    return FadeTransition(
      opacity: Tween<double>(begin: 0.35, end: 1).animate(_c),
      child: Container(
        width: 10,
        height: 10,
        decoration: BoxDecoration(color: color, shape: BoxShape.circle),
      ),
    );
  }
}
