import 'package:deliverance_mobile/models/app_notification.dart';
import 'package:deliverance_mobile/providers/notification_provider.dart';
import 'package:deliverance_mobile/utils/api_client_exception.dart';
import 'package:deliverance_mobile/utils/util_widgets.dart';
import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

class NotificationsScreen extends StatefulWidget {
  const NotificationsScreen({super.key});

  @override
  State<NotificationsScreen> createState() => _NotificationsScreenState();
}

class _NotificationsScreenState extends State<NotificationsScreen> {
  static final _dateFormat = DateFormat('dd.MM.yyyy HH:mm');
  bool _isMarkingAll = false;

  @override
  void initState() {
    super.initState();
    context.read<NotificationProvider>().load();
  }

  Future<void> _markAsRead(AppNotification notification) async {
    if (notification.isRead) return;
    try {
      await context.read<NotificationProvider>().markAsRead(notification.id);
    } on ApiClientException catch (e) {
      if (mounted) alertBox(context, "Error", e.message, mode: AlertBoxMode.ok);
    }
  }

  Future<void> _markAllAsRead() async {
    setState(() => _isMarkingAll = true);
    try {
      await context.read<NotificationProvider>().markAllAsRead();
    } on ApiClientException catch (e) {
      if (mounted) alertBox(context, "Error", e.message, mode: AlertBoxMode.ok);
    } finally {
      if (mounted) setState(() => _isMarkingAll = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final provider = context.watch<NotificationProvider>();
    final theme = Theme.of(context);
    return RefreshIndicator(
      onRefresh: provider.load,
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 0, 20, 40),
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  provider.unreadCount == 0
                      ? "No unread notifications"
                      : "${provider.unreadCount} unread",
                  style: theme.textTheme.labelMedium,
                ),
              ),
              TextButton(
                onPressed: provider.unreadCount == 0 || _isMarkingAll
                    ? null
                    : _markAllAsRead,
                child: const Text("Mark all as read"),
              ),
            ],
          ),
          if (provider.hasLoadError)
            Padding(
              padding: const EdgeInsets.symmetric(vertical: 10),
              child: Text(
                "Notifications couldn't be loaded. Pull down to try again.",
                style: theme.textTheme.labelMedium?.copyWith(
                  color: theme.colorScheme.error,
                ),
              ),
            ),
          if (provider.items.isEmpty && !provider.hasLoadError)
            Padding(
              padding: const EdgeInsets.only(top: 40),
              child: Center(
                child: Text(
                  "You have no notifications yet. You'll be notified here "
                  "when an admin sees or clears one of your reports.",
                  textAlign: TextAlign.center,
                  style: theme.textTheme.labelMedium,
                ),
              ),
            ),
          for (final notification in provider.items)
            _NotificationTile(
              notification: notification,
              date: _dateFormat.format(notification.createdAt),
              onTap: () => _markAsRead(notification),
            ),
        ],
      ),
    );
  }
}

class _NotificationTile extends StatelessWidget {
  final AppNotification notification;
  final String date;
  final VoidCallback onTap;

  const _NotificationTile({
    required this.notification,
    required this.date,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final isUnread = !notification.isRead;
    return Padding(
      padding: const EdgeInsets.only(top: 12),
      child: Material(
        color: theme.colorScheme.surfaceContainer,
        borderRadius: BorderRadius.circular(8),
        child: InkWell(
          borderRadius: BorderRadius.circular(8),
          onTap: onTap,
          child: Container(
            padding: const EdgeInsets.all(14),
            decoration: BoxDecoration(
              borderRadius: BorderRadius.circular(8),
              border: Border.all(
                color: theme.colorScheme.primary,
                width: isUnread ? 3 : 1,
              ),
            ),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: 12,
              children: [
                Padding(
                  padding: const EdgeInsets.only(top: 6),
                  child: Container(
                    width: 10,
                    height: 10,
                    decoration: BoxDecoration(
                      shape: BoxShape.circle,
                      color: isUnread
                          ? theme.colorScheme.primary
                          : Colors.transparent,
                    ),
                  ),
                ),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    spacing: 4,
                    children: [
                      Text(
                        notification.title,
                        style: theme.textTheme.titleSmall?.copyWith(
                          fontWeight: isUnread
                              ? FontWeight.bold
                              : FontWeight.normal,
                        ),
                      ),
                      Text(
                        notification.text,
                        style: theme.textTheme.bodyMedium,
                      ),
                      Text(
                        isUnread ? "$date · tap to mark as read" : date,
                        style: theme.textTheme.labelSmall,
                      ),
                    ],
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
