import 'package:flutter/material.dart';

Future<DateTime?> pickDateAndTime(
  BuildContext context, {
  DateTime? initialDate,
  DateTime? firstDate,
  DateTime? lastDate,
}) async {
  final DateTime? pickedDate = await showDatePicker(
    context: context,
    initialDate: initialDate ?? DateTime.now(),
    firstDate: firstDate ?? DateTime(2000),
    lastDate: lastDate ?? DateTime(2100),
    builder: (context, child) => _ThemedPicker(child: child),
  );

  if (pickedDate == null || !context.mounted) return null;

  final TimeOfDay? pickedTime = await showTimePicker(
    context: context,
    initialTime: TimeOfDay.fromDateTime(initialDate ?? DateTime.now()),
    builder: (context, child) => _ThemedPicker(child: child),
  );

  if (pickedTime == null) return null;

  return DateTime(
    pickedDate.year,
    pickedDate.month,
    pickedDate.day,
    pickedTime.hour,
    pickedTime.minute,
  );
}

Future<DateTimeRange?> pickDateRange(
  BuildContext context, {
  DateTimeRange? initialDateRange,
  required DateTime firstDate,
  required DateTime lastDate,
}) {
  return showDateRangePicker(
    context: context,
    firstDate: firstDate,
    lastDate: lastDate,
    initialDateRange: initialDateRange,
    builder: (context, child) => _ThemedPicker(isRange: true, child: child),
  );
}

class _ThemedPicker extends StatelessWidget {
  final Widget? child;
  final bool isRange;
  const _ThemedPicker({required this.child, this.isRange = false});

  static const _rangeDialogMaxSize = Size(520, 680);
  static const _rangeDialogMargin = 48.0;

  @override
  Widget build(BuildContext context) {
    final colorScheme = Theme.of(context).colorScheme;
    final textTheme = Theme.of(context).textTheme;

    final themed = Theme(
      data: Theme.of(context).copyWith(
        colorScheme: colorScheme,
        dialogTheme: DialogThemeData(
          backgroundColor: colorScheme.surface,
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(5)),
        ),
        datePickerTheme: DatePickerThemeData(
          backgroundColor: colorScheme.surface,
          headerBackgroundColor: colorScheme.surfaceContainer,
          headerForegroundColor: colorScheme.onSurface,
          weekdayStyle: TextStyle(color: colorScheme.onSurface),
          dayForegroundColor: WidgetStateProperty.resolveWith(
            (states) => states.contains(WidgetState.selected)
                ? colorScheme.onPrimary
                : colorScheme.onSurface,
          ),
          dayBackgroundColor: WidgetStateProperty.resolveWith(
            (states) => states.contains(WidgetState.selected)
                ? colorScheme.primary
                : Colors.transparent,
          ),
          todayForegroundColor: WidgetStateProperty.all(colorScheme.primary),
          todayBorder: BorderSide(color: colorScheme.primary),
          yearForegroundColor: WidgetStateProperty.resolveWith(
            (states) => states.contains(WidgetState.selected)
                ? colorScheme.onPrimary
                : colorScheme.onSurface,
          ),
          yearBackgroundColor: WidgetStateProperty.resolveWith(
            (states) => states.contains(WidgetState.selected)
                ? colorScheme.primary
                : Colors.transparent,
          ),
          rangePickerBackgroundColor: colorScheme.surface,
          rangePickerHeaderBackgroundColor: colorScheme.surface,
          rangePickerHeaderForegroundColor: colorScheme.primary,
          rangePickerHeaderHelpStyle: textTheme.labelLarge?.copyWith(
            color: colorScheme.primary,
          ),
          rangePickerHeaderHeadlineStyle: textTheme.headlineSmall?.copyWith(
            color: colorScheme.primary,
          ),
          rangeSelectionBackgroundColor: colorScheme.primary.withValues(
            alpha: 0.2,
          ),
          rangePickerShape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(5),
            side: BorderSide(color: colorScheme.outline),
          ),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(5),
            side: BorderSide(color: colorScheme.outline),
          ),
        ),
        timePickerTheme: TimePickerThemeData(
          backgroundColor: colorScheme.surface,
          dialBackgroundColor: colorScheme.surfaceContainer,
          dialHandColor: colorScheme.primary,
          dialTextColor: colorScheme.onSurface,
          hourMinuteColor: colorScheme.surfaceContainer,
          hourMinuteTextColor: colorScheme.onSurface,
          dayPeriodColor: colorScheme.surfaceContainer,
          dayPeriodTextColor: colorScheme.onSurface,
          entryModeIconColor: colorScheme.primary,
          helpTextStyle: TextStyle(color: colorScheme.onSurface),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(5),
            side: BorderSide(color: colorScheme.outline),
          ),
        ),
        appBarTheme: const AppBarThemeData(
          toolbarHeight: 76,
          actionsPadding: EdgeInsets.only(right: 12),
        ),
        iconButtonTheme: IconButtonThemeData(
          style: IconButton.styleFrom(foregroundColor: colorScheme.primary),
        ),
        actionIconTheme: ActionIconThemeData(
          closeButtonIconBuilder: (context) =>
              Icon(Icons.close, size: 34, color: colorScheme.primary),
        ),
        textButtonTheme: TextButtonThemeData(
          style: isRange
              ? TextButton.styleFrom(
                  backgroundColor: colorScheme.outline,
                  disabledBackgroundColor: colorScheme.outline.withValues(
                    alpha: 0.4,
                  ),
                  minimumSize: const Size(100, 44),
                  padding: const EdgeInsets.symmetric(horizontal: 20),
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(5),
                  ),
                  side: BorderSide(color: colorScheme.surface),
                  foregroundBuilder: (context, states, child) =>
                      DefaultTextStyle.merge(
                        style: TextStyle(color: colorScheme.secondary),
                        child: child!,
                      ),
                )
              : TextButton.styleFrom(foregroundColor: colorScheme.primary),
        ),
      ),
      child: child!,
    );

    if (!isRange) return themed;

    final mediaQuery = MediaQuery.of(context);
    final screen = mediaQuery.size;
    final dialogSize = Size(
      (screen.width - _rangeDialogMargin).clamp(
        280.0,
        _rangeDialogMaxSize.width,
      ),
      (screen.height - _rangeDialogMargin).clamp(
        300.0,
        _rangeDialogMaxSize.height,
      ),
    );
    return MediaQuery(
      data: mediaQuery.copyWith(size: dialogSize),
      child: themed,
    );
  }
}
