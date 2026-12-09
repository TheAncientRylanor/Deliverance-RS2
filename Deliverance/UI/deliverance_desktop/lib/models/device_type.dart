class DeviceType {
  final int id;
  final String name;

  const DeviceType({required this.id, required this.name});

  factory DeviceType.fromJson(Map<String, dynamic> json) =>
      DeviceType(id: json['id'] as int, name: json['name'] as String);
}
