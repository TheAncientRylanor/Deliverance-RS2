import 'package:deliverance_desktop/models/scout_command.dart';
import 'package:deliverance_desktop/providers/auth_provider.dart';
import 'package:deliverance_desktop/utils/api_constants.dart';
import 'package:jwt_decoder/jwt_decoder.dart';
import 'package:signalr_netcore/signalr_client.dart';

class DeviceHubClient {
  static const _hubPath = "hubs/device";
  static const _joinMethod = "JoinDeviceHub";
  static const _commandEvent = "CommandExecuted";
  static const _scoutConnectionEvent = "ScoutConnectionChanged";
  final int deviceId;

  final void Function(ScoutCommand command) onStatusChanged;
  final void Function(bool isConnected)? onScoutConnectionChanged;
  DeviceHubClient({
    required this.deviceId,
    required this.onStatusChanged,
    this.onScoutConnectionChanged,
  });

  HubConnection? _connection;

  Future<void> start() async {
    await stop();
    final connection = HubConnectionBuilder()
        .withUrl(
          "${ApiConstants.baseUrl}$_hubPath",
          options: HttpConnectionOptions(accessTokenFactory: _accessToken),
        )
        .withAutomaticReconnect()
        .build();

    connection.on(_commandEvent, (arguments) {
      final data = arguments?.firstOrNull;
      if (data is Map) {
        _handle(ScoutCommand.fromJson(Map<String, dynamic>.from(data)));
      }
    });

    connection.on(_scoutConnectionEvent, (arguments) {
      final data = arguments?.firstOrNull;
      if (data is Map && data['isConnected'] is bool) {
        onScoutConnectionChanged?.call(data['isConnected'] as bool);
      }
    });

    connection.onreconnected(({connectionId}) async {
      try {
        await _join();
      } catch (_) {}
    });
    _connection = connection;
    await connection.start();
    await _join();
  }

  Future<void> stop() async {
    final connection = _connection;
    _connection = null;
    await connection?.stop();
  }

  void _handle(ScoutCommand command) {
    onStatusChanged(command);
  }

  Future<void> _join() async {
    await _connection?.invoke(_joinMethod, args: [deviceId]);
  }

  static Future<String> _accessToken() async {
    final token = AuthProvider.accesstoken;
    if (token == null || JwtDecoder.isExpired(token)) {
      await AuthProvider.instance.refreshToken();
    }
    return AuthProvider.accesstoken ?? "";
  }
}
