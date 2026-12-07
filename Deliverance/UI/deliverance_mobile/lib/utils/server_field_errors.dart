import 'package:flutter/widgets.dart';
import 'package:deliverance_mobile/utils/api_client_exception.dart';
import 'package:deliverance_mobile/utils/form_validators.dart';

class ServerFieldErrors {
  Map<String, String> _errors = {};
  final Map<String, Object?> _shownValues = {};

  FieldValidator wrap(String field, [FieldValidator? local]) =>
      (value) => local?.call(value) ?? _errors[field.toLowerCase()];

  FieldValidator wrapUntilChanged(String field, [FieldValidator? local]) =>
      (value) {
        final localError = local?.call(value);
        if (localError != null) return localError;
        final key = field.toLowerCase();
        final message = _errors[key];
        if (message == null) return null;
        if (_shownValues.containsKey(key) && _shownValues[key] != value) {
          _errors.remove(key);
          _shownValues.remove(key);
          return null;
        }
        _shownValues[key] = value;
        return message;
      };

  String? errorFor(String field) {
    final key = field.toLowerCase();
    for (final entry in _errors.entries) {
      if (_matches(entry.key, key)) return entry.value;
    }
    return null;
  }

  void clearField(String field) {
    final key = field.toLowerCase();
    _errors.removeWhere((errorKey, _) => _matches(errorKey, key));
  }

  bool _matches(String errorKey, String field) =>
      errorKey == field ||
      errorKey.startsWith('$field[') ||
      errorKey.startsWith('$field.');

  void clear() {
    _errors = {};
    _shownValues.clear();
  }

  bool load(ApiClientException e) {
    if (e.fieldErrors.isEmpty) return false;
    _errors = {
      for (final entry in e.fieldErrors.entries)
        entry.key.toLowerCase(): entry.value,
    };
    _shownValues.clear();
    return true;
  }

  void set(String field, String message, GlobalKey<FormState> formKey) {
    _errors = {field.toLowerCase(): message};
    formKey.currentState?.validate();
  }

  bool show(ApiClientException e, GlobalKey<FormState> formKey) {
    if (e.fieldErrors.isEmpty) return false;
    _errors = {
      for (final entry in e.fieldErrors.entries)
        entry.key.toLowerCase(): entry.value,
    };
    formKey.currentState?.validate();
    return true;
  }
}
