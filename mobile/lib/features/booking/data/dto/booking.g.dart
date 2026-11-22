// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'booking.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_BookingSession _$BookingSessionFromJson(Map<String, dynamic> json) =>
    _BookingSession(
      id: json['id'] as String,
      startsAt: DateTime.parse(json['startsAt'] as String),
      endsAt: DateTime.parse(json['endsAt'] as String),
      durationMinutes: (json['durationMinutes'] as num).toInt(),
      amount: const MoneyConverter().fromJson(json['amount']),
      status: $enumDecode(
        _$SessionStatusEnumMap,
        json['status'],
        unknownValue: SessionStatus.unknown,
      ),
      payoutStatus: $enumDecode(
        _$PayoutStatusEnumMap,
        json['payoutStatus'],
        unknownValue: PayoutStatus.unknown,
      ),
      releaseAfter: json['releaseAfter'] == null
          ? null
          : DateTime.parse(json['releaseAfter'] as String),
      completedAt: json['completedAt'] == null
          ? null
          : DateTime.parse(json['completedAt'] as String),
      completedAutomatically: json['completedAutomatically'] as bool? ?? false,
      discountAmount: json['discountAmount'] == null
          ? 0
          : const MoneyConverter().fromJson(json['discountAmount']),
    );

Map<String, dynamic> _$BookingSessionToJson(_BookingSession instance) =>
    <String, dynamic>{
      'id': instance.id,
      'startsAt': instance.startsAt.toIso8601String(),
      'endsAt': instance.endsAt.toIso8601String(),
      'durationMinutes': instance.durationMinutes,
      'amount': const MoneyConverter().toJson(instance.amount),
      'status': _$SessionStatusEnumMap[instance.status]!,
      'payoutStatus': _$PayoutStatusEnumMap[instance.payoutStatus]!,
      'releaseAfter': instance.releaseAfter?.toIso8601String(),
      'completedAt': instance.completedAt?.toIso8601String(),
      'completedAutomatically': instance.completedAutomatically,
      'discountAmount': const MoneyConverter().toJson(instance.discountAmount),
    };

const _$SessionStatusEnumMap = {
  SessionStatus.scheduled: 'Scheduled',
  SessionStatus.completed: 'Completed',
  SessionStatus.cancelled: 'Cancelled',
  SessionStatus.noShow: 'NoShow',
  SessionStatus.unknown: 'Unknown',
};

const _$PayoutStatusEnumMap = {
  PayoutStatus.unpaid: 'Unpaid',
  PayoutStatus.held: 'Held',
  PayoutStatus.releasePending: 'ReleasePending',
  PayoutStatus.released: 'Released',
  PayoutStatus.refunded: 'Refunded',
  PayoutStatus.disputed: 'Disputed',
  PayoutStatus.unknown: 'Unknown',
};

