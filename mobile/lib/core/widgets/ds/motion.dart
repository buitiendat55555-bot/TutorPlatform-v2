import 'package:flutter/material.dart';
import 'package:flutter_animate/flutter_animate.dart';
import 'package:lottie/lottie.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Hiệu ứng dùng chung (Đợt 16, `flutter_animate`). Mọi widget ở đây tôn
/// trọng "giảm chuyển động" của hệ điều hành: khi bật thì hiện ngay trạng
/// thái cuối, không có hoạt hình.
///
/// Độ trễ so le nằm TRONG dòng thời gian của hiệu ứng (`delay` của effect),
/// không dùng `Animate.delay` (tạo `Timer`), nên test widget không còn timer
/// treo khi cây widget bị huỷ giữa chừng.
abstract final class Motion {
  /// Bước so le giữa hai thẻ liền nhau.
  static const Duration staggerStep = Duration(milliseconds: 45);

  /// Chỉ so le tối đa chừng này thẻ; thẻ sau hiện cùng lúc với thẻ cuối
  /// (danh sách dài không phải chờ).
  static const int staggerMax = 8;

  /// Thời lượng một thẻ hiện ra.
  static const Duration entry = Duration(milliseconds: 280);

  /// Đếm số (ví, thống kê).
  static const Duration countUp = Duration(milliseconds: 900);

  static Duration staggerDelay(int index) =>
      staggerStep * index.clamp(0, staggerMax);
}

/// Thẻ thứ [index] trong danh sách xuất hiện so le: hiện dần + trượt lên 12px.
/// [play] = false: hiện ngay trạng thái cuối nhưng giữ nguyên cấu trúc cây
/// (danh sách cuộn dựng lại thẻ cũ thì không chạy lại hiệu ứng, không mất
/// trạng thái con).
class StaggerIn extends StatelessWidget {
  const new({
    required this.index,
    required this.child,
    this.play = true,
    super.key,
  });

  final int index;
  final Widget child;
  final bool play;

  @override
  Widget build(BuildContext context) {
    if (MediaQuery.disableAnimationsOf(context)) return child;
    final delay = Motion.staggerDelay(index);
    return child
        .animate(value: play ? null : 1, autoPlay: play)
        .fadeIn(delay: delay, duration: Motion.entry, curve: Curves.easeOut)
        .moveY(
          begin: 12,
          end: 0,
          delay: delay,
          duration: Motion.entry,
          curve: AppMotion.emphasized,
        );
  }
}

/// Số chạy từ 0 (lần đầu) hoặc từ giá trị cũ tới [value]. Trình đọc màn hình
/// chỉ đọc giá trị cuối. Chữ số đều độ rộng để số không "nhảy" khi đếm.
class CountUpText extends StatefulWidget {
  const new({
    required this.value,
    required this.format,
    this.style,
    this.duration = Motion.countUp,
    super.key,
  });

  final int value;
  final String Function(int value) format;
  final TextStyle? style;
  final Duration duration;

  @override
  State<CountUpText> createState() => _CountUpTextState();
}

class _CountUpTextState extends State<CountUpText>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: widget.duration,
  );
  late final CurvedAnimation _curve = CurvedAnimation(
    parent: _c,
    curve: Curves.easeOutCubic,
  );
  double _from = 0;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (_c.status == AnimationStatus.dismissed) {
      if (MediaQuery.disableAnimationsOf(context)) {
        _c.value = 1;
      } else {
        _c.forward();
      }
    }
  }

  @override
  void didUpdateWidget(CountUpText old) {
    super.didUpdateWidget(old);
    if (old.value != widget.value) {
      _from = _current(old.value);
      if (MediaQuery.disableAnimationsOf(context)) {
        _c.value = 1;
      } else {
        _c.forward(from: 0);
      }
    }
  }

  double _current(int target) => _from + (target - _from) * _curve.value;

  @override
  void dispose() {
    _curve.dispose();
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final style = (widget.style ?? DefaultTextStyle.of(context).style).copyWith(
      fontFeatures: const [FontFeature.tabularFigures()],
    );
    return Semantics(
      label: widget.format(widget.value),
      excludeSemantics: true,
      child: AnimatedBuilder(
        animation: _curve,
        builder: (context, _) =>
            Text(widget.format(_current(widget.value).round()), style: style),
      ),
    );
  }
}

/// Ánh sáng lướt qua khối đang tải (skeleton). Lặp tới khi khối bị gỡ.
extension ShimmerX on Widget {
  Widget loadingShimmer(BuildContext context) {
    if (MediaQuery.disableAnimationsOf(context)) return this;
    final colors = context.appColors;
    return animate(onPlay: (c) => c.repeat()).shimmer(
      duration: const Duration(milliseconds: 1300),
      color: colors.surfaceAlt.withValues(alpha: 0.9),
    );
  }
}

/// Danh sách con của một màn cuộn (trang chủ…) xuất hiện so le theo thứ tự.
extension StaggerList on List<Widget> {
  List<Widget> staggered() => [
    for (var i = 0; i < length; i++) StaggerIn(index: i, child: this[i]),
  ];
}

/// Dấu "đúng" vẽ nét (Lottie tự vẽ `assets/lottie/dung.json`, Đợt 16): vòng
/// tròn bật ra rồi nét tích chạy, một lần. Màu vòng theo [color] (mặc định
/// `success`). Khi đang nạp hoặc "giảm chuyển động" ⇒ icon tĩnh cùng nghĩa.
class SuccessCheck extends StatelessWidget {
  const new({this.size = 28, this.color, super.key});

  static const asset = 'assets/lottie/dung.json';

  final double size;
  final Color? color;

  @override
  Widget build(BuildContext context) {
    final tint = color ?? context.appColors.success;
    final fallback = Icon(AppIcons.checkCircle, color: tint, size: size);
    if (MediaQuery.disableAnimationsOf(context)) return fallback;
    return ExcludeSemantics(
      child: Lottie.asset(
        asset,
        width: size,
        height: size,
        repeat: false,
        delegates: LottieDelegates(
          values: [
            ValueDelegate.color(const ['vong', '**'], value: tint),
          ],
        ),
        frameBuilder: (context, child, composition) =>
            composition == null ? fallback : child,
        errorBuilder: (context, error, stack) => fallback,
      ),
    );
  }
}
