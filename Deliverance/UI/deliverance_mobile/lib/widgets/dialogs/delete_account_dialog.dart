import 'package:deliverance_mobile/providers/auth_provider.dart';
import 'package:deliverance_mobile/utils/api_client_exception.dart';
import 'package:deliverance_mobile/utils/form_validators.dart';
import 'package:deliverance_mobile/utils/server_field_errors.dart';
import 'package:deliverance_mobile/widgets/custom_buttons.dart';
import 'package:deliverance_mobile/widgets/custom_text_field.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

Future<bool?> deleteAccountDialog(BuildContext context) {
  final formKey = GlobalKey<FormState>();
  final serverErrors = ServerFieldErrors();
  final passwordController = TextEditingController();
  final authProvider = context.read<AuthProvider>();
  bool hidePassword = true;
  bool isDeleting = false;
  String? errorMessage;

  return showDialog<bool>(
    context: context,
    barrierDismissible: false,
    builder: (dialogContext) {
      return StatefulBuilder(
        builder: (context, setDialogState) {
          Future<void> onDelete() async {
            serverErrors.clear();
            if (!formKey.currentState!.validate()) return;
            setDialogState(() {
              isDeleting = true;
              errorMessage = null;
            });
            try {
              await authProvider.deleteAccount(passwordController.text);
              if (dialogContext.mounted) Navigator.pop(dialogContext, true);
            } on ApiClientException catch (e) {
              final shownOnField = serverErrors.show(e, formKey);
              setDialogState(() {
                isDeleting = false;
                errorMessage = shownOnField ? null : e.message;
              });
            }
          }

          final theme = Theme.of(context);
          return AlertDialog(
            backgroundColor: theme.colorScheme.surface,
            titlePadding: const EdgeInsets.fromLTRB(24, 24, 24, 8),
            contentPadding: const EdgeInsets.fromLTRB(24, 0, 24, 24),
            title: const Center(child: Text("Delete account")),
            titleTextStyle: theme.textTheme.displayLarge?.copyWith(
              color: theme.colorScheme.onSurface,
            ),
            content: Padding(
              padding: const EdgeInsets.only(top: 10.0),
              child: Form(
                key: formKey,
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  spacing: 8,
                  children: [
                    Text(
                      "Your account will be closed and you won't be able to "
                      "sign in again. Reports you already sent stay with the "
                      "admins so they can finish handling them.\n\n"
                      "Enter your password to confirm.",
                      textAlign: TextAlign.center,
                      style: theme.textTheme.bodyMedium?.copyWith(
                        color: theme.colorScheme.onSurface,
                      ),
                    ),
                    CustomTextField(
                      labelText: "Password",
                      obscureText: hidePassword,
                      controller: passwordController,
                      validator: serverErrors.wrap(
                        'Password',
                        requiredField('Password'),
                      ),
                      suffixIcon: IconButton(
                        onPressed: () {
                          setDialogState(() => hidePassword = !hidePassword);
                        },
                        icon: Icon(
                          hidePassword
                              ? Icons.visibility
                              : Icons.visibility_off,
                        ),
                      ),
                    ),
                    if (errorMessage != null)
                      Text(
                        errorMessage!,
                        textAlign: TextAlign.center,
                        style: TextStyle(color: theme.colorScheme.error),
                      ),
                    const SizedBox(height: 20),
                    Row(
                      spacing: 8,
                      children: [
                        Expanded(
                          child: SecondaryButton(
                            onPressed: isDeleting
                                ? null
                                : () => Navigator.pop(dialogContext, false),
                            label: "Cancel",
                          ),
                        ),
                        Expanded(
                          child: PrimaryButton(
                            isLoading: isDeleting,
                            onPressed: onDelete,
                            label: "Delete",
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
          );
        },
      );
    },
  );
}
