using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using TLM.Core.Models;

namespace TLM.Core.Services
{
    /// <summary>
    /// Implementation of IRabbitPublisher for publishing messages to RabbitMQ
    /// </summary>
    public class RabbitPublisher : IRabbitPublisher, IDisposable
    {
        private readonly RabbitOptions _options;
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly SemaphoreSlim _channelSemaphore = new(1, 1);
        private readonly AsyncRetryPolicy _retryPolicy;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the RabbitPublisher class
        /// </summary>
        /// <param name="options">RabbitMQ configuration options</param>
        public RabbitPublisher(IOptions<RabbitOptions> options)
        {
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
            
            // Create connection factory
            var factory = CreateConnectionFactory();
            
            // Create persistent connection
            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            
            // Setup exchange and queue
            SetupTopology();
            
            // Configure retry policy with exponential backoff
            _retryPolicy = CreateRetryPolicy();
        }

        /// <summary>
        /// Creates the RabbitMQ connection factory with configured options
        /// </summary>
        private ConnectionFactory CreateConnectionFactory()
        {
            var factory = new ConnectionFactory
            {
                Uri = new Uri(_options.ConnectionString),
                AutomaticRecoveryEnabled = _options.AutomaticRecoveryEnabled,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(_options.NetworkRecoveryIntervalSeconds),
                RequestedHeartbeat = TimeSpan.FromSeconds(_options.HeartbeatSeconds),
                RequestedConnectionTimeout = TimeSpan.FromSeconds(_options.ConnectionTimeoutSeconds),
                DispatchConsumersAsync = true
            };

            return factory;
        }

        /// <summary>
        /// Sets up the RabbitMQ topology (exchange and queue)
        /// </summary>
        private void SetupTopology()
        {
            // Declare exchange
            _channel.ExchangeDeclare(
                exchange: _options.ExchangeName,
                type: _options.ExchangeType,
                durable: _options.DurableExchange,
                autoDelete: _options.AutoDeleteExchange,
                arguments: null);

            // Declare queue
            _channel.QueueDeclare(
                queue: _options.QueueName,
                durable: _options.DurableQueue,
                exclusive: _options.ExclusiveQueue,
                autoDelete: _options.AutoDeleteQueue,
                arguments: null);

            // Bind queue to exchange
            _channel.QueueBind(
                queue: _options.QueueName,
                exchange: _options.ExchangeName,
                routingKey: _options.RoutingKey);

            // Set QoS
            _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);
        }

        /// <summary>
        /// Creates the Polly retry policy with exponential backoff
        /// </summary>
        private AsyncRetryPolicy CreateRetryPolicy()
        {
            return Policy
                .Handle<BrokerUnreachableException>()
                .Or<AlreadyClosedException>()
                .Or<OperationInterruptedException>()
                .Or<TimeoutException>()
                .WaitAndRetryAsync(
                    retryCount: _options.MaxRetryAttempts,
                    sleepDurationProvider: retryAttempt =>
                    {
                        var delay = Math.Min(
                            _options.InitialRetryDelayMs * Math.Pow(2, retryAttempt - 1),
                            _options.MaxRetryDelayMs);
                        return TimeSpan.FromMilliseconds(delay);
                    },
                    onRetry: (exception, timeSpan, retryCount, context) =>
                    {
                        var message = context.ContainsKey("message") ? context["message"] : "unknown";
                        Console.WriteLine($"Retry {retryCount} after {timeSpan}ms for message {message}: {exception.Message}");
                    });
        }

        /// <inheritdoc/>
        public async Task PublishAsync(NormalizedMessage message, CancellationToken cancellationToken = default)
        {
            await PublishAsync(message, _options.RoutingKey, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task PublishAsync(NormalizedMessage message, string routingKey, CancellationToken cancellationToken = default)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            if (string.IsNullOrEmpty(routingKey))
                routingKey = _options.RoutingKey;

            var context = new Context { ["message"] = message.MessageId };

            await _retryPolicy.ExecuteAsync(async (ctx, ct) =>
            {
                await PublishMessageInternalAsync(message, routingKey, ct);
            }, context, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task PublishBatchAsync(IEnumerable<NormalizedMessage> messages, CancellationToken cancellationToken = default)
        {
            if (messages == null)
                throw new ArgumentNullException(nameof(messages));

            var tasks = new List<Task>();
            
            foreach (var message in messages)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                tasks.Add(PublishAsync(message, cancellationToken));
            }

            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// Internal method to publish a message to RabbitMQ
        /// </summary>
        private async Task PublishMessageInternalAsync(NormalizedMessage message, string routingKey, CancellationToken cancellationToken)
        {
            await _channelSemaphore.WaitAsync(cancellationToken);
            
            try
            {
                // Serialize message to JSON
                var json = JsonSerializer.Serialize(message, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = false
                });
                
                var body = Encoding.UTF8.GetBytes(json);

                // Create basic properties
                var properties = _channel.CreateBasicProperties();
                properties.ContentType = "application/json";
                properties.ContentEncoding = "utf-8";
                properties.Persistent = _options.PersistentMessages;
                properties.MessageId = message.MessageId;
                properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                properties.Headers = new Dictionary<string, object>
                {
                    ["deviceId"] = message.DeviceId,
                    ["deviceType"] = message.DeviceType,
                    ["originalFormat"] = message.OriginalFormat,
                    ["schemaVersion"] = message.SchemaVersion
                };

                // Set correlation ID if available
                if (!string.IsNullOrEmpty(message.CorrelationId))
                    properties.CorrelationId = message.CorrelationId;

                // Set priority if configured
                if (_options.MessagePriority.HasValue)
                    properties.Priority = _options.MessagePriority.Value;

                // Set TTL if configured
                if (_options.MessageTtlMs.HasValue)
                    properties.Expiration = _options.MessageTtlMs.Value.ToString();

                // Check if channel is still open
                if (!_channel.IsOpen)
                {
                    throw new InvalidOperationException("RabbitMQ channel is closed");
                }

                // Publish message
                await Task.Run(() =>
                {
                    _channel.BasicPublish(
                        exchange: _options.ExchangeName,
                        routingKey: routingKey,
                        mandatory: false,
                        basicProperties: properties,
                        body: body);
                }, cancellationToken);
            }
            finally
            {
                _channelSemaphore.Release();
            }
        }

        /// <inheritdoc/>
        public async Task<bool> IsHealthyAsync()
        {
            try
            {
                await _channelSemaphore.WaitAsync();
                
                return _connection?.IsOpen == true && _channel?.IsOpen == true;
            }
            catch
            {
                return false;
            }
            finally
            {
                _channelSemaphore.Release();
            }
        }

        /// <summary>
        /// Disposes the RabbitMQ connection and channel
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Disposes the RabbitMQ resources
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
                try
                {
                    _channelSemaphore?.Wait(TimeSpan.FromSeconds(5));
                    
                    _channel?.Close();
                    _channel?.Dispose();
                    
                    _connection?.Close();
                    _connection?.Dispose();
                    
                    _channelSemaphore?.Dispose();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during RabbitPublisher disposal: {ex.Message}");
                }
            }

            _disposed = true;
        }
    }
}
