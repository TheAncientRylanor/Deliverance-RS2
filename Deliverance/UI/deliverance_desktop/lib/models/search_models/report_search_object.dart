import 'package:deliverance_desktop/models/base_search_object.dart';
import 'package:deliverance_desktop/models/issue_enum.dart';
import 'package:deliverance_desktop/models/report_status_filter.dart';

class ReportSearchObject extends BaseSearchObject {
  String? reportName;
  int? deviceId;
  int? officeId;
  String? userId;
  ReportStatusFilter? status;
  IssueEnum? issueType;
  DateTime? dateFrom;
  DateTime? dateTo;
  ReportSearchObject({
    this.reportName,
    this.deviceId,
    this.officeId,
    this.userId,
    this.status,
    this.issueType,
    this.dateFrom,
    this.dateTo,
    super.page,
    super.pageSize,
    super.includeTotalCount,
    super.sortBy = "Status",
    super.descending = true,
  });

  @override
  Map<String, dynamic> toJson() {
    final map = super.toJson();
    if (reportName != null && reportName!.isNotEmpty) {
      map['ReportName'] = reportName;
    }
    if (deviceId != null) map['DeviceId'] = deviceId;
    if (officeId != null) map['OfficeId'] = officeId;
    if (userId != null) map['UserId'] = userId;
    if (status != null) map['Status'] = status!.value;
    if (issueType != null) map['IssueType'] = issueType!.value;
    if (dateFrom != null) map['DateFrom'] = _date(dateFrom!);
    if (dateTo != null) map['DateTo'] = _date(dateTo!);
    return map;
  }

  static String _date(DateTime date) =>
      "${date.year.toString().padLeft(4, '0')}-"
      "${date.month.toString().padLeft(2, '0')}-"
      "${date.day.toString().padLeft(2, '0')}";
}
