// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'notification.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_NotificationData _$NotificationDataFromJson(Map<String, dynamic> json) =>
    _NotificationData(
      bookingId: json['bookingId'] as String?,
      sessionId: json['sessionId'] as String?,
      conversationId: json['conversationId'] as String?,
      messageId: json['messageId'] as String?,
      withdrawalId: json['withdrawalId'] as String?,
      disputeId: json['disputeId'] as String?,
      tutorProfileId: json['tutorProfileId'] as String?,
      assignmentId: json['assignmentId'] as String?,
      count: (json['count'] as num?)?.toInt(),
    );

Map<String, dynamic> _$NotificationDataToJson(_NotificationData instance) =>
    <String, dynamic>{
      'bookingId': instance.bookingId,
      'sessionId': instance.sessionId,
      'conversationId': instance.conversationId,
      'messageId': instance.messageId,
      'withdrawalId': instance.withdrawalId,
      'disputeId': instance.disputeId,
      'tutorProfileId': instance.tutorProfileId,
      'assignmentId': instance.assignmentId,
      'count': instance.count,
    };

_NotificationDto _$NotificationDtoFromJson(Map<String, dynamic> json) =>
    _NotificationDto(
      id: json['id'] as String,
      type: $enumDecode(
        _$NotificationTypeEnumMap,
        json['type'],
        unknownValue: NotificationType.unknown,
      ),
      title: json['title'] as String,
      body: json['body'] as String,
      createdAt: DateTime.parse(json['createdAt'] as String),
      updatedAt: DateTime.parse(json['updatedAt'] as String),
      data: json['data'] == null
          ? const NotificationData()
          : NotificationData.fromJson(json['data'] as Map<String, dynamic>),
      readAt: json['readAt'] == null
          ? null
          : DateTime.parse(json['readAt'] as String),
      isRead: json['isRead'] as bool?,
    );

Map<String, dynamic> _$NotificationDtoToJson(_NotificationDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'type': _$NotificationTypeEnumMap[instance.type]!,
      'title': instance.title,
      'body': instance.body,
      'createdAt': instance.createdAt.toIso8601String(),
      'updatedAt': instance.updatedAt.toIso8601String(),
      'data': instance.data,
      'readAt': instance.readAt?.toIso8601String(),
      'isRead': instance.isRead,
    };

const _$NotificationTypeEnumMap = {
  NotificationType.bookingPaid: 'BookingPaid',
  NotificationType.bookingConfirmed: 'BookingConfirmed',
  NotificationType.bookingRejected: 'BookingRejected',
  NotificationType.bookingCancelled: 'BookingCancelled',
  NotificationType.bookingExpired: 'BookingExpired',
  NotificationType.sessionReminder: 'SessionReminder',
  NotificationType.sessionAutoCompleted: 'SessionAutoCompleted',
  NotificationType.payoutReleased: 'PayoutReleased',
  NotificationType.disputeOpened: 'DisputeOpened',
  NotificationType.disputeResolved: 'DisputeResolved',
  NotificationType.withdrawalPaid: 'WithdrawalPaid',
  NotificationType.withdrawalRejected: 'WithdrawalRejected',
  NotificationType.tutorProfileApproved: 'TutorProfileApproved',
  NotificationType.tutorProfileRejected: 'TutorProfileRejected',
  NotificationType.newMessage: 'NewMessage',
  NotificationType.badgeEarned: 'BadgeEarned',
  NotificationType.assignmentAssigned: 'AssignmentAssigned',
  NotificationType.assignmentSubmitted: 'AssignmentSubmitted',
  NotificationType.assignmentGraded: 'AssignmentGraded',
  NotificationType.lectureSummaryReady: 'LectureSummaryReady',
  NotificationType.sessionReviewReady: 'SessionReviewReady',
  NotificationType.sessionReviewFailed: 'SessionReviewFailed',
  NotificationType.unknown: 'Unknown',
};
