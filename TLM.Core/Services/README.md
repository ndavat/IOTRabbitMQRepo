# RabbitMQ Publisher Service

## Overview

The RabbitMQ Publisher Service provides a robust, high-performance messaging solution for publishing normalized telemetry messages to RabbitMQ. It includes features like connection pooling, automatic retry with exponential backoff, and health monitoring.

## Features

- **Connection Pooling**: Efficient connection management with configurable pool size
- **Retry Logic**: Automatic retry with exponential backoff using Polly
- **Health Checks**: Built-in health monitoring for RabbitMQ connections
- **Batch Publishing**: Support for publishing multiple messages efficiently
- **Flexible Configuration**: Extensive configuration options via `RabbitOptions`
- **Dependency Injection**: Full integration with .NET dependency injection

## Components

### 1. IRabbitPublisher Interface
The main interface for publishing messages to RabbitMQ.

```csharp
public interface IRabbitPublisher
{
    Task PublishAsync(NormalizedMessage message, CancellationToken cancellationToken = default);
    Task PublishAsync(NormalizedMessage message, string routingKey, CancellationToken cancellationToken = default);
    Task PublishBatchAsync(IEnumerable<NormalizedMessage> messages, CancellationToken cancellationToken = default);
    Task<bool> IsHealthyAsync();
}
```

### 2. RabbitPublisher
Basic implementation with a single persistent connection and channel.

### 3. RabbitPublisherWithPool
Advanced implementation using connection pooling for better performance in high-throughput scenarios.

### 4. RabbitConnectionPool
Manages a pool of RabbitMQ connections for improved performance and reliability.

## Configuration

### RabbitOptions
Configure the RabbitMQ publisher through the `RabbitOptions` class:

```json
{
  "RabbitMQ": {
    "ConnectionString": "amqp://guest:guest@localhost:5672/",
    "ExchangeName": "telemetry.exchange",
    "ExchangeType": "topic",
    "RoutingKey": "telemetry.normalized",
    "QueueName": "telemetry.queue",
    "DurableExchange": true,
    "DurableQueue": true,
    "MaxRetryAttempts": 3,
    "InitialRetryDelayMs": 1000,
    "MaxRetryDelayMs": 30000,
    "PersistentMessages": true
  }
}
```

## Usage

### Registration in Dependency Injection

#### Basic Registration
```csharp
services.AddRabbitPublisher();
```

#### With Configuration
```csharp
services.AddRabbitPublisher(Configuration.GetSection("RabbitMQ"));
```

#### With Custom Options
```csharp
services.AddRabbitPublisher(options =>
{
    options.ConnectionString = "amqp://guest:guest@localhost:5672/";
    options.ExchangeName = "my-exchange";
    options.MaxRetryAttempts = 5;
});
```

#### With Connection Pool (Default)
```csharp
services.AddRabbitPublisher(Configuration.GetSection("RabbitMQ"), useConnectionPool: true);
```

#### Complete Registration with Health Checks
```csharp
services.AddRabbitPublisher(Configuration, "RabbitMQ");
services.AddHealthChecks();
```

### Publishing Messages

```csharp
public class MyService
{
    private readonly IRabbitPublisher _publisher;

    public MyService(IRabbitPublisher publisher)
    {
        _publisher = publisher;
    }

    public async Task PublishTelemetryAsync()
    {
        var message = new NormalizedMessage
        {
            MessageId = Guid.NewGuid().ToString(),
            DeviceId = "sensor-001",
            DeviceType = "temperature",
            Timestamp = DateTime.UtcNow,
            ReceivedTimestamp = DateTime.UtcNow,
            Telemetry = new Dictionary<string, object>
            {
                ["temperature"] = 25.5,
                ["humidity"] = 60
            }
        };

        await _publisher.PublishAsync(message);
    }

    public async Task PublishWithCustomRoutingKeyAsync()
    {
        var message = new NormalizedMessage { /* ... */ };
        await _publisher.PublishAsync(message, "telemetry.critical");
    }

    public async Task PublishBatchAsync()
    {
        var messages = new List<NormalizedMessage> { /* ... */ };
        await _publisher.PublishBatchAsync(messages);
    }
}
```

