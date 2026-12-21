/// JSON mẫu đúng dạng backend trả (tên trường bám `schema.ts`).
Map<String, Object?> subjectJson(String id, String name, String slug) => {
  'id': id,
  'name': name,
  'slug': slug,
};

Map<String, Object?> gradeJson(String id, String name, String slug, int n) => {
  'id': id,
  'name': name,
  'slug': slug,
  'sortOrder': n,
};

Map<String, Object?> tutorSubjectJson({
  String subjectId = 's-toan',
  String subject = 'Toán',
  String gradeId = 'g-thpt',
  String grade = 'THPT',
}) => {
  'subjectId': subjectId,
  'subjectName': subject,
  'gradeLevelId': gradeId,
  'gradeLevelName': grade,
};

Map<String, Object?> tutorSummaryJson({
  String id = 't-1',
  String name = 'Nguyễn Thị Hoa',
  num hourlyRate = 250000.0,
  double rating = 4.8,
  int reviews = 12,
  String mode = 'Both',
  String? area = 'Quận 1, TP.HCM',
  List<Map<String, Object?>>? subjects,
  DateTime? nextAvailableAt,
  String? avatarUrl,
}) => {
  'id': id,
  'fullName': name,
  'bio': 'Giáo viên Toán 8 năm kinh nghiệm.',
  'hourlyRate': hourlyRate,
  'teachingMode': mode,
  'area': area,
  'yearsOfExperience': 8,
  'ratingAverage': rating,
  'reviewCount': reviews,
  'subjects': subjects ?? [tutorSubjectJson()],
  'nextAvailableAt': nextAvailableAt?.toIso8601String(),
  'avatarUrl': avatarUrl,
};

Map<String, Object?> tutorDetailJson({
  String id = 't-1',
  String name = 'Nguyễn Thị Hoa',
  String? bio = 'Giáo viên Toán 8 năm kinh nghiệm.',
  String? video,
  List<Map<String, Object?>>? availability,
  List<Map<String, Object?>>? subjects,
  String mode = 'Both',
  DateTime? nextAvailableAt,
}) => {
  'id': id,
  'fullName': name,
  'bio': bio,
  'hourlyRate': 250000.0,
  'teachingMode': mode,
  'area': 'Quận 1, TP.HCM',
  'yearsOfExperience': 8,
  'introVideoUrl': video,
  'ratingAverage': 4.8,
  'reviewCount': 12,
  'subjects':
      subjects ??
      [
        tutorSubjectJson(),
        tutorSubjectJson(
          subjectId: 's-ly',
          subject: 'Vật lý',
          gradeId: 'g-thcs',
          grade: 'THCS',
        ),
      ],
  'nextAvailableAt': nextAvailableAt?.toIso8601String(),
  'availability':
      availability ??
      [
        {'dayOfWeek': 'Monday', 'startTime': '18:00:00', 'endTime': '21:00:00'},
        {
          'dayOfWeek': 'Saturday',
          'startTime': '08:00:00',
          'endTime': '11:30:00',
        },
      ],
};

Map<String, Object?> reviewJson(int n, {String? comment}) => {
  'id': 'r-$n',
  'studentName': 'Học viên $n',
  'rating': 5,
  'comment': comment ?? 'Dạy rất dễ hiểu #$n',
  'createdAt': '2026-10-01T10:00:00Z',
};

Map<String, Object?> paged(
  List<Map<String, Object?>> items, {
  int page = 1,
  int pageSize = 10,
  int? totalCount,
  int? totalPages,
}) {
  final total = totalCount ?? items.length;
  return {
    'items': items,
    'page': page,
    'pageSize': pageSize,
    'totalCount': total,
    'totalPages': totalPages ?? (total / pageSize).ceil(),
  };
}

