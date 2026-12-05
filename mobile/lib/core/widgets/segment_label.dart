import 'package:flutter/widgets.dart';

/// Nhãn của một ô `SegmentedButton`: luôn MỘT dòng, thiếu chỗ thì thu nhỏ chữ
/// thay vì xuống dòng (Đợt 6: ảnh máy ảo Đợt 5 có "Theo máy" vỡ thành hai dòng
/// khi cỡ chữ hệ thống lớn).
class SegmentLabel extends StatelessWidget {
  const new(this.text, {super.key});

  final String text;

  @override
  Widget build(BuildContext context) => FittedBox(
    fit: BoxFit.scaleDown,
    child: Text(text, maxLines: 1, softWrap: false),
  );
}
