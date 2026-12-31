using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DigitalWallet.API.HealthChecks;

public sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly string _host;
    private readonly int _port;

    public RabbitMqHealthCheck(IConfiguration configuration)
    {
        _host = configuration["RabbitMq:Host"] ?? "localhost";
        _port = int.TryParse(configuration["RabbitMq:Port"], out var port) ? port : 5672;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var tcpClient = new TcpClient();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));

            await tcpClient.ConnectAsync(_host, _port, timeoutCts.Token);

            return HealthCheckResult.Healthy($"RabbitMQ erişilebilir ({_host}:{_port}).");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                $"RabbitMQ bağlantısı kurulamadı ({_host}:{_port}).",
                ex);
        }
    }
}