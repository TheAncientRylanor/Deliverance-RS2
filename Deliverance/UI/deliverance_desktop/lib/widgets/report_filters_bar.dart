import 'package:deliverance_desktop/models/issue_enum.dart';
import 'package:deliverance_desktop/models/search_models/report_search_object.dart';
import 'package:deliverance_desktop/providers/office_provider.dart';
import 'package:deliverance_desktop/utils/api_client_exception.dart';
import 'package:deliverance_desktop/widgets/custom_date_time_picker.dart';
import 'package:deliverance_desktop/widgets/custom_drop_down.dart';
import 'package:deliverance_desktop/widgets/custom_text_field.dart';
import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

class ReportFiltersBar extends StatefulWidget {
  final ReportSearchObject searchObject;
  final VoidCallback onChanged;

  const ReportFiltersBar({
    super.key,
    required this.searchObject,
    required this.onChanged,
  });

  @override
  State<ReportFiltersBar> createState() => _ReportFiltersBarState();
}

class _ReportFiltersBarState extends State<ReportFiltersBar> {
  static const _all = -1;
  static final _dateFormat = DateFormat('dd.MM.yyyy');

  final _periodController = TextEditingController();
  Map<int, String> _offices = {_all: "All locations"};
  bool _isLoadingOffices = true;
  String? _officesError;

  static final Map<int, String> _issueTypes = {
    _all: "All problem types",
    for (final issue in IssueEnum.values) issue.value: issue.label,
  };

  @override
  void initState() {
    super.initState();
    _periodController.text = _periodText();
    _loadOffices();
  }

  @override
  void dispose() {
    _periodController.dispose();
    super.dispose();
  }

  Future<void> _loadOffices() async {
    try {
      final offices = await context.read<OfficeProvider>().getAll();
      _offices = {
        _all: "All locations",
        for (final office in offices) office.id!: office.name ?? "-",
      };
      _officesError = null;
    } on ApiClientException catch (e) {
      _officesError = e.message;
    } finally {
      if (mounted) setState(() => _isLoadingOffices = false);
    }
  }

  String _periodText() {
    final from = widget.searchObject.dateFrom;
    final to = widget.searchObject.dateTo;
    if (from == null || to == null) return "";
    return "${_dateFormat.format(from)} - ${_dateFormat.format(to)}";
  }

  void _apply() {
    widget.searchObject.page = 1;
    widget.onChanged();
  }

  Future<void> _pickPeriod() async {
    final from = widget.searchObject.dateFrom;
    final to = widget.searchObject.dateTo;
    final now = DateTime.now();
    final range = await pickDateRange(
      context,
      firstDate: DateTime(2020),
      lastDate: DateTime(now.year, now.month, now.day),
      initialDateRange: from == null || to == null
          ? null
          : DateTimeRange(start: from, end: to),
    );
    if (range == null) return;
    setState(() {
      widget.searchObject.dateFrom = range.start;
      widget.searchObject.dateTo = range.end;
      _periodController.text = _periodText();
    });
    _apply();
  }

  void _clearPeriod() {
    setState(() {
      widget.searchObject.dateFrom = null;
      widget.searchObject.dateTo = null;
      _periodController.text = "";
    });
    _apply();
  }

  @override
  Widget build(BuildContext context) {
    final hasPeriod = widget.searchObject.dateFrom != null;
    return Wrap(
      spacing: 40,
      runSpacing: 20,
      alignment: WrapAlignment.center,
      crossAxisAlignment: WrapCrossAlignment.end,
      children: [
        if (_isLoadingOffices)
          const SizedBox(
            width: 300,
            child: Center(child: CircularProgressIndicator()),
          )
        else if (_officesError != null)
          SizedBox(
            width: 300,
            child: Text(
              "Locations couldn't be loaded: $_officesError",
              style: Theme.of(context).textTheme.labelMedium,
            ),
          )
        else
          CustomDropDown<int>(
            items: _offices,
            label: "Location",
            initialValue: widget.searchObject.officeId ?? _all,
            onChanged: (value) {
              widget.searchObject.officeId = value == null || value == _all
                  ? null
                  : value;
              _apply();
            },
          ),
        CustomDropDown<int>(
          items: _issueTypes,
          label: "Problem type",
          initialValue: widget.searchObject.issueType?.value ?? _all,
          onChanged: (value) {
            widget.searchObject.issueType = value == null || value == _all
                ? null
                : IssueEnum.fromValue(value);
            _apply();
          },
        ),
        SizedBox(
          width: 300,
          child: CustomTextField(
            controller: _periodController,
            readOnly: true,
            labelText: "Time period",
            prefixIcon: Icon(
              Icons.date_range,
              size: 30,
              color: Theme.of(context).colorScheme.primary,
            ),
            suffixIcon: hasPeriod
                ? IconButton(
                    onPressed: _clearPeriod,
                    color: Theme.of(context).colorScheme.primary,
                    icon: const Icon(Icons.close, size: 30),
                  )
                : null,
            onTap: _pickPeriod,
          ),
        ),
      ],
    );
  }
}
