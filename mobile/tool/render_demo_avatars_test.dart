// Đợt 17: sinh ảnh đại diện cho gia sư demo (seed backend) từ chính chân dung
// vẽ tay của app (SketchAvatarPainter), để web và app hiện cùng một hình.
//
// Không nằm trong test/ nên `scripts/test.sh` không chạy. Sinh lại:
//   cd mobile && flutter test tool/render_demo_avatars_test.dart
// Ghi PNG 384 px vào backend/src/TutorPlatform.Infrastructure/Persistence/
// Seeding/Avatars/<tên email>.png (nhúng vào DLL làm tài nguyên).
import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/widgets/sketch_avatar.dart';

// Gia sư nữ (kiểu tóc dài/buộc); còn lại tóc ngắn/mái lệch. Ảnh seed chọn tay cho hợp tên.
const female = {
  'lan.nguyen',
  'ha.pham',
  'mai.dang',
  'huong.ngo',
  'duyen.phan',
  'tram.ly',
  'chau.trinh',
};

const tutors = {
  'lan.nguyen': 'Nguyễn Thị Lan',
  'quan.tran': 'Trần Minh Quân',
  'phuc.le': 'Lê Hoàng Phúc',
  'ha.pham': 'Phạm Thu Hà',
  'ducanh.vo': 'Võ Đức Anh',
  'mai.dang': 'Đặng Ngọc Mai',
  'huy.bui': 'Bùi Quang Huy',
  'huong.ngo': 'Ngô Thanh Hương',
  'khoa.do': 'Đỗ Văn Khoa',
  'duyen.phan': 'Phan Mỹ Duyên',
  'giahuy.hoang': 'Hoàng Gia Huy',
  'tram.ly': 'Lý Ngọc Trâm',
  'chau.trinh': 'Trịnh Bảo Châu',
  'dang.vu': 'Vũ Hải Đăng',
};

void main() {
  test('render demo tutor avatars', () async {
    const size = 384.0;
    final out = Directory(
      '../backend/src/TutorPlatform.Infrastructure/Persistence/Seeding/Avatars',
    )..createSync(recursive: true);
    for (final entry in tutors.entries) {
      final h = SketchAvatar.stableHash(entry.value);
      final painter = SketchAvatarPainter(
        paper: const Color(0xFFFFFDF7),
        grid: const Color(0xFFD6E4F0),
        margin: const Color(0xFFE57373),
        ink: const Color(0xFF2B2440),
        skin: const Color(0xFFF6D7BC),
        shirt: SketchAvatar.shirts[h % SketchAvatar.shirts.length],
        hair: SketchAvatar.hairs[(h >> 4) % SketchAvatar.hairs.length],
        hairStyle: (female.contains(entry.key) ? 2 : 0) + (h >> 8) % 2,
      );
      final recorder = ui.PictureRecorder();
      painter.paint(Canvas(recorder), const Size(size, size));
      final image = await recorder.endRecording().toImage(
        size.toInt(),
        size.toInt(),
      );
      final bytes = await image.toByteData(format: ui.ImageByteFormat.png);
      File('${out.path}/${entry.key}.png')
          .writeAsBytesSync(bytes!.buffer.asUint8List());
    }
  });
}