Map<String, Object?> bookingJson({
  String id = 'b-1',
  String status = 'AwaitingPayment',
  DateTime? createdAt,
  num total = 375000.0,
  int sessions = 1,
  DateTime? paymentExpiresAt,
  DateTime? cancellableUntil,
  String? studentAvatarUrl,
  String? tutorAvatarUrl,
  int discount = 0,
  String? couponCode,
}) {
  final start = DateTime.utc(2030, 1, 7, 12);
  return {
    'id': id,
    'type': sessions > 1 ? 'Recurring' : 'Single',
    'mode': 'Online',
    'status': status,
    'studentId': 'u-1',
    'studentName': 'Nguyễn Minh Anh',
    'tutorId': 't-1',
    'tutorName': 'Nguyễn Thị Hoa',
    'subjectId': 's-toan',
    'subjectName': 'Toán',
    'gradeLevelId': 'g-thpt',
    'gradeLevelName': 'THPT',
    'hourlyRate': 250000.0,
    'totalAmount': total,
    if (discount > 0) ...{
      'discountAmount': discount,
      'couponCode': couponCode ?? 'CHAOBAN10',
      'payableAmount': total - discount,
    },
    'rejectionReason': null,
    'cancelReason': null,
    'cancelledBy': null,
    'cancelledAt': null,
    'createdAt': (createdAt ?? DateTime.now().toUtc()).toIso8601String(),
    'hasReview': false,
    'paymentExpiresAt': paymentExpiresAt?.toIso8601String(),
    'cancellableUntil': cancellableUntil?.toIso8601String(),
    'studentAvatarUrl': studentAvatarUrl,
    'tutorAvatarUrl': tutorAvatarUrl,
    'sessions': [
      for (var i = 0; i < sessions; i++)
        {
          'id': 'ss-$i',
          'startsAt': start.add(Duration(days: 7 * i)).toIso8601String(),
          'endsAt': start
              .add(Duration(days: 7 * i, minutes: 90))
              .toIso8601String(),
          'durationMinutes': 90,
          'amount': 375000.0,
          if (discount > 0)
            // Chia đều, phần dư dồn cho các buổi đầu như backend.
            'discountAmount':
                discount ~/ sessions + (i < discount % sessions ? 1 : 0),
          'status': 'Scheduled',
          'payoutStatus': 'Unpaid',
          'releaseAfter': null,
          'completedAt': null,
          'completedAutomatically': false,
        },
    ],
  };
}

Map<String, Object?> paymentJson({
  String txnRef = 'TXN1',
  String status = 'Pending',
  String bookingId = 'b-1',
  DateTime? expiresAt,
  String? responseCode,
  String? outcome,
  String? bookingStatus,
  String? tutorId,
  int discount = 0,
  String? couponCode,

  /// Không còn buổi sắp tới: API trả `nextSession*` = null.
  bool noNext = false,
}) => {
  'txnRef': txnRef,
  'bookingId': bookingId,
  'tutorId': tutorId,
  'amount': 375000.0 - discount,
  if (discount > 0) ...{
    'discountAmount': discount,
    'couponCode': couponCode ?? 'CHAOBAN10',
  },
  'provider': 'Simulated',
  'status': status,
  'responseCode': responseCode,
  'outcome': outcome,
  'bookingStatus': bookingStatus,
  'createdAt': DateTime.now().toUtc().toIso8601String(),
  'expiresAt':
      (expiresAt ?? DateTime.now().toUtc().add(const Duration(hours: 1)))
          .toIso8601String(),
  'processedAt': null,
};

/// Id người dùng trong `authJson()`: lịch "thuộc" học viên đăng nhập.
const String testUserId = '11111111-1111-1111-1111-111111111111';

