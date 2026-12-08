import 'dart:async';

import 'package:deliverance_mobile/models/chat_bot_message.dart';
import 'package:deliverance_mobile/models/chat_bot_status.dart';
import 'package:deliverance_mobile/models/conversation.dart';
import 'package:deliverance_mobile/providers/chat_bot_provider.dart';
import 'package:deliverance_mobile/utils/api_client_exception.dart';
import 'package:deliverance_mobile/utils/form_validators.dart';
import 'package:deliverance_mobile/utils/util_widgets.dart';
import 'package:deliverance_mobile/widgets/custom_text_field.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

class ChatBotScreen extends StatefulWidget {
  const ChatBotScreen({super.key});

  @override
  State<ChatBotScreen> createState() => _ChatBotScreenState();
}

class _ChatBotScreenState extends State<ChatBotScreen> {
  late ChatBotProvider _chatBotProvider;
  final List<ChatBotMessage> _chatBotList = [];
  final TextEditingController _chatBotMessageController =
      TextEditingController();
  final ScrollController _scrollController = ScrollController();
  final List<Conversation> _chatBotConversationList = <Conversation>[];
  int? _conversationId;
  bool _isSending = false;
  bool _showConversations = false;
  static const _pageSize = 10;
  bool _isLoadingMore = false;
  bool _hasMore = false;

  static const _statusRefresh = Duration(seconds: 5);
  static const _readyStatusRefresh = Duration(seconds: 10);
  ChatBotStatusInfo? _status;
  Timer? _statusTimer;
  bool _isCheckingStatus = false;

  bool get _isOpeningConversation => _isLoadingMore && _chatBotList.isEmpty;
  bool get _isReady => _status?.isReady == true;
  bool get _canSend => _isReady && !_isSending && !_isOpeningConversation;

  @override
  void initState() {
    super.initState();
    _chatBotProvider = context.read<ChatBotProvider>();
    _scrollController.addListener(_loadMoreIfNeeded);
    _loadConversations();
    _checkStatus();
  }

  Future<void> _checkStatus() async {
    if (_isCheckingStatus) return;
    _isCheckingStatus = true;
    _statusTimer?.cancel();
    ChatBotStatusInfo status;
    try {
      status = await _chatBotProvider.getStatus();
    } on ApiClientException catch (e) {
      status = ChatBotStatusInfo(
        status: ChatBotStatus.starting,
        message: e.message,
      );
    } catch (_) {
      status = ChatBotStatusInfo(
        status: ChatBotStatus.starting,
        message: "Can't reach the server right now. Trying again...",
      );
    } finally {
      _isCheckingStatus = false;
    }
    if (!mounted) return;
    setState(() => _status = status);
    _statusTimer?.cancel();
    _statusTimer = Timer(
      status.isReady ? _readyStatusRefresh : _statusRefresh,
      _checkStatus,
    );
  }

  void _loadMoreIfNeeded() {
    if (!_scrollController.hasClients) return;
    final position = _scrollController.position;
    if (position.pixels >= position.maxScrollExtent - 200) {
      _loadOlderMessages();
    }
  }

