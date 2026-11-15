/// Giới hạn ảnh đại diện của `PUT /api/users/me/avatar`: PNG/JPEG/WebP,
/// tối đa 2 MB. Server nhận diện bằng magic bytes và vẫn là nguồn sự thật;
/// kiểm ở máy chỉ để báo lỗi sớm, đỡ tốn dữ liệu di động.
const int maxAvatarBytes = 2 * 1024 * 1024;

const Set<String> avatarExtensions = {'png', 'jpg', 'jpeg', 'webp'};

enum AvatarProblem { type, tooLarge, empty }

String _ext(String fileName) {
  final dot = fileName.lastIndexOf('.');
  return dot < 0 ? '' : fileName.substring(dot + 1).toLowerCase();
}

/// `null` nếu hợp lệ.
AvatarProblem? validateAvatar(String fileName, int sizeBytes) {
  if (!avatarExtensions.contains(_ext(fileName))) return AvatarProblem.type;
  if (sizeBytes <= 0) return AvatarProblem.empty;
  if (sizeBytes > maxAvatarBytes) return AvatarProblem.tooLarge;
  return null;
}

String avatarMimeType(String fileName) => switch (_ext(fileName)) {
  'png' => 'image/png',
  'webp' => 'image/webp',
  _ => 'image/jpeg',
};
