import 'package:deliverance_desktop/models/report.dart';
import 'package:deliverance_desktop/models/report_outcome_enum.dart';
import 'package:deliverance_desktop/utils/form_validators.dart';
import 'package:deliverance_desktop/widgets/custom_buttons.dart';
import 'package:deliverance_desktop/widgets/custom_text_field.dart';
import 'package:deliverance_desktop/widgets/report_history_list.dart';
import 'package:flutter/material.dart';

String deviceOutcomeText(DeviceReport deviceReport) {
  final outcome = ReportOutcomeEnum.fromValue(deviceReport.outcome);
  if (outcome == null) return "No outcome yet";
  final by = deviceReport.outcomeBy == null
      ? ""
      : " by ${deviceReport.outcomeBy}";
  return "${outcome.label}$by, ${formatReportDateTime(deviceReport.outcomeAt)}";
}

Future<String?> showOutcomeReasonDialog(
  BuildContext context, {
  required String deviceName,
  required ReportOutcomeEnum outcome,
}) {
  final controller = TextEditingController();
  final formKey = GlobalKey<FormState>();
  final isFalseAlarm = outcome == ReportOutcomeEnum.falseAlarm;
  return showDialog<String>(
    context: context,
    builder: (dialogContext) {
      final theme = Theme.of(dialogContext);
      return AlertDialog(
        backgroundColor: theme.colorScheme.surface,
        title: Center(child: Text("$deviceName - ${outcome.label}")),
        content: SizedBox(
          width: 500,
          child: Form(
            key: formKey,
            child: CustomTextField(
              controller: controller,
              labelText: isFalseAlarm ? "Reason" : "Reason (optional)",
              maxLines: 4,
              maxLength: FieldLimits.commentMax,
              validator: (value) {
                final text = (value as String?)?.trim() ?? "";
                if (isFalseAlarm && text.isEmpty) {
                  return "Write why this device is a false alarm";
                }
                return maxLength('Reason', FieldLimits.commentMax)(value);
              },
            ),
          ),
        ),
        actions: [
          Row(
            spacing: 12,
            children: [
              Expanded(
                child: SecondaryButton(
                  onPressed: () => Navigator.pop(dialogContext),
                  label: "Cancel",
                ),
              ),
              Expanded(
                child: PrimaryButton(
                  onPressed: () {
                    if (!formKey.currentState!.validate()) return;
                    Navigator.pop(dialogContext, controller.text.trim());
                  },
                  label: "Save",
                ),
              ),
            ],
          ),
        ],
      );
    },
  ).whenComplete(controller.dispose);
}

class DeviceOutcomesSection extends StatelessWidget {
  final Report report;
  final bool canEdit;
  final int? busyDeviceId;
  final void Function(DeviceReport deviceReport, ReportOutcomeEnum outcome)?
  onSetOutcome;

  const DeviceOutcomesSection({
    super.key,
    required this.report,
    required this.canEdit,
    this.busyDeviceId,
    this.onSetOutcome,
  });

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final rows = [
      for (final officeReport in report.officeReports ?? <OfficeReport>[])
        for (final deviceReport
            in officeReport.deviceReports ?? <DeviceReport>[])
          (officeReport.name ?? '-', deviceReport),
    ];
    if (rows.isEmpty) {
      return Text(
        "No devices were tagged in this report.",
        style: theme.textTheme.labelMedium,
      );
    }
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: 10,
      children: [
        for (final (officeName, deviceReport) in rows)
          _buildRow(theme, officeName, deviceReport),
      ],
    );
  }

  Widget _buildRow(
    ThemeData theme,
    String officeName,
    DeviceReport deviceReport,
  ) {
    final isBusy = busyDeviceId == deviceReport.deviceId;
    final isDisabled = !canEdit || busyDeviceId != null;
    final outcome = ReportOutcomeEnum.fromValue(deviceReport.outcome);
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
      decoration: BoxDecoration(
        color: theme.colorScheme.surfaceContainer,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(
          color: outcome == null
              ? theme.colorScheme.outline
              : theme.colorScheme.primary,
        ),
      ),
      child: Row(
        spacing: 12,
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: 4,
              children: [
                Text(
                  "${deviceReport.name ?? 'Device'} ($officeName)",
                  style: theme.textTheme.bodyLarge,
                ),
                Text(
                  deviceOutcomeText(deviceReport),
                  style: theme.textTheme.labelMedium,
                ),
                if (deviceReport.outcomeReason?.isNotEmpty ?? false)
                  Text(
                    "Reason: ${deviceReport.outcomeReason}",
                    style: theme.textTheme.labelSmall,
                  ),
              ],
            ),
          ),
          if (canEdit) ...[
            SecondaryButton(
              onPressed: isDisabled
                  ? null
                  : () => onSetOutcome?.call(
                      deviceReport,
                      ReportOutcomeEnum.falseAlarm,
                    ),
              label: "False alarm",
              width: 140,
            ),
            PrimaryButton(
              onPressed: isDisabled
                  ? null
                  : () => onSetOutcome?.call(
                      deviceReport,
                      ReportOutcomeEnum.resolved,
                    ),
              label: "Resolved",
              isLoading: isBusy,
              width: 140,
            ),
          ],
        ],
      ),
    );
  }
}
