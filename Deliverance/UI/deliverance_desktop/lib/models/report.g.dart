part of 'report.dart';

Report _$ReportFromJson(Map<String, dynamic> json) => Report(
  id: json['id'] as int?,
  reportName: json['reportName'] as String?,
  status: json['status'] as String?,
  dateReported: nullableDateFromJson(json['dateReported'] as String?),
  severity: json['severity'] as int?,
  issueType: json['issueType'] as int?,
  detail: json['detail'] as String?,
  userUUID: json['userUUID'] as String?,
  user: json['user'] == null
      ? null
      : User.fromJson(json['user'] as Map<String, dynamic>),
  reportClearedBy: json['reportClearedBy'] as String?,
  comment: json['comment'] as String?,
  dateCleared: nullableDateFromJson(json['dateCleared'] as String?),
  outcome: json['outcome'] as int?,
  reportSeenBy: json['reportSeenBy'] as String?,
  dateSeen: nullableDateFromJson(json['dateSeen'] as String?),
  officeReports: (json['officeReports'] as List<dynamic>?)
      ?.map((e) => OfficeReport.fromJson(e as Map<String, dynamic>))
      .toList(),
  reportOccurrences: (json['reportOccurrences'] as List<dynamic>?)
      ?.map((e) => ReportOccurrence.fromJson(e as Map<String, dynamic>))
      .toList(),
  statusChanges: (json['statusChanges'] as List<dynamic>?)
      ?.map((e) => ReportStatusChange.fromJson(e as Map<String, dynamic>))
      .toList(),
);

Map<String, dynamic> _$ReportToJson(Report instance) => <String, dynamic>{
  'id': instance.id,
  'reportName': instance.reportName,
  'status': instance.status,
  'dateReported': nullableDateToJson(instance.dateReported),
  'severity': instance.severity,
  'issueType': instance.issueType,
  'detail': instance.detail,
  'userUUID': instance.userUUID,
  'user': instance.user?.toJson(),
  'reportClearedBy': instance.reportClearedBy,
  'comment': instance.comment,
  'dateCleared': nullableDateToJson(instance.dateCleared),
  'outcome': instance.outcome,
  'reportSeenBy': instance.reportSeenBy,
  'dateSeen': nullableDateToJson(instance.dateSeen),
  'officeReports': instance.officeReports?.map((e) => e.toJson()).toList(),
  'reportOccurrences': instance.reportOccurrences
      ?.map((e) => e.toJson())
      .toList(),
  'statusChanges': instance.statusChanges?.map((e) => e.toJson()).toList(),
};

OfficeReport _$OfficeReportFromJson(Map<String, dynamic> json) => OfficeReport(
  id: json['id'] as int,
  reportId: json['reportId'] as int,
  officeId: json['officeId'] as int,
  name: json['name'] as String?,
  numReportedDevices: json['numReportedDevices'] as int?,
  deviceReports: (json['deviceReports'] as List<dynamic>?)
      ?.map((e) => DeviceReport.fromJson(e as Map<String, dynamic>))
      .toList(),
);

Map<String, dynamic> _$OfficeReportToJson(OfficeReport instance) =>
    <String, dynamic>{
      'id': instance.id,
      'reportId': instance.reportId,
      'officeId': instance.officeId,
      'name': instance.name,
      'numReportedDevices': instance.numReportedDevices,
      'deviceReports': instance.deviceReports?.map((e) => e.toJson()).toList(),
    };

DeviceReport _$DeviceReportFromJson(Map<String, dynamic> json) => DeviceReport(
  id: json['id'] as int?,
  severity: json['severity'] as int?,
  detail: json['detail'] as String?,
  officeReportId: json['officeReportId'] as int?,
  deviceId: json['deviceId'] as int?,
  name: json['name'] as String?,
  outcome: json['outcome'] as int?,
  outcomeReason: json['outcomeReason'] as String?,
  outcomeAt: nullableDateFromJson(json['outcomeAt'] as String?),
  outcomeBy: json['outcomeBy'] as String?,
);

Map<String, dynamic> _$DeviceReportToJson(DeviceReport instance) =>
    <String, dynamic>{
      'id': instance.id,
      'severity': instance.severity,
      'detail': instance.detail,
      'officeReportId': instance.officeReportId,
      'deviceId': instance.deviceId,
      'name': instance.name,
      'outcome': instance.outcome,
      'outcomeReason': instance.outcomeReason,
      'outcomeAt': nullableDateToJson(instance.outcomeAt),
      'outcomeBy': instance.outcomeBy,
    };

ReportOccurrence _$ReportOccurrenceFromJson(Map<String, dynamic> json) =>
    ReportOccurrence(
      question: json['question'] as String?,
      answer: json['answer'] as int?,
    );

Map<String, dynamic> _$ReportOccurrenceToJson(ReportOccurrence instance) =>
    <String, dynamic>{'question': instance.question, 'answer': instance.answer};

ReportStatusChange _$ReportStatusChangeFromJson(Map<String, dynamic> json) =>
    ReportStatusChange(
      id: json['id'] as int?,
      fromStatus: json['fromStatus'] as String?,
      toStatus: json['toStatus'] as String?,
      deviceId: json['deviceId'] as int?,
      deviceName: json['deviceName'] as String?,
      outcome: json['outcome'] as int?,
      changedBy: json['changedBy'] as String?,
      changedAt: nullableDateFromJson(json['changedAt'] as String?),
      reason: json['reason'] as String?,
    );

Map<String, dynamic> _$ReportStatusChangeToJson(ReportStatusChange instance) =>
    <String, dynamic>{
      'id': instance.id,
      'fromStatus': instance.fromStatus,
      'toStatus': instance.toStatus,
      'deviceId': instance.deviceId,
      'deviceName': instance.deviceName,
      'outcome': instance.outcome,
      'changedBy': instance.changedBy,
      'changedAt': nullableDateToJson(instance.changedAt),
      'reason': instance.reason,
    };
