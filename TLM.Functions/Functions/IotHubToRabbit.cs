using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using TLM.Core.Models;
using TLM.Core.Normalization;
using TLM.Core.Services;

namespace TLM.Functions.Functions;

public class IotHubToRabbit
{
    private readonly IMessageNormalizer _normalizer;
    private readonly IRabbitPublisher _publisher;
    private readonly ILogger<IotHubToRabbit> _log;

    public IotHubToRabbit(IMessageNormalizer normalizer,
                          IRabbitPublisher publisher,
                          ILogger<IotHubToRabbit> log)
    {
        _normalizer = normalizer;
        _publisher = publisher;
        _log = log;
    }

    [Function(nameof(IotHubToRabbit))]
    public async Task Run(
        [EventHubTrigger("%IotHubEventHubName%", Connection = "IotHubConnection", IsBatched = false)] byte[] body,
        FunctionContext context,
        CancellationToken ct)
    {
        try
        {
            // Cast to CompositeNormalizer to access the byte[] overload
            var compositeNormalizer = _normalizer as CompositeNormalizer;
            if (compositeNormalizer == null)
            {
                throw new InvalidOperationException("Expected CompositeNormalizer instance");
            }
            
            var normalized = await compositeNormalizer.NormalizeAsync(body);
            await _publisher.PublishAsync(normalized, ct);
            _log.LogInformation("Message {DeviceId} forwarded to RabbitMQ.", normalized.DeviceId);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Failed processing IoT Hub message");
            throw; // Let Functions retry policy handle
        }
    }
}
