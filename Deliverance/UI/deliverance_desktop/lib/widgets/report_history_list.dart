import 'package:deliverance_desktop/models/report.dart';
import 'package:deliverance_desktop/models/report_outcome_enum.dart';
import 'package:deliverance_desktop/models/report_state_enum.dart';
import 'package:flutter/material.dart';
import 'package:intl/intl.dart' show DateFormat;

String formatReportDateTime(DateTime? date) =>
    date == null ? '-' : DateFormat('dd.MM.yyyy HH:mm').format(date);

String describeStatusChange(ReportStatusChange change) {
  final outcome = ReportOutcomeEnum.fromValue(change.outcome);
  if (change.deviceId != null) {
    return "Marked ${change.deviceName ?? 'device'} as "
        "${outcome?.label.toLowerCase() ?? 'checked'}";
  }
  if (change.toStatus == ReportStateEnum.draft.label) return "Saved as draft";
  if (change.toStatus == ReportStateEnum.unseen.label) return "Sent";
  if (change.toStatus == ReportStateEnum.seen.label) return "Marked as seen";
  if (change.toStatus == ReportStateEnum.cleared.label) {
    return outcome == ReportOutcomeEnum.falseAlarm
        ? "Cleared as false alarm"
        : "Cleared as resolved";
  }
  return change.toStatus ?? '-';
}

class ReportHistoryList extends StatelessWidget {
  final List<ReportStatusChange> changes;

  const ReportHistoryList({super.key, required this.changes});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final style = theme.textTheme.labelMedium;
    final headerStyle = style?.copyWith(fontWeight: FontWeight.bold);
    if (changes.isEmpty) {
      return Text("No changes recorded yet.", style: style);
    }

    Widget cell(String text, {TextStyle? textStyle}) => Padding(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
      child: Text(text, style: textStyle ?? style),
    );

    return Table(
      border: TableBorder.all(color: theme.colorScheme.primary),
      defaultVerticalAlignment: TableCellVerticalAlignment.middle,
      columnWidths: const {
        0: IntrinsicColumnWidth(),
        1: IntrinsicColumnWidth(),
        2: IntrinsicColumnWidth(),
        3: FlexColumnWidth(),
      },
      children: [
        TableRow(
          decoration: BoxDecoration(color: theme.colorScheme.surfaceContainer),
          children: [
            cell("When", textStyle: headerStyle),
            cell("Who", textStyle: headerStyle),
            cell("Change", textStyle: headerStyle),
            cell("Reason", textStyle: headerStyle),
          ],
        ),
        for (final change in changes)
          TableRow(
            children: [
              cell(formatReportDateTime(change.changedAt)),
              cell(change.changedBy ?? '-'),
              cell(describeStatusChange(change)),
              cell(change.reason ?? '-'),
            ],
          ),
      ],
    );
  }
}
