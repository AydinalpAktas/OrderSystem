namespace OrderSystem.Messaging;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

public class RabbitMQConnection : IAsyncDisposable
{
    private readonly RabbitMQSettings _settings;
    private IConnection? _connection;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public RabbitMQConnection(IOptions<RabbitMQSettings> settings, ILogger<RabbitMQConnection> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct); // Wait for lock
        try
        {
            // If there is a connection don't create a new one
            if (_connection is { IsOpen: true }) return _connection;

            var factory = string.IsNullOrEmpty(_settings.Url)
            ? new ConnectionFactory
            {
                HostName = _settings.HostName,
                Port = _settings.Port,
                UserName = _settings.UserName,
                Password = _settings.Password
            }
            : new ConnectionFactory { Uri = new Uri(_settings.Url) };

            // Wait for RabbitMQ to accept connections try 10 times and leave after 10
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    _logger.LogInformation("RabbitMQ url configured: {HasUrl}; endpoint: {Endpoint}",
                        !string.IsNullOrEmpty(_settings.Url), factory.Endpoint);
                    _connection = await factory.CreateConnectionAsync(ct);
                    return _connection;
                }
                catch (Exception ex) when (attempt < 10)
                {
                    _logger.LogWarning(ex, "RabbitMQ not ready (attempt {Attempt}, retrying", attempt);
                    await Task.Delay(TimeSpan.FromSeconds(3), ct);
                }
            }
        }
        finally // Whatever happens lock is released
        {
            _lock.Release();
        }
    }

    public async Task<IChannel> CreateChannelAsync(CancellationToken ct = default)
    {
        var connection = await GetConnectionAsync(ct);
        return await connection.CreateChannelAsync(cancellationToken: ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.DisposeAsync();
    }
}
