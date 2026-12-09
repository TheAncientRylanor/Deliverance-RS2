import 'package:deliverance_desktop/models/office.dart';
import 'package:flutter/material.dart';

class DeviceDetails {
  final String? name;
  final String? ipAddress;
  final String? subnetMask;
  final String? vlanID;
  final String? os;
  final String? manufacturer;
  final String? macAddress;
  final int? enrollmentId;

  const DeviceDetails({
    this.name,
    this.ipAddress,
    this.subnetMask,
    this.vlanID,
    this.os,
    this.manufacturer,
    this.macAddress,
    this.enrollmentId,
  });

  static String? clean(String? value) {
    final trimmed = value?.trim();
    return trimmed == null || trimmed.isEmpty ? null : trimmed;
  }

  @override
  bool operator ==(Object other) =>
      other is DeviceDetails &&
      other.name == name &&
      other.ipAddress == ipAddress &&
      other.subnetMask == subnetMask &&
      other.vlanID == vlanID &&
      other.os == os &&
      other.manufacturer == manufacturer &&
      other.macAddress == macAddress &&
      other.enrollmentId == enrollmentId;

  @override
  int get hashCode => Object.hash(
    name,
    ipAddress,
    subnetMask,
    vlanID,
    os,
    manufacturer,
    macAddress,
    enrollmentId,
  );
}

class PlacedDevice {
  final int? id;
  final int deviceTypeId;
  final String type;
  Offset position;
  DeviceDetails details;
  Scout? scout;

  PlacedDevice({
    this.id,
    required this.deviceTypeId,
    required this.type,
    required this.position,
    this.details = const DeviceDetails(),
    this.scout,
  });

  factory PlacedDevice.fromDevice(Devices device) => PlacedDevice(
    id: device.id,
    deviceTypeId: device.deviceTypeId ?? 0,
    type: device.type ?? "",
    position: Offset(device.positionX ?? 0, device.positionY ?? 0),
    scout: device.scout,
    details: DeviceDetails(
      name: DeviceDetails.clean(device.name),
      ipAddress: DeviceDetails.clean(device.ipAddress),
      subnetMask: DeviceDetails.clean(device.subnetMask),
      vlanID: DeviceDetails.clean(device.vlanID),
      os: DeviceDetails.clean(device.os),
      manufacturer: DeviceDetails.clean(device.manufacturer),
      macAddress: DeviceDetails.clean(device.macAddress),
    ),
  );

  Devices toDevice(int? officeId) => Devices(
    id: id ?? 0,
    name: details.name,
    officeId: officeId,
    positionX: position.dx,
    positionY: position.dy,
    deviceTypeId: deviceTypeId,
    ipAddress: details.ipAddress,
    macAddress: details.macAddress,
    subnetMask: details.subnetMask,
    vlanID: details.vlanID,
    os: details.os,
    manufacturer: details.manufacturer,
    enrollmentId: details.enrollmentId,
  );
}
