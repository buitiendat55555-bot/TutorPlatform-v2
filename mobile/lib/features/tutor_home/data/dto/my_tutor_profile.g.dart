// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'my_tutor_profile.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_MyTutorProfile _$MyTutorProfileFromJson(Map<String, dynamic> json) =>
    _MyTutorProfile(
      id: json['id'] as String,
      status: $enumDecode(
        _$TutorApprovalEnumMap,
        json['status'],
        unknownValue: TutorApproval.unknown,
      ),
      rejectionReason: json['rejectionReason'] as String?,
    );

Map<String, dynamic> _$MyTutorProfileToJson(_MyTutorProfile instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': _$TutorApprovalEnumMap[instance.status]!,
      'rejectionReason': instance.rejectionReason,
    };

const _$TutorApprovalEnumMap = {
  TutorApproval.pending: 'Pending',
  TutorApproval.approved: 'Approved',
  TutorApproval.rejected: 'Rejected',
  TutorApproval.unknown: 'Unknown',
};
