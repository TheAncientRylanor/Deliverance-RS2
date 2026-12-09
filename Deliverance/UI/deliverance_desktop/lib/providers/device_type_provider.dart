import 'package:deliverance_desktop/models/device_type.dart';
import 'package:deliverance_desktop/providers/base_provider.dart';

class DeviceTypeProvider extends BaseProvider<DeviceType> {
  DeviceTypeProvider() : super("DeviceType");

  @override
  DeviceType fromJson(data) {
    return DeviceType.fromJson(data);
  }
}
