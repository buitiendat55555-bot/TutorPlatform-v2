import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Đồng hồ hiện tại; test thay bằng giá trị cố định.
final nowProvider = Provider<DateTime Function()>((ref) => DateTime.now);
