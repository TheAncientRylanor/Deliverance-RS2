import 'package:deliverance_desktop/layouts/master_screen.dart';
import 'package:deliverance_desktop/models/office.dart';
import 'package:deliverance_desktop/providers/office_provider.dart';
import 'package:deliverance_desktop/screens/add_office_screen.dart';
import 'package:deliverance_desktop/utils/api_client_exception.dart';
import 'package:deliverance_desktop/utils/util_widgets.dart';
import 'package:deliverance_desktop/widgets/custom_buttons.dart';
import 'package:deliverance_desktop/widgets/custom_drop_down.dart';
import 'package:deliverance_desktop/widgets/custom_text_field.dart';
import 'package:deliverance_desktop/widgets/custom_toast.dart';
import 'package:deliverance_desktop/widgets/full_screen_office_map.dart';
import 'package:deliverance_desktop/widgets/office_canvas.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

class OfficesScreen extends StatefulWidget {
  const OfficesScreen({super.key});

  @override
  State<OfficesScreen> createState() => _OfficesScreenState();
}

class _OfficesScreenState extends State<OfficesScreen> {
  late OfficeProvider _officeProvider;
  Map<int, String> _offices = {};
  Office? _selectedOffice;
  int? selectedKey;
  bool isLoading = true;
  bool isLoadingOffice = false;
  bool _isDeleting = false;
  final _searchController = TextEditingController();
  String? _nameFilter;
  int _dropDownVersion = 0;

