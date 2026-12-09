enum ChatBotStatus {
  ready(1),
  loading(2),
  starting(3),
  modelMissing(4);

  final int value;
  const ChatBotStatus(this.value);

  static ChatBotStatus fromValue(int value) => ChatBotStatus.values.firstWhere(
    (e) => e.value == value,
    orElse: () => ChatBotStatus.starting,
  );
}

class ChatBotStatusInfo {
  final ChatBotStatus status;
  final String message;

  const ChatBotStatusInfo({required this.status, required this.message});

  bool get isReady => status == ChatBotStatus.ready;

  factory ChatBotStatusInfo.fromJson(Map<String, dynamic> json) =>
      ChatBotStatusInfo(
        status: ChatBotStatus.fromValue(json['status'] as int),
        message: json['message'] as String? ?? '',
      );
}