_Booking _$BookingFromJson(Map<String, dynamic> json) => _Booking(
  id: json['id'] as String,
  type: $enumDecode(
    _$BookingTypeEnumMap,
    json['type'],
    unknownValue: BookingType.unknown,
  ),
  mode: $enumDecode(
    _$BookingModeEnumMap,
    json['mode'],
    unknownValue: BookingMode.unknown,
  ),
  status: $enumDecode(
    _$BookingStatusEnumMap,
    json['status'],
    unknownValue: BookingStatus.unknown,
  ),
  studentId: json['studentId'] as String,
  studentName: json['studentName'] as String,
  tutorId: json['tutorId'] as String,
  tutorName: json['tutorName'] as String,
  subjectId: json['subjectId'] as String,
  subjectName: json['subjectName'] as String,
  gradeLevelId: json['gradeLevelId'] as String,
  gradeLevelName: json['gradeLevelName'] as String,
  hourlyRate: const MoneyConverter().fromJson(json['hourlyRate']),
  totalAmount: const MoneyConverter().fromJson(json['totalAmount']),
  createdAt: DateTime.parse(json['createdAt'] as String),
  sessions:
      (json['sessions'] as List<dynamic>?)
          ?.map((e) => BookingSession.fromJson(e as Map<String, dynamic>))
          .toList() ??
      const <BookingSession>[],
  hasReview: json['hasReview'] as bool? ?? false,
  rejectionReason: json['rejectionReason'] as String?,
  cancelReason: json['cancelReason'] as String?,
  cancelledBy: json['cancelledBy'] as String?,
  cancelledAt: json['cancelledAt'] == null
      ? null
      : DateTime.parse(json['cancelledAt'] as String),
  paymentExpiresAt: json['paymentExpiresAt'] == null
      ? null
      : DateTime.parse(json['paymentExpiresAt'] as String),
  cancellableUntil: json['cancellableUntil'] == null
      ? null
      : DateTime.parse(json['cancellableUntil'] as String),
  studentAvatarUrl: json['studentAvatarUrl'] as String?,
  tutorAvatarUrl: json['tutorAvatarUrl'] as String?,
  discountAmount: json['discountAmount'] == null
      ? 0
      : const MoneyConverter().fromJson(json['discountAmount']),
  couponCode: json['couponCode'] as String?,
  payableAmountRaw: const NullableMoneyConverter().fromJson(
    json['payableAmount'],
  ),
);

Map<String, dynamic> _$BookingToJson(_Booking instance) => <String, dynamic>{
  'id': instance.id,
  'type': _$BookingTypeEnumMap[instance.type]!,
  'mode': _$BookingModeEnumMap[instance.mode]!,
  'status': _$BookingStatusEnumMap[instance.status]!,
  'studentId': instance.studentId,
  'studentName': instance.studentName,
  'tutorId': instance.tutorId,
  'tutorName': instance.tutorName,
  'subjectId': instance.subjectId,
  'subjectName': instance.subjectName,
  'gradeLevelId': instance.gradeLevelId,
  'gradeLevelName': instance.gradeLevelName,
  'hourlyRate': const MoneyConverter().toJson(instance.hourlyRate),
  'totalAmount': const MoneyConverter().toJson(instance.totalAmount),
  'createdAt': instance.createdAt.toIso8601String(),
  'sessions': instance.sessions,
  'hasReview': instance.hasReview,
  'rejectionReason': instance.rejectionReason,
  'cancelReason': instance.cancelReason,
  'cancelledBy': instance.cancelledBy,
  'cancelledAt': instance.cancelledAt?.toIso8601String(),
  'paymentExpiresAt': instance.paymentExpiresAt?.toIso8601String(),
  'cancellableUntil': instance.cancellableUntil?.toIso8601String(),
  'studentAvatarUrl': instance.studentAvatarUrl,
  'tutorAvatarUrl': instance.tutorAvatarUrl,
  'discountAmount': const MoneyConverter().toJson(instance.discountAmount),
  'couponCode': instance.couponCode,
  'payableAmount': const NullableMoneyConverter().toJson(
    instance.payableAmountRaw,
  ),
};

const _$BookingTypeEnumMap = {
  BookingType.single: 'Single',
  BookingType.recurring: 'Recurring',
  BookingType.unknown: 'Unknown',
};

const _$BookingModeEnumMap = {
  BookingMode.online: 'Online',
  BookingMode.offline: 'Offline',
  BookingMode.unknown: 'Unknown',
};

const _$BookingStatusEnumMap = {
  BookingStatus.pending: 'Pending',
  BookingStatus.confirmed: 'Confirmed',
  BookingStatus.rejected: 'Rejected',
  BookingStatus.cancelled: 'Cancelled',
  BookingStatus.completed: 'Completed',
  BookingStatus.expired: 'Expired',
  BookingStatus.awaitingPayment: 'AwaitingPayment',
  BookingStatus.unknown: 'Unknown',
};
