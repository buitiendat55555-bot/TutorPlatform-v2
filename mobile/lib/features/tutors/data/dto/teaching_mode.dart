import 'package:json_annotation/json_annotation.dart';

/// `TeachingMode` của gia sư; chuỗi PascalCase như backend.
@JsonEnum(fieldRename: FieldRename.pascal)
enum TeachingMode { online, offline, both }
