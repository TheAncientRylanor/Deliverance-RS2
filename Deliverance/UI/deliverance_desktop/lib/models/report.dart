import 'package:deliverance_desktop/models/user.dart';
import 'package:deliverance_desktop/utils/date_json.dart';
import 'package:json_annotation/json_annotation.dart';

part 'report.g.dart';

@JsonSerializable()
class Report {
  final int? id;
  final String? reportName;
  final String? status;
  @JsonKey(fromJson: nullableDateFromJson, toJson: nullableDateToJson)
  final DateTime? dateReported;
  final int? severity;
  final int? issueType;
  final String? detail;
  final String? userUUID;
  final User? user;
  final String? reportClearedBy;
  final String? comment;
  @JsonKey(fromJson: nullableDateFromJson, toJson: nullableDateToJson)
  final DateTime? dateCleared;
  final int? outcome;
  final String? reportSeenBy;
  @JsonKey(fromJson: nullableDateFromJson, toJson: nullableDateToJson)
  final DateTime? dateSeen;
  final List<OfficeReport>? officeReports;
  final List<ReportOccurrence>? reportOccurrences;
  final List<ReportStatusChange>? statusChanges;

  Report({
    this.id,
    this.reportName,
    this.status,
    this.dateReported,
    this.severity,
    this.issueType,
    this.detail,
    this.userUUID,
    this.user,
    this.reportClearedBy,
    this.comment,
    this.dateCleared,
    this.outcome,
    this.reportSeenBy,
    this.dateSeen,
    this.officeReports,
    this.reportOccurrences,
    this.statusChanges,
  });

  DeviceReport? deviceReportFor(int? deviceId) {
    for (final officeReport in officeReports ?? <OfficeReport>[]) {
      for (final deviceReport
          in officeReport.deviceReports ?? <DeviceReport>[]) {
        if (deviceReport.deviceId == deviceId) return deviceReport;
      }
    }
    return null;
  }

  factory Report.fromJson(Map<String, dynamic> json) => _$ReportFromJson(json);

  Map<String, dynamic> toJson() => _$ReportToJson(this);
}

@JsonSerializable()
class OfficeReport {
  final int id;
  final int reportId;
  final int officeId;
  final String? name;
  final int? numReportedDevices;
  final List<DeviceReport>? deviceReports;

  OfficeReport({
    required this.id,
    required this.reportId,
    required this.officeId,
    this.name,
    this.numReportedDevices,
    this.deviceReports,
  });

  factory OfficeReport.fromJson(Map<String, dynamic> json) =>
      _$OfficeReportFromJson(json);

  Map<String, dynamic> toJson() => _$OfficeReportToJson(this);
}

@JsonSerializable()
class DeviceReport {
  final int? id;
  final int? severity;
  final String? detail;
  final int? officeReportId;
  final int? deviceId;
  final String? name;
  final int? outcome;
  final String? outcomeReason;
  @JsonKey(fromJson: nullableDateFromJson, toJson: nullableDateToJson)
  final DateTime? outcomeAt;
  final String? outcomeBy;

  DeviceReport({
    this.id,
    this.severity,
    this.detail,
    this.officeReportId,
    this.deviceId,
    this.name,
    this.outcome,
    this.outcomeReason,
    this.outcomeAt,
    this.outcomeBy,
  });

  factory DeviceReport.fromJson(Map<String, dynamic> json) =>
      _$DeviceReportFromJson(json);

  Map<String, dynamic> toJson() => _$DeviceReportToJson(this);
}

@JsonSerializable()
class ReportOccurrence {
  final String? question;
  final int? answer;

  ReportOccurrence({this.question, this.answer});

  factory ReportOccurrence.fromJson(Map<String, dynamic> json) =>
      _$ReportOccurrenceFromJson(json);

  Map<String, dynamic> toJson() => _$ReportOccurrenceToJson(this);
}

@JsonSerializable()
class ReportStatusChange {
  final int? id;
  final String? fromStatus;
  final String? toStatus;
  final int? deviceId;
  final String? deviceName;
  final int? outcome;
  final String? changedBy;
  @JsonKey(fromJson: nullableDateFromJson, toJson: nullableDateToJson)
  final DateTime? changedAt;
  final String? reason;

  ReportStatusChange({
    this.id,
    this.fromStatus,
    this.toStatus,
    this.deviceId,
    this.deviceName,
    this.outcome,
    this.changedBy,
    this.changedAt,
    this.reason,
  });

  factory ReportStatusChange.fromJson(Map<String, dynamic> json) =>
      _$ReportStatusChangeFromJson(json);

  Map<String, dynamic> toJson() => _$ReportStatusChangeToJson(this);
}
