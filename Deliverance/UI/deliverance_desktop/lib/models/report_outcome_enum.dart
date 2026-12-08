enum ReportOutcomeEnum {
  resolved(1, 'Resolved'),
  falseAlarm(2, 'False alarm');

  final int value;
  final String label;
  const ReportOutcomeEnum(this.value, this.label);

  static ReportOutcomeEnum? fromValue(int? value) {
    for (final outcome in ReportOutcomeEnum.values) {
      if (outcome.value == value) return outcome;
    }
    return null;
  }
}
