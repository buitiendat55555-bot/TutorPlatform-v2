import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Icon + tông màu theo môn học (nhận diện bằng tên, không phân biệt dấu).
/// Màu lấy từ token (primary, mực tím, vàng, lỗi, thành công...), không thêm
/// mã màu mới. Dùng cho ô môn học ở trang chủ và nhãn môn trên thẻ.
@immutable
class SubjectStyle {
  const new(this.icon, this.color);

  factory of(BuildContext context, String name) {
    final scheme = Theme.of(context).colorScheme;
    final c = context.appColors;
    final n = _fold(name);
    // So theo TỪ nguyên vẹn: "Thanh nhạc" không bắt nhầm "anh", "Tâm lý"
    // không bắt nhầm "lý" của Vật lý chỉ vì chứa chuỗi con.
    final words = n.split(RegExp('[^a-z0-9]+')).toSet();
    bool has(String w) => words.contains(w);
    if (has('toan')) {
      return SubjectStyle(AppIcons.mathOperations, scheme.primary);
    }
    if (has('ly') && (has('vat') || words.length == 1)) {
      return SubjectStyle(AppIcons.atom, c.ink);
    }
    if (has('hoa')) return SubjectStyle(AppIcons.flask, c.warning);
    if (has('sinh')) return SubjectStyle(AppIcons.dna, c.success);
    if (has('anh') ||
        n.contains('ngoai ngu') ||
        has('nhat') ||
        has('han') ||
        has('trung')) {
      return SubjectStyle(AppIcons.translate, scheme.error);
    }
    if (has('van') || has('viet')) {
      return SubjectStyle(AppIcons.penNib, c.ink);
    }
    if (has('su') || has('dia')) {
      return SubjectStyle(AppIcons.globeHemisphereEast, c.warning);
    }
    if (has('tin') || n.contains('lap trinh')) {
      return SubjectStyle(AppIcons.code, scheme.primary);
    }
    if (has('nhac')) return SubjectStyle(AppIcons.musicNotes, c.ink);
    return SubjectStyle(AppIcons.bookOpenText, scheme.primary);
  }

  final IconData icon;
  final Color color;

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
                  child: Icon(style.icon, color: style.color, size: 26),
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