  @override
  void initState() {
    super.initState();
    isLoading = true;
    initValues();
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  void initValues() async {
    _officeProvider = context.read<OfficeProvider>();
    loadValues();
  }

  void loadValues() async {
    try {
      final offices = await _officeProvider.getAll(name: _nameFilter);
      _offices = Map.fromEntries(
        offices.map(
          (office) => MapEntry(office.id as int, office.name as String),
        ),
      );
      if (selectedKey != null && !_offices.containsKey(selectedKey)) {
        _clearSelection();
      }
    } on ApiClientException catch (e) {
      if (!mounted) return;
      alertBoxMoveBack(context, "Error", e.message, onRetry: loadValues);
    } finally {
      if (mounted) {
        setState(() {
          isLoading = false;
        });
      }
    }
  }

  void _clearSelection() {
    selectedKey = null;
    _selectedOffice = null;
    _dropDownVersion++;
  }

  void _search(String value) {
    final name = value.trim();
    _nameFilter = name.isEmpty ? null : name;
    loadValues();
  }

  Future<void> _deleteOffice() async {
    final office = _selectedOffice;
    if (office == null) return;
    final confirmed = await alertBox(
      context,
      "Delete office",
      "Delete ${office.name}? Its map and all of its devices will be removed. "
          "This can't be undone.",
      mode: AlertBoxMode.choice,
    );
    if (confirmed != true || !mounted) return;

    setState(() => _isDeleting = true);
    try {
      await _officeProvider.remove(office.id!);
      if (!mounted) return;
      showCustomToast(
        context,
        "${office.name} was deleted.",
        type: ToastType.success,
      );
      setState(_clearSelection);
      loadValues();
    } on ApiClientException catch (e) {
      if (mounted) alertBox(context, "Can't delete office", e.message);
    } finally {
      if (mounted) setState(() => _isDeleting = false);
    }
  }

  Future<void> _getOffice() async {
    setState(() {
      isLoadingOffice = true;
      _selectedOffice = null;
    });
    try {
      if (selectedKey != null) {
        _selectedOffice = await _officeProvider.getById(selectedKey!);
      }
    } on ApiClientException catch (e) {
      if (!mounted) return;
      alertBox(context, "Error", e.message);
    } finally {
      if (mounted) {
        setState(() {
          isLoadingOffice = false;
        });
      }
    }
  }

  Future<void> _enterFullScreenMap() async {
    final office = _selectedOffice;
    if (office == null) return;
    await Navigator.of(context).push(
      MaterialPageRoute(
        fullscreenDialog: true,
        builder: (_) => FullScreenOfficeMap(
          office: office,
          backgroundColor: Theme.of(context).colorScheme.surfaceContainer,
          iconColor: Theme.of(context).colorScheme.primary,
          isReport: false,
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return MasterScreen(
      title: "Offices",
      child: isLoading
          ? globalLoadingSpinner()
          : FractionallySizedBox(
              widthFactor: 0.9,
              child: SingleChildScrollView(
                child: Column(
                  mainAxisAlignment: MainAxisAlignment.start,
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const SizedBox(height: 100),
                    Wrap(
                      spacing: 50,
                      runSpacing: 20,
                      alignment: WrapAlignment.end,
                      runAlignment: WrapAlignment.center,
                      crossAxisAlignment: WrapCrossAlignment.end,
                      children: [
                        CustomTextField(
                          controller: _searchController,
                          width: 300,
                          labelText: "Search offices by name",
                          prefixIcon: Icon(
                            Icons.search,
                            size: 30,
                            color: Theme.of(context).colorScheme.primary,
                          ),
                          suffixIcon: IconButton(
                            onPressed: () {
                              _searchController.clear();
                              _search("");
                            },
                            color: Theme.of(context).colorScheme.primary,
                            icon: Icon(Icons.close, size: 30),
                          ),
                          onSubmited: _search,
                        ),
                        CustomDropDown(
                          key: ValueKey(_dropDownVersion),
                          items: _offices,
                          label: "Offices",
                          initialValue: selectedKey,
                          onChanged: (value) {
                            selectedKey = value;
                            _getOffice();
                          },
                        ),
                        SecondaryButton(
                          onPressed: () async {
                            final result = await Navigator.push(
                              context,
                              MaterialPageRoute(
                                builder: (context) => AddOfficeScreen(),
                              ),
                            );
                            if (!mounted) return;
                            if (result == true) {
                              setState(() {
                                isLoading = true;
                              });
                              loadValues();
                            }
                          },
                          label: "Add new office",
                          icon: Icon(Icons.add, size: 25),
                          width: 205,
                        ),
                      ],
                    ),
                    Padding(
                      padding: const EdgeInsets.symmetric(vertical: 50),
                      child: Stack(
                        children: [
                          LayoutBuilder(
                            builder: (context, constraints) {
                              final height = (constraints.maxWidth * 0.5).clamp(
                                400.0,
                                700.0,
                              );
                              final Size canvasSize = Size(
                                constraints.maxWidth,
                                height,
                              );
                              return Container(
                                width: double.infinity,
                                height: height,
                                decoration: BoxDecoration(
                                  color: Theme.of(
                                    context,
                                  ).colorScheme.surfaceContainer,
                                  border: Border.all(
                                    color: Theme.of(
                                      context,
                                    ).colorScheme.primary,
                                  ),
                                  borderRadius: BorderRadius.circular(8),
                                ),
                                child: isLoadingOffice
                                    ? globalLoadingSpinner()
                                    : _selectedOffice != null
                                    ? OfficeCanvas(
                                        office: _selectedOffice!,
                                        canvasSize: canvasSize,
                                        isReport: false,
                                      )
                                    : null,
                              );
                            },
                          ),
                          Positioned(
                            bottom: 0,
                            right: 0,
                            child: IconButton(
                              onPressed: _selectedOffice == null
                                  ? null
                                  : _enterFullScreenMap,
                              icon: Icon(Icons.fullscreen, size: 80),
                              color: Theme.of(context).colorScheme.primary,
                            ),
                          ),
                        ],
                      ),
                    ),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.end,
                      spacing: 20,
                      children: [
                        SecondaryButton(
                          onPressed: _selectedOffice == null || _isDeleting
                              ? null
                              : _deleteOffice,
                          isLoading: _isDeleting,
                          label: "Delete",
                          icon: Icon(Icons.delete, size: 25),
                        ),
                        PrimaryButton(
                          onPressed: _selectedOffice == null
                              ? null
                              : () async {
                                  final office = _selectedOffice!;
                                  final result = await Navigator.push(
                                    context,
                                    MaterialPageRoute(
                                      builder: (context) =>
                                          AddOfficeScreen(office: office),
                                    ),
                                  );
                                  if (!mounted) return;
                                  if (result == true) {
                                    setState(() {
                                      isLoading = true;
                                    });
                                    loadValues();
                                    _getOffice();
                                  }
                                },
                          label: "Edit",
                          icon: Icon(
                            Icons.edit,
                            color: Theme.of(context).colorScheme.surface,
                          ),
                        ),
                      ],
                    ),
                    SizedBox(height: 50),
                  ],
                ),
              ),
            ),
    );
  }
}
