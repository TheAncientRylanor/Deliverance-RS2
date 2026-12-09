using Deliverance.Services.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace Deliverance.Services.Messaging
{
    public sealed class RabbitMqConnectionProvider : IAsyncDisposable
    {
        private readonly RabbitMqSettings _settings;
        private readonly string _clientName;
        private readonly ILogger _logger;
        private readonly SemaphoreSlim _connectLock = new(1, 1);
        private IConnection? _connection;

        public RabbitMqConnectionProvider(RabbitMqSettings settings, string clientName, ILogger logger)
        {
            _settings = settings;
            _clientName = clientName;
            _logger = logger;
        }

        public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
        {
            if (_connection is not null)
            {
                return _connection;
            }
            await _connectLock.WaitAsync(cancellationToken);
            try
            {
                return _connection ??= await RabbitMqConnection.ConnectAsync(_settings, _clientName, _logger);
            }
            finally
            {
                _connectLock.Release();
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_connection is not null)
            {
                await _connection.DisposeAsync();
            }
            _connectLock.Dispose();
        }
    }
}
