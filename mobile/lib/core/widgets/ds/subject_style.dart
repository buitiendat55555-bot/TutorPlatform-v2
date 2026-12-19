import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Bảng màu riêng cho môn học (Đợt 12: "mỗi môn một màu"). Mỗi môn một tông,
/// bản sáng đậm (đọc được trên nền trắng), bản tối nhạt (trên bảng đen);
/// `subject_palette_test` kiểm tương phản ≥ 3:1 với nền thẻ ở cả hai chế độ.
enum SubjectHue {
  math(Color(0xFF0B6B55), Color(0xFF4CD0A6)),
  literature(Color(0xFFA21CAF), Color(0xFFE879F9)),
  english(Color(0xFFC0392B), Color(0xFFFF8A80)),
  ielts(Color(0xFFBE185D), Color(0xFFF9A8D4)),
  toeic(Color(0xFF4338CA), Color(0xFFA5B4FC)),
  physics(Color(0xFF5B3FC4), Color(0xFFC4B5FD)),
  chemistry(Color(0xFFC2410C), Color(0xFFFB923C)),
  biology(Color(0xFF3F7D20), Color(0xFF8BD45F)),
  informatics(Color(0xFF1D4ED8), Color(0xFF93B4FF)),
  programming(Color(0xFF475569), Color(0xFFCBD5E1)),
  history(Color(0xFF8B5A2B), Color(0xFFD9A574)),
  geography(Color(0xFF0E7490), Color(0xFF5ED3EE)),
  music(Color(0xFFDB2777), Color(0xFFF472B6)),
  other(Color(0xFF566660), Color(0xFFA9B8B2));

  new(this.light, this.dark);

  final Color light;
  final Color dark;

  Color of(Brightness b) => b == Brightness.dark ? dark : light;
}

/// Icon (hoặc chữ viết tắt cho ngoại ngữ) + màu riêng theo môn học (nhận diện
/// bằng tên, không phân biệt dấu). Dùng cho ô môn học ở trang chủ.
/// Đợt 12: ngoại ngữ hiện chữ "Aa"/"IE"/"TO" thay icon "dịch" có chữ Hán.
@immutable
class SubjectStyle {
  const new(this.icon, this.color, {this.hue = SubjectHue.other, this.glyph});

  factory of(BuildContext context, String name) {
    final b = Theme.of(context).brightness;
    final n = _fold(name);
    // So theo TỪ nguyên vẹn: "Thanh nhạc" không bắt nhầm "anh", "Tâm lý"
    // không bắt nhầm "lý" của Vật lý chỉ vì chứa chuỗi con.
    final words = n.split(RegExp('[^a-z0-9]+')).toSet();
    bool has(String w) => words.contains(w);
    SubjectStyle s(SubjectHue h, IconData icon, [String? glyph]) =>
        SubjectStyle(icon, h.of(b), hue: h, glyph: glyph);
    if (has('toan')) return s(SubjectHue.math, AppIcons.mathOperations);
    if (has('ly') && (has('vat') || words.length == 1)) {
      return s(SubjectHue.physics, AppIcons.atom);
    }
    if (has('hoa')) return s(SubjectHue.chemistry, AppIcons.flask);
    if (has('sinh')) return s(SubjectHue.biology, AppIcons.dna);
    if (has('ielts')) return s(SubjectHue.ielts, AppIcons.exam, 'IE');
    if (has('toeic')) return s(SubjectHue.toeic, AppIcons.exam, 'TO');
    if (has('anh') ||
        n.contains('ngoai ngu') ||
        has('nhat') ||
        has('han') ||
        has('trung')) {
      return s(SubjectHue.english, AppIcons.chatCircle, 'Aa');
    }
    if (has('van') || has('viet')) {
      return s(SubjectHue.literature, AppIcons.penNib);
    }
    if (has('su')) return s(SubjectHue.history, AppIcons.scroll);
    if (has('dia')) {
      return s(SubjectHue.geography, AppIcons.globeHemisphereEast);
    }
    if (n.contains('lap trinh')) {
      return s(SubjectHue.programming, AppIcons.code);
    }
    if (has('tin')) return s(SubjectHue.informatics, AppIcons.hardDrives);
    if (has('nhac')) return s(SubjectHue.music, AppIcons.musicNotes);
    return s(SubjectHue.other, AppIcons.bookOpenText);
  }

  final IconData icon;
  final Color color;
  final SubjectHue hue;

  /// Chữ viết tắt thay icon (ngoại ngữ), null ⇒ dùng [icon].
  final String? glyph;

  static const _groups = {
    'a':
        '\u00E0\u00E1\u1EA1\u1EA3\u00E3\u00E2\u1EA7\u1EA5\u1EAD\u1EA9'
        '\u1EAB\u0103\u1EB1\u1EAF\u1EB7\u1EB3\u1EB5',
    'e': '\u00E8\u00E9\u1EB9\u1EBB\u1EBD\u00EA\u1EC1\u1EBF\u1EC7\u1EC3\u1EC5',
    'i': '\u00EC\u00ED\u1ECB\u1EC9\u0129',
    'o':
        '\u00F2\u00F3\u1ECD\u1ECF\u00F5\u00F4\u1ED3\u1ED1\u1ED9\u1ED5'
        '\u1ED7\u01A1\u1EDD\u1EDB\u1EE3\u1EDF\u1EE1',
    'u': '\u00F9\u00FA\u1EE5\u1EE7\u0169\u01B0\u1EEB\u1EE9\u1EF1\u1EED\u1EEF',
    'y': '\u1EF3\u00FD\u1EF5\u1EF7\u1EF9',
    'd': '\u0111',
  };

  static String _fold(String s) {
    var out = s.toLowerCase();
    for (final MapEntry(key: plain, value: marked) in _groups.entries) {
      for (final ch in marked.split('')) {
        out = out.replaceAll(ch, plain);
      }
    }
    return out;
  }
}

/// Ô môn học: icon trên nền nhạt cùng tông + tên môn. Cả ô là vùng chạm.
class SubjectTile extends StatelessWidget {
  const new({required this.name, required this.onTap, super.key});

  final String name;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final style = SubjectStyle.of(context, name);
    final theme = Theme.of(context);
    return Semantics(
      button: true,
      label: name,
      excludeSemantics: true,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(AppRadius.card),
        child: SizedBox(
          width: 76,
          child: Padding(
            padding: const EdgeInsets.symmetric(vertical: AppSpacing.xs),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Container(
                  width: 56,
                  height: 56,
                  decoration: BoxDecoration(
                    color: style.color.withValues(alpha: 0.13),
                    borderRadius: BorderRadius.circular(AppRadius.card),
                    border: Border.all(
                      color: style.color.withValues(alpha: 0.28),
                    ),
                  ),
                  alignment: Alignment.center,
                  child: style.glyph == null
                      ? Icon(style.icon, color: style.color, size: 26)
                      : Text(
                          style.glyph!,
                          style: theme.textTheme.titleMedium?.copyWith(
                            color: style.color,
                            fontWeight: FontWeight.w800,
                            height: 1,
                          ),
                        ),
                ),
                const SizedBox(height: AppSpacing.xs + 2),
                Text(
                  name,
                  maxLines: 2,
                  textAlign: TextAlign.center,
                  overflow: TextOverflow.ellipsis,
                  style: theme.textTheme.labelSmall,
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
