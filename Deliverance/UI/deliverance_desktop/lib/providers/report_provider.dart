import 'dart:convert';

import 'package:deliverance_desktop/models/report.dart';
import 'package:deliverance_desktop/models/report_outcome_enum.dart';
import 'package:deliverance_desktop/providers/base_provider.dart';
import 'package:http/http.dart' as http;

class ReportProvider extends BaseProvider<Report> {
  ReportProvider() : super("Report");
  @override
  Report fromJson(data) {
    return Report.fromJson(data);
  }

  Future<Report> seen(int id) async {
    final response = await sendWithRetry(() async {
      var uri = Uri.parse("${BaseProvider.baseUrl}$endpoint/Seen/$id");
      var headers = createHeaders();
      return await http.put(uri, headers: headers);
    });
    var data = jsonDecode(response.body);
    final parsed = fromJson(data);
    setData(parsed);
    return parsed;
  }

  Future<Report> clear(
    int id, {
    String? comment,
    int? issueType,
    ReportOutcomeEnum outcome = ReportOutcomeEnum.resolved,
  }) async {
    final response = await sendWithRetry(() async {
      var uri = Uri.parse("${BaseProvider.baseUrl}$endpoint/Clear/$id");
      var headers = createHeaders();
      var body = jsonEncode({
        'comment': comment,
        'issueType': issueType,
        'outcome': outcome.value,
      });
      return await http.put(uri, headers: headers, body: body);
    });
    var data = jsonDecode(response.body);
    final parsed = fromJson(data);
    setData(parsed);
    return parsed;
  }

  Future<Report> setDeviceOutcome(
    int id,
    int deviceId,
    ReportOutcomeEnum outcome, {
    String? reason,
  }) async {
    final response = await sendWithRetry(() async {
      var uri = Uri.parse(
        "${BaseProvider.baseUrl}$endpoint/$id/DeviceOutcome/$deviceId",
      );
      var headers = createHeaders();
      var body = jsonEncode({'outcome': outcome.value, 'reason': reason});
      return await http.put(uri, headers: headers, body: body);
    });
    var data = jsonDecode(response.body);
    final parsed = fromJson(data);
    setData(parsed);
    return parsed;
  }
}
