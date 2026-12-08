import 'package:deliverance_mobile/models/notification_type_enum.dart';
import 'package:deliverance_mobile/utils/date_json.dart';

class AppNotification {
  final int id;
  final NotificationTypeEnum type;
  final String title;
  final String text;
  bool isRead;
  final DateTime createdAt;
  final int? reportId;

  AppNotification({
    required this.id,
    required this.type,
    required this.title,
    required this.text,
    required this.isRead,
    required this.createdAt,
    this.reportId,
  });

  factory AppNotification.fromJson(Map<String, dynamic> json) =>
      AppNotification(
        id: json['id'] as int,
        type: NotificationTypeEnum.fromValue(json['type'] as int),
        title: json['title'] as String,
        text: json['text'] as String,
        isRead: json['isRead'] as bool,
        createdAt: dateFromJson(json['createdAt'] as String),
        reportId: json['reportId'] as int?,
      );
}
