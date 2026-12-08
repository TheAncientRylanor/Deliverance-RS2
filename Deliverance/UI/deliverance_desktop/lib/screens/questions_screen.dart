import 'package:deliverance_desktop/models/occurrence.dart';
import 'package:deliverance_desktop/providers/occurrence_provider.dart';
import 'package:deliverance_desktop/utils/api_client_exception.dart';
import 'package:deliverance_desktop/utils/util_widgets.dart';
import 'package:deliverance_desktop/widgets/custom_buttons.dart';
import 'package:deliverance_desktop/widgets/custom_text_field.dart';
import 'package:deliverance_desktop/widgets/custom_toast.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

class QuestionsScreen extends StatefulWidget {
  const QuestionsScreen({super.key});

  @override
  State<QuestionsScreen> createState() => _QuestionsScreenState();
}

class _QuestionsScreenState extends State<QuestionsScreen> {
  static const _questionMaxLength = 200;

  late OccurrenceProvider _occurrenceProvider;
  List<Occurrence> _questions = [];
  bool _isLoading = true;
  int? _busyId;

  @override
  void initState() {
    super.initState();
    _occurrenceProvider = context.read<OccurrenceProvider>();
    _loadQuestions();
  }

  Future<void> _loadQuestions() async {
    try {
      _questions = await _occurrenceProvider.getAllIncludingRetired();
    } on ApiClientException catch (e) {
      if (!mounted) return;
      alertBoxMoveBack(context, "Error", e.message, onRetry: _loadQuestions);
    } finally {
      if (mounted) setState(() => _isLoading = false);
    }
  }

  Future<void> _addQuestion() async {
    final text = await _questionDialog(title: "Add question");
    if (text == null) return;
    await _run(null, () async {
      await _occurrenceProvider.insert({'question': text});
      return "Question added.";
    });
  }

  Future<void> _editQuestion(Occurrence question) async {
    final text = await _questionDialog(
      title: "Edit question",
      initialText: question.question ?? "",
    );
    if (text == null || text == question.question) return;
    await _run(question.id, () async {
      await _occurrenceProvider.update(question.id!, {
        'question': text,
        'isActive': question.isActive,
      });
      return "Question updated.";
    });
  }

  Future<void> _toggleRetired(Occurrence question) async {
    final retire = question.isActive;
    if (retire) {
      final confirmed = await alertBox(
        context,
        "Retire question",
        "Retired questions are no longer shown in new reports. "
            "Answers already given stay in the report history.",
        mode: AlertBoxMode.choice,
      );
      if (confirmed != true) return;
    }
    await _run(question.id, () async {
      await _occurrenceProvider.update(question.id!, {
        'question': question.question,
        'isActive': !retire,
      });
      return retire ? "Question retired." : "Question is active again.";
    });
  }

  Future<void> _deleteQuestion(Occurrence question) async {
    final confirmed = await alertBox(
      context,
      "Delete question",
      "Delete \"${question.question}\"? This can't be undone.",
      mode: AlertBoxMode.choice,
    );
    if (confirmed != true) return;
    await _run(question.id, () async {
      await _occurrenceProvider.remove(question.id!);
      return "Question deleted.";
    });
  }

  Future<void> _run(int? id, Future<String> Function() action) async {
    setState(() => _busyId = id ?? -1);
    try {
      final message = await action();
      if (!mounted) return;
      showCustomToast(context, message, type: ToastType.success);
      await _loadQuestions();
    } on ApiClientException catch (e) {
      if (mounted) alertBox(context, "Error", e.message);
    } finally {
      if (mounted) setState(() => _busyId = null);
    }
  }

