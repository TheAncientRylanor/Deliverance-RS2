import 'package:deliverance_mobile/providers/notification_provider.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

class NotificationBell extends StatelessWidget {
  final VoidCallback onPressed;

  const NotificationBell({super.key, required this.onPressed});

  @override
  Widget build(BuildContext context) {
    final unread = context.watch<NotificationProvider>().unreadCount;
    final theme = Theme.of(context);
    return IconButton(
      tooltip: "Notifications",
      onPressed: onPressed,
      icon: Badge(
        isLabelVisible: unread > 0,
        label: Text(unread > 99 ? "99+" : "$unread"),
        child: Icon(
          unread > 0 ? Icons.notifications_active : Icons.notifications_none,
          color: theme.colorScheme.primary,
          size: 36,
        ),
      ),
    );
  }
}