  Future<void> _loadOlderMessages() async {
    if (_isLoadingMore || !_hasMore || _conversationId == null) return;
    final conversationId = _conversationId!;
    setState(() => _isLoadingMore = true);
    try {
      final older = await _chatBotProvider.getConversationMessages(
        conversationId,
        _chatBotList.isEmpty ? null : _chatBotList.last.id,
        _pageSize,
      );
      if (!mounted) return;
      if (conversationId == _conversationId) {
        setState(() {
          _chatBotList.addAll(older);
          _hasMore = older.length == _pageSize;
        });
      }
    } on ApiClientException catch (e) {
      if (!mounted) return;
      if (conversationId == _conversationId) {
        alertBox(context, "Error", e.message, mode: AlertBoxMode.ok);
        return;
      }
    } finally {
      if (mounted) setState(() => _isLoadingMore = false);
    }
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) _loadMoreIfNeeded();
    });
  }

  @override
  void dispose() {
    _statusTimer?.cancel();
    _chatBotMessageController.dispose();
    _scrollController.dispose();
    super.dispose();
  }

  void _scrollToBottom() {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!_scrollController.hasClients) return;
      _scrollController.animateTo(
        0,
        duration: const Duration(milliseconds: 250),
        curve: Curves.easeOut,
      );
    });
  }

  void _toggleConversations() {
    setState(() {
      _showConversations = !_showConversations;
    });
    if (_showConversations) _loadConversations();
  }

  Future<void> _loadConversations() async {
    try {
      var list = await _chatBotProvider.getConversations();
      if (!mounted) return;
      setState(() {
        _chatBotConversationList
          ..clear()
          ..addAll(list);
      });
    } on ApiClientException catch (e) {
      if (!mounted) return;
      alertBox(context, "Error", e.message, mode: AlertBoxMode.ok);
    }
  }

  void _openConversation(Conversation conversation) {
    if (_isSending) return;
    if (conversation.id == _conversationId) {
      setState(() => _showConversations = false);
      return;
    }
    setState(() {
      _showConversations = false;
      _conversationId = conversation.id;
      _chatBotList.clear();
      _hasMore = true;
    });
    _loadOlderMessages();
  }

  void _newConversation() {
    if (_isSending) return;
    setState(() {
      _chatBotList.clear();
      _conversationId = null;
      _hasMore = false;
    });
  }

  Future<void> _send() async {
    final text = _chatBotMessageController.text.trim();
    if (text.isEmpty || !_canSend) return;

    final userMessage = ChatBotMessage(
      id: 0,
      conversationId: _conversationId ?? 0,
      isFromBot: false,
      content: text,
    );
    final typingMessage = ChatBotMessage(
      id: 0,
      conversationId: _conversationId ?? 0,
      isFromBot: true,
      content: "Typing...",
    );
    setState(() {
      _isSending = true;
      _chatBotList.insert(0, userMessage);
      _chatBotList.insert(0, typingMessage);
    });
    _chatBotMessageController.clear();
    _scrollToBottom();

    try {
      final reply = await _chatBotProvider.sendMessage(
        ChatBotMessageInsertRequest(
          content: text,
          conversationId: _conversationId,
        ),
      );
      if (!mounted) return;
      setState(() {
        _conversationId ??= reply.conversationId;
        _chatBotList.remove(typingMessage);
        _chatBotList.insert(0, reply);
      });
      _scrollToBottom();
    } on ApiClientException catch (e) {
      if (!mounted) return;
      setState(() {
        _chatBotList.remove(typingMessage);
        _chatBotList.remove(userMessage);
      });
      _chatBotMessageController.text = text;
      alertBox(context, "Error", e.message, mode: AlertBoxMode.ok);
      _checkStatus();
    } finally {
      if (mounted) {
        setState(() {
          _isSending = false;
        });
      }
    }
  }

  Widget _buildStatusBanner(BuildContext context) {
    final theme = Theme.of(context);
    final status = _status;
    final isMissing = status?.status == ChatBotStatus.modelMissing;
    return Container(
      margin: const EdgeInsets.fromLTRB(20, 0, 20, 10),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: theme.colorScheme.surfaceContainer,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: theme.colorScheme.primary),
      ),
      child: Row(
        spacing: 12,
        children: [
          if (isMissing)
            Icon(Icons.error_outline, color: theme.colorScheme.primary)
          else
            const SizedBox(
              width: 20,
              height: 20,
              child: CircularProgressIndicator(strokeWidth: 2),
            ),
          Expanded(
            child: Text(
              status?.message ?? "Checking whether the assistant is ready...",
              style: theme.textTheme.labelMedium,
            ),
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        surfaceTintColor: Theme.of(context).colorScheme.secondary,
        backgroundColor: Theme.of(context).colorScheme.secondary,
        automaticallyImplyActions: false,
        automaticallyImplyLeading: false,
        title: Column(
          children: [
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                IconButton(
                  onPressed: _toggleConversations,
                  icon: Icon(
                    Icons.timelapse,
                    color: Theme.of(context).primaryColor,
                    size: 40,
                  ),
                ),
                IconButton(
                  onPressed: _isSending ? null : _newConversation,
                  icon: Icon(
                    Icons.add_comment_sharp,
                    color: Theme.of(context).primaryColor,
                    size: 40,
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
      body: Stack(
        children: [
          Divider(color: Theme.of(context).primaryColor),
          Column(
            children: [
              Expanded(
                child: ListView.separated(
                  controller: _scrollController,
                  padding: const EdgeInsets.symmetric(vertical: 10),
                  itemCount: _chatBotList.length + (_isLoadingMore ? 1 : 0),
                  reverse: true,
                  separatorBuilder: (_, _) => const SizedBox(height: 30),
                  itemBuilder: (context, index) {
                    if (index == _chatBotList.length) {
                      return const Padding(
                        padding: EdgeInsets.all(10),
                        child: Center(child: CircularProgressIndicator()),
                      );
                    }
                    final chat = _chatBotList[index];
                    final isFromBot = chat.isFromBot == true;
                    return ChatCard(
                      alignment: isFromBot
                          ? MainAxisAlignment.start
                          : MainAxisAlignment.end,
                      content: chat.content ?? "",
                      chatColor: isFromBot
                          ? Theme.of(context).colorScheme.surfaceContainer
                          : Theme.of(context).colorScheme.primary,
                      textColor: isFromBot
                          ? Colors.white
                          : Theme.of(context).colorScheme.secondary,
                    );
                  },
                ),
              ),
              if (!_isReady) _buildStatusBanner(context),
              Padding(
                padding: const EdgeInsets.only(
                  bottom: 100,
                  left: 20,
                  right: 20,
                ),
                child: CustomTextField(
                  controller: _chatBotMessageController,
                  maxLines: 5,
                  maxLength: FieldLimits.chatMessageMax,
                  suffixIcon: IconButton(
                    onPressed: _canSend ? _send : null,
                    icon: Icon(
                      Icons.arrow_circle_right,
                      size: 40,
                      color: _canSend
                          ? Theme.of(context).colorScheme.primary
                          : Colors.grey,
                    ),
                  ),
                ),
              ),
            ],
          ),
          _showConversations
              ? Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 15.0),
                  child: Container(
                    width: 300,
                    height: 300,
                    decoration: BoxDecoration(
                      color: Theme.of(context).colorScheme.surfaceContainer,
                      border: BoxBorder.all(
                        color: Theme.of(context).colorScheme.primary,
                      ),
                      borderRadius: BorderRadius.circular(8),
                    ),
                    child: ListView.separated(
                      padding: EdgeInsets.zero,
                      itemCount: _chatBotConversationList.length,
                      separatorBuilder: (_, _) => Divider(
                        height: 1,
                        color: Theme.of(context).colorScheme.primary,
                      ),
                      itemBuilder: (context, index) {
                        final conversation = _chatBotConversationList[index];
                        return InkWell(
                          onTap: _isSending
                              ? null
                              : () => _openConversation(conversation),
                          child: Padding(
                            padding: const EdgeInsets.all(10.0),
                            child: Row(
                              children: [
                                Expanded(
                                  child: Text(
                                    conversation.title ?? "Untitled",
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: Theme.of(
                                      context,
                                    ).textTheme.labelSmall,
                                  ),
                                ),
                              ],
                            ),
                          ),
                        );
                      },
                    ),
                  ),
                )
              : SizedBox(),
        ],
      ),
    );
  }
}

class ChatCard extends StatelessWidget {
  final MainAxisAlignment alignment;
  final String content;
  final Color chatColor;
  final Color? textColor;
  const ChatCard({
    super.key,
    required this.alignment,
    required this.content,
    required this.chatColor,
    this.textColor,
  });

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisAlignment: alignment,
      children: [
        Padding(
          padding: const EdgeInsets.all(10.0),
          child: Container(
            padding: const EdgeInsets.all(10),
            constraints: const BoxConstraints(maxWidth: 320),
            decoration: BoxDecoration(
              color: chatColor,
              borderRadius: BorderRadius.circular(8),
            ),
            child: Text(
              content,
              style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                color: textColor ?? Theme.of(context).colorScheme.secondary,
              ),
            ),
          ),
        ),
      ],
    );
  }
}