  Future<String?> _questionDialog({
    required String title,
    String initialText = "",
  }) {
    final controller = TextEditingController(text: initialText);
    final formKey = GlobalKey<FormState>();
    return showDialog<String>(
      context: context,
      builder: (dialogContext) {
        final theme = Theme.of(dialogContext);
        return AlertDialog(
          backgroundColor: theme.colorScheme.surface,
          title: Center(child: Text(title)),
          content: SizedBox(
            width: 500,
            child: Form(
              key: formKey,
              child: CustomTextField(
                controller: controller,
                labelText: "Question",
                maxLines: 3,
                maxLength: _questionMaxLength,
                validator: (value) => (value as String?)?.trim().isEmpty ?? true
                    ? "Question is required"
                    : null,
              ),
            ),
          ),
          actions: [
            Row(
              spacing: 12,
              children: [
                Expanded(
                  child: SecondaryButton(
                    onPressed: () => Navigator.pop(dialogContext),
                    label: "Cancel",
                  ),
                ),
                Expanded(
                  child: PrimaryButton(
                    onPressed: () {
                      if (!formKey.currentState!.validate()) return;
                      Navigator.pop(dialogContext, controller.text.trim());
                    },
                    label: "Save",
                  ),
                ),
              ],
            ),
          ],
        );
      },
    ).whenComplete(controller.dispose);
  }

  @override
  Widget build(BuildContext context) {
    if (_isLoading) return globalLoadingSpinner();
    final theme = Theme.of(context);
    return SingleChildScrollView(
      child: Center(
        child: FractionallySizedBox(
          widthFactor: 0.8,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            spacing: 16,
            children: [
              const SizedBox(height: 40),
              Row(
                children: [
                  Expanded(
                    child: Text(
                      "Questions users answer when they send a report. "
                      "A question that already has answers can't be deleted "
                      "or reworded, but it can be retired.",
                      style: theme.textTheme.labelMedium,
                    ),
                  ),
                  const SizedBox(width: 20),
                  SecondaryButton(
                    onPressed: _busyId == null ? _addQuestion : null,
                    isLoading: _busyId == -1,
                    label: "Add question",
                    icon: const Icon(Icons.add, size: 25),
                    width: 220,
                  ),
                ],
              ),
              if (_questions.isEmpty)
                Text("No questions yet.", style: theme.textTheme.labelMedium),
              for (final question in _questions)
                _buildQuestionRow(theme, question),
              const SizedBox(height: 40),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildQuestionRow(ThemeData theme, Occurrence question) {
    final isBusy = _busyId == question.id;
    final isDisabled = _busyId != null;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
      decoration: BoxDecoration(
        color: theme.colorScheme.surfaceContainer,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(
          color: question.isActive
              ? theme.colorScheme.primary
              : theme.colorScheme.outline,
        ),
      ),
      child: Row(
        spacing: 12,
        children: [
          Expanded(
            child: Text(
              question.question ?? "-",
              style: theme.textTheme.bodyLarge?.copyWith(
                color: question.isActive ? null : theme.colorScheme.outline,
              ),
            ),
          ),
          Tooltip(
            message: question.isActive ? "Retire" : "Make active again",
            child: question.isActive
                ? PrimaryButton(
                    onPressed: isDisabled
                        ? null
                        : () => _toggleRetired(question),
                    label: "Active",
                    width: 130,
                    height: 40,
                  )
                : SecondaryButton(
                    onPressed: isDisabled
                        ? null
                        : () => _toggleRetired(question),
                    label: "Retired",
                    width: 130,
                    height: 40,
                  ),
          ),
          if (isBusy)
            SizedBox(
              width: 24,
              height: 24,
              child: CircularProgressIndicator(
                strokeWidth: 2,
                color: theme.colorScheme.primary,
              ),
            )
          else ...[
            IconButton(
              tooltip: "Edit",
              color: theme.colorScheme.primary,
              onPressed: isDisabled ? null : () => _editQuestion(question),
              icon: const Icon(Icons.edit),
            ),
            IconButton(
              tooltip: question.isActive ? "Retire" : "Make active again",
              color: theme.colorScheme.primary,
              onPressed: isDisabled ? null : () => _toggleRetired(question),
              icon: Icon(
                question.isActive ? Icons.archive_outlined : Icons.unarchive,
              ),
            ),
            IconButton(
              tooltip: "Delete",
              color: theme.colorScheme.primary,
              onPressed: isDisabled ? null : () => _deleteQuestion(question),
              icon: const Icon(Icons.delete),
            ),
          ],
        ],
      ),
    );
  }
}
