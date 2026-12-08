import 'package:deliverance_mobile/providers/auth_provider.dart';
import 'package:deliverance_mobile/utils/api_client_exception.dart';
import 'package:deliverance_mobile/utils/form_validators.dart';
import 'package:deliverance_mobile/utils/server_field_errors.dart';
import 'package:deliverance_mobile/utils/util_widgets.dart';
import 'package:deliverance_mobile/widgets/custom_buttons.dart';
import 'package:deliverance_mobile/widgets/custom_text_field.dart';
import 'package:deliverance_mobile/widgets/custom_toast.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

class ForgotPasswordScreen extends StatefulWidget {
  const ForgotPasswordScreen({super.key});

  @override
  State<ForgotPasswordScreen> createState() => _ForgotPasswordScreenState();
}

class _ForgotPasswordScreenState extends State<ForgotPasswordScreen> {
  final _emailFormKey = GlobalKey<FormState>();
  final _resetFormKey = GlobalKey<FormState>();
  final _serverErrors = ServerFieldErrors();
  final _emailController = TextEditingController();
  final _codeController = TextEditingController();
  final _passwordController = TextEditingController();
  final _confirmController = TextEditingController();
  late final AuthProvider _authProvider;
  bool _codeSent = false;
  bool _isBusy = false;
  bool _hidePassword = true;

  @override
  void initState() {
    super.initState();
    _authProvider = context.read<AuthProvider>();
  }

  @override
  void dispose() {
    _emailController.dispose();
    _codeController.dispose();
    _passwordController.dispose();
    _confirmController.dispose();
    super.dispose();
  }

  Future<void> _sendCode({bool isResend = false}) async {
    _serverErrors.clear();
    if (!isResend && !_emailFormKey.currentState!.validate()) return;
    setState(() => _isBusy = true);
    try {
      await _authProvider.requestPasswordReset(_emailController.text.trim());
      if (!mounted) return;
      setState(() => _codeSent = true);
      if (isResend) {
        showCustomToast(
          context,
          "If the email belongs to an account, a new code is on its way. "
          "A new code can be sent once a minute.",
        );
      }
    } on ApiClientException catch (e) {
      if (!mounted) return;
      if (!_serverErrors.show(e, _emailFormKey)) {
        alertBox(context, "Error", e.message);
      }
    } finally {
      if (mounted) setState(() => _isBusy = false);
    }
  }

  Future<void> _resetPassword() async {
    _serverErrors.clear();
    if (!_resetFormKey.currentState!.validate()) return;
    setState(() => _isBusy = true);
    try {
      await _authProvider.resetPassword(
        _emailController.text.trim(),
        _codeController.text.trim(),
        _passwordController.text,
      );
      if (!mounted) return;
      showCustomToast(
        context,
        "Password changed. Sign in with your new password.",
        type: ToastType.success,
      );
      Navigator.pop(context);
    } on ApiClientException catch (e) {
      if (!mounted) return;
      if (!_serverErrors.show(e, _resetFormKey)) {
        alertBox(context, "Error", e.message);
      }
    } finally {
      if (mounted) setState(() => _isBusy = false);
    }
  }

  void _changeEmail() {
    _serverErrors.clear();
    _codeController.clear();
    _passwordController.clear();
    _confirmController.clear();
    setState(() => _codeSent = false);
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Scaffold(
      appBar: AppBar(
        title: const Text("Reset password"),
        centerTitle: true,
        titleTextStyle: theme.textTheme.displayLarge,
        backgroundColor: theme.colorScheme.surface,
        surfaceTintColor: theme.colorScheme.surface,
        shadowColor: Colors.transparent,
      ),
      body: Center(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(20),
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 400),
            child: _codeSent ? _buildResetForm(theme) : _buildEmailForm(theme),
          ),
        ),
      ),
    );
  }

  Widget _buildEmailForm(ThemeData theme) {
    return Form(
      key: _emailFormKey,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: 28,
        children: [
          Text(
            "Enter the email address of your account. "
            "We'll send you a 6-digit code to confirm the account is yours.",
            textAlign: TextAlign.center,
            style: theme.textTheme.labelMedium,
          ),
          CustomTextField(
            labelText: "Email",
            controller: _emailController,
            keyboardType: TextInputType.emailAddress,
            validator: _serverErrors.wrap('Email', email()),
          ),
          Center(
            child: PrimaryButton(
              onPressed: _isBusy ? null : _sendCode,
              label: "Send code",
              isLoading: _isBusy,
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildResetForm(ThemeData theme) {
    return Form(
      key: _resetFormKey,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: 28,
        children: [
          Text(
            "If ${_emailController.text.trim()} belongs to an account, "
            "we sent a code to it. The code is valid for 15 minutes.",
            textAlign: TextAlign.center,
            style: theme.textTheme.labelMedium,
          ),
          CustomTextField(
            labelText: "Code",
            controller: _codeController,
            keyboardType: TextInputType.number,
            maxLength: 6,
            validator: _serverErrors.wrapUntilChanged('Code', (value) {
              final text = (value as String?)?.trim() ?? '';
              if (text.isEmpty) return 'Code is required';
              return RegExp(r'^\d{6}$').hasMatch(text)
                  ? null
                  : 'The code has 6 digits';
            }),
          ),
          CustomTextField(
            labelText: "New password",
            controller: _passwordController,
            obscureText: _hidePassword,
            validator: _serverErrors.wrapUntilChanged(
              'NewPassword',
              password('New password'),
            ),
            suffixIcon: IconButton(
              onPressed: () => setState(() => _hidePassword = !_hidePassword),
              icon: Icon(
                _hidePassword ? Icons.visibility_off : Icons.visibility_rounded,
                color: theme.colorScheme.primary,
              ),
            ),
          ),
          CustomTextField(
            labelText: "Confirm new password",
            controller: _confirmController,
            obscureText: _hidePassword,
            validator: sameAs(
              () => _passwordController.text,
              "Passwords don't match",
            ),
          ),
          Center(
            child: PrimaryButton(
              onPressed: _isBusy ? null : _resetPassword,
              label: "Set password",
              isLoading: _isBusy,
            ),
          ),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              TextButton(
                onPressed: _isBusy ? null : _changeEmail,
                child: const Text("Change email"),
              ),
              TextButton(
                onPressed: _isBusy ? null : () => _sendCode(isResend: true),
                child: const Text("Send a new code"),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