### Health Monitoring

```csharp
public class HealthController : ControllerBase
{
    private readonly IRabbitPublisher _publisher;

    public HealthController(IRabbitPublisher publisher)
    {
        _publisher = publisher;
    }

    [HttpGet("health/rabbitmq")]
    public async Task<IActionResult> CheckRabbitMQHealth()
    {
        var isHealthy = await _publisher.IsHealthyAsync();
        return isHealthy ? Ok("Healthy") : StatusCode(503, "Unhealthy");
    }
}
```

## Retry Policy

The service implements automatic retry with exponential backoff for the following exceptions:
- `BrokerUnreachableException`
- `AlreadyClosedException`
- `OperationInterruptedException`
- `TimeoutException`
- `InvalidOperationException` (for pooled connections)

Retry behavior:
- **Max Attempts**: Configurable (default: 3)
- **Initial Delay**: Configurable (default: 1000ms)
- **Max Delay**: Configurable (default: 30000ms)
- **Backoff**: Exponential (delay * 2^attempt)

## Message Properties

Published messages include the following RabbitMQ properties:
- **ContentType**: `application/json`
- **ContentEncoding**: `utf-8`
- **MessageId**: From NormalizedMessage
- **Timestamp**: Current UTC timestamp
- **Headers**: Device ID, Device Type, Original Format, Schema Version
- **CorrelationId**: If provided
- **Priority**: If configured
- **Expiration**: TTL if configured
- **Persistent**: Based on configuration

## Performance Considerations

### Single Connection vs Connection Pool
- **RabbitPublisher**: Uses a single connection and channel. Suitable for low to moderate throughput.
- **RabbitPublisherWithPool**: Uses connection pooling (default 5 connections). Recommended for high throughput scenarios.

### Batch Publishing
When using `PublishBatchAsync` with the pooled publisher, messages are published in parallel using multiple connections from the pool, significantly improving throughput.

## Error Handling

The service handles errors gracefully:
1. **Retry Logic**: Automatic retry with exponential backoff
2. **Connection Recovery**: Automatic recovery for network issues
3. **Resource Cleanup**: Proper disposal of connections and channels
4. **Health Monitoring**: Built-in health checks for proactive monitoring

## Best Practices

1. **Use Connection Pooling**: For production workloads, use the pooled publisher
2. **Configure Retry**: Adjust retry settings based on your requirements
3. **Monitor Health**: Implement health checks in your application
4. **Persistent Messages**: Enable for critical messages that must not be lost
5. **Batch Processing**: Use batch publishing for bulk operations
6. **Resource Cleanup**: Ensure proper disposal using dependency injection lifecycle

## Dependencies

- **RabbitMQ.Client**: v6.8.1
- **Polly**: v8.2.0
- **Microsoft.Extensions.Options**: v8.0.0
- **Microsoft.Extensions.DependencyInjection**: v8.0.0
- **Microsoft.Extensions.Diagnostics.HealthChecks**: v8.0.0

## Example Configuration for Different Scenarios

### High Throughput Configuration
```json
{
  "RabbitMQ": {
    "ConnectionString": "amqp://user:pass@rabbitmq-cluster:5672/",
    "MaxRetryAttempts": 5,
    "InitialRetryDelayMs": 500,
    "MaxRetryDelayMs": 60000,
    "HeartbeatSeconds": 30,
    "NetworkRecoveryIntervalSeconds": 5,
    "PersistentMessages": false
  }
}
```

### Reliable Delivery Configuration
```json
{
  "RabbitMQ": {
    "ConnectionString": "amqp://user:pass@rabbitmq-cluster:5672/",
    "DurableExchange": true,
    "DurableQueue": true,
    "PersistentMessages": true,
    "MaxRetryAttempts": 10,
    "InitialRetryDelayMs": 2000,
    "MaxRetryDelayMs": 120000
  }
}
```

### Development Configuration
```json
{
  "RabbitMQ": {
    "ConnectionString": "amqp://guest:guest@localhost:5672/",
    "AutoDeleteExchange": true,
    "AutoDeleteQueue": true,
    "PersistentMessages": false,
    "MaxRetryAttempts": 2
  }
}
```
