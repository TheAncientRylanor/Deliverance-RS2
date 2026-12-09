import 'package:deliverance_desktop/models/device_type.dart';
import 'package:deliverance_desktop/providers/device_type_provider.dart';
import 'package:deliverance_desktop/utils/api_client_exception.dart';
import 'package:deliverance_desktop/utils/constants.dart';
import 'package:deliverance_desktop/widgets/custom_text_field.dart';
import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';
import 'package:provider/provider.dart';

class DevicePalette extends StatefulWidget {
  final bool isViewMode;

  const DevicePalette({super.key, required this.isViewMode});

  @override
  State<DevicePalette> createState() => _DevicePaletteState();
}

class _DevicePaletteState extends State<DevicePalette> {
  static const double _openWidth = 250;
  static const double _collapsedWidth = 80;
  static const Duration _animationDuration = Duration(milliseconds: 250);

  final _searchController = TextEditingController();
  bool _isOpen = true;
  List<DeviceType> _deviceTypes = [];
  bool _isLoading = true;
  String? _loadError;

  @override
  void initState() {
    super.initState();
    _searchController.addListener(() => setState(() {}));
    _loadDeviceTypes();
  }

  Future<void> _loadDeviceTypes() async {
    setState(() {
      _isLoading = true;
      _loadError = null;
    });
    try {
      final result = await context.read<DeviceTypeProvider>().get();
      if (!mounted) return;
      setState(() => _deviceTypes = result.items ?? []);
    } on ApiClientException catch (e) {
      if (mounted) setState(() => _loadError = e.message);
    } catch (_) {
      if (mounted) {
        setState(() => _loadError = "Couldn't load the device types.");
      }
    } finally {
      if (mounted) setState(() => _isLoading = false);
    }
  }

  @override
  void didUpdateWidget(DevicePalette oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (widget.isViewMode != oldWidget.isViewMode) {
      _isOpen = !widget.isViewMode;
    }
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  List<DeviceType> get _visibleTypes {
    final query = _searchController.text.trim().toLowerCase();
    return _deviceTypes
        .where((type) => type.name.toLowerCase().contains(query))
        .toList();
  }

  List<Widget> _buildTypeList(ThemeData theme, List<DeviceType> visibleTypes) {
    if (_isLoading) {
      return [const CircularProgressIndicator()];
    }
    if (_loadError != null) {
      return [
        Text(
          _loadError!,
          textAlign: TextAlign.center,
          style: theme.textTheme.labelSmall,
        ),
        TextButton(onPressed: _loadDeviceTypes, child: const Text("Retry")),
      ];
    }
    return [
      for (final type in visibleTypes) _PaletteItem(type: type),
      if (visibleTypes.isEmpty)
        Text("No matching devices", style: theme.textTheme.labelSmall),
    ];
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final visibleTypes = _visibleTypes;
    return AnimatedContainer(
      duration: _animationDuration,
      curve: Curves.easeInOut,
      width: _isOpen ? _openWidth : _collapsedWidth,
      decoration: BoxDecoration(
        color: theme.colorScheme.surface,
        border: Border(
          right: BorderSide(color: theme.colorScheme.primary, width: 2),
        ),
      ),
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(15.0),
        child: Column(
          spacing: 20,
          children: [
            IconButton(
              tooltip: widget.isViewMode
                  ? "Switch to edit mode to add devices"
                  : null,
              icon: Icon(
                _isOpen ? Icons.arrow_back_outlined : Icons.arrow_forward,
              ),
              color: theme.colorScheme.primary,
              iconSize: 30,
              onPressed: widget.isViewMode
                  ? null
                  : () => setState(() => _isOpen = !_isOpen),
            ),
            if (_isOpen) ...[
              CustomTextField(
                controller: _searchController,
                labelText: "Search device",
              ),
              const SizedBox(height: 50),
              ..._buildTypeList(theme, visibleTypes),
            ],
          ],
        ),
      ),
    );
  }
}

class _PaletteItem extends StatelessWidget {
  final DeviceType type;

  const _PaletteItem({required this.type});

  Widget _icon(double size) => SvgPicture.asset(
    iconForType(type.name),
    width: size,
    height: size,
    colorFilter: const ColorFilter.mode(Colors.white, BlendMode.srcIn),
  );

  @override
  Widget build(BuildContext context) {
    return Column(
      spacing: 10,
      children: [
        Draggable<DeviceType>(
          data: type,
          feedback: Material(color: Colors.transparent, child: _icon(80)),
          childWhenDragging: Opacity(opacity: 0.3, child: _icon(50)),
          child: _icon(50),
        ),
        Text(type.name, style: Theme.of(context).textTheme.labelMedium),
      ],
    );
  }
}