Map<String, Object?> bookingSummaryJson({
  String id = 'b-1',
  String status = 'Confirmed',
  String mode = 'Online',
  String type = 'Single',
  String counterpart = 'Nguyễn Thị Hoa',
  String subject = 'Toán',
  DateTime? next,
  DateTime? nextEnds,
  int sessions = 1,
  num total = 375000.0,
  bool hasReview = false,
  String? avatarUrl,
  int discount = 0,
  String? couponCode,

  /// Không còn buổi sắp tới: API trả `nextSession*` = null.
  bool noNext = false,
}) => {
  'id': id,
  'type': type,
  'mode': mode,
  'status': status,
  'counterpartName': counterpart,
  'subjectName': subject,
  'gradeLevelName': 'THPT',
  'nextSessionStartsAt': noNext
      ? null
      : (next ?? DateTime.utc(2030, 1, 7, 12)).toIso8601String(),
  'nextSessionEndsAt': noNext
      ? null
      : (nextEnds ??
                (next ?? DateTime.utc(2030, 1, 7, 12)).add(
                  const Duration(minutes: 90),
                ))
            .toIso8601String(),
  'nextSessionId': 'ss-0',

  'totalAmount': total,
  if (discount > 0) ...{
    'discountAmount': discount,
    'couponCode': couponCode ?? 'CHAOBAN10',
    'payableAmount': total - discount,
  },
  'createdAt': '2029-12-20T10:00:00Z',
  'hasReview': hasReview,
  'counterpartAvatarUrl': avatarUrl,
};

Map<String, Object?> walletTxJson({
  String id = 'tx-1',
  String journalType = 'Deposit',
  String account = 'Escrow',
  num amount = 375000.0,
  num balanceAfter = 375000.0,
  String description = 'Thanh toán lịch học Toán',
  String? bookingId = 'b-1',
  String createdAt = '2029-12-20T10:00:00Z',
}) => {
  'id': id,
  'journalId': 'j-$id',
  'journalType': journalType,
  'account': account,
  'amount': amount,
  'balanceAfter': balanceAfter,
  'bookingId': bookingId,
  'withdrawalId': null,
  'description': description,
  'createdAt': createdAt,
};

const String peerUserId = '22222222-2222-2222-2222-222222222222';

Map<String, Object?> notificationJson({
  String id = 'n-1',
  String type = 'BookingPaid',
  String title = 'Lịch học đã được thanh toán',
  String body = 'Gia sư Hoa sẽ xác nhận buổi học sớm.',
  Map<String, Object?> data = const {'bookingId': 'b-1'},
  String createdAt = '2030-01-07T10:00:00Z',
  String? updatedAt,
  bool read = false,
}) => {
  'id': id,
  'type': type,
  'title': title,
  'body': body,
  'data': data,
  'createdAt': createdAt,
  'updatedAt': updatedAt ?? createdAt,
  'readAt': read ? createdAt : null,
  'isRead': read,
};

Map<String, Object?> conversationJson({
  String id = 'c-1',
  String name = 'Nguyễn Thị Hoa',
  String? tutorProfileId = 't-1',
  int unread = 0,
  Map<String, Object?>? lastMessage,
  String? lastMessageAt,
  String? avatarUrl,
}) => {
  'id': id,
  'counterpart': {
    'id': peerUserId,
    'fullName': name,
    'role': 'Tutor',
    'tutorProfileId': tutorProfileId,
    'avatarUrl': avatarUrl,
  },
  'lastMessage': lastMessage,
  'unreadCount': unread,
  'lastMessageAt': lastMessageAt,
  'createdAt': '2030-01-01T00:00:00Z',
};

Map<String, Object?> messageJson({
  required String id,
  String conversationId = 'c-1',
  String senderId = peerUserId,
  String type = 'Text',
  String? content,
  Map<String, Object?>? attachment,
  String sentAt = '2030-01-07T10:00:00Z',
  String? clientMessageId,
}) => {
  'id': id,
  'conversationId': conversationId,
  'senderId': senderId,
  'type': type,
  'content': content,
  'attachment': attachment,
  'sentAt': sentAt,
  'clientMessageId': clientMessageId,
};

Map<String, Object?> messagePageJson(
  List<Map<String, Object?>> items, {
  bool hasMore = false,
  String? nextBefore,
}) => {'items': items, 'hasMore': hasMore, 'nextBefore': nextBefore};
