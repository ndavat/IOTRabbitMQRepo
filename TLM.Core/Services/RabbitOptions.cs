namespace TLM.Core.Services
{
    /// <summary>
    /// Configuration options for RabbitMQ connection and publishing
    /// </summary>
    public class RabbitOptions
    {
        /// <summary>
        /// RabbitMQ connection string
        /// </summary>
        public string ConnectionString { get; set; } = "amqp://guest:guest@localhost:5672/";

        /// <summary>
        /// The name of the exchange to publish messages to
        /// </summary>
        public string ExchangeName { get; set; } = "telemetry.exchange";

        /// <summary>
        /// The type of exchange (direct, topic, fanout, headers)
        /// </summary>
        public string ExchangeType { get; set; } = "topic";

        /// <summary>
        /// The routing key to use when publishing messages
        /// </summary>
        public string RoutingKey { get; set; } = "telemetry.normalized";

        /// <summary>
        /// The default queue name for messages
        /// </summary>
        public string QueueName { get; set; } = "telemetry.queue";

        /// <summary>
        /// Whether the exchange should be durable
        /// </summary>
        public bool DurableExchange { get; set; } = true;

        /// <summary>
        /// Whether the queue should be durable
        /// </summary>
        public bool DurableQueue { get; set; } = true;

        /// <summary>
        /// Whether to auto-delete the exchange when no longer used
        /// </summary>
        public bool AutoDeleteExchange { get; set; } = false;

        /// <summary>
        /// Whether to auto-delete the queue when no longer used
        /// </summary>
        public bool AutoDeleteQueue { get; set; } = false;

        /// <summary>
        /// Whether the queue is exclusive to this connection
        /// </summary>
        public bool ExclusiveQueue { get; set; } = false;

        /// <summary>
        /// Connection timeout in seconds
        /// </summary>
        public int ConnectionTimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Heartbeat interval in seconds
        /// </summary>
        public int HeartbeatSeconds { get; set; } = 60;

        /// <summary>
        /// Maximum number of retry attempts
        /// </summary>
        public int MaxRetryAttempts { get; set; } = 3;

        /// <summary>
        /// Initial retry delay in milliseconds
        /// </summary>
        public int InitialRetryDelayMs { get; set; } = 1000;

        /// <summary>
        /// Maximum retry delay in milliseconds
        /// </summary>
        public int MaxRetryDelayMs { get; set; } = 30000;

        /// <summary>
        /// Enable automatic recovery for the connection
        /// </summary>
        public bool AutomaticRecoveryEnabled { get; set; } = true;

        /// <summary>
        /// Network recovery interval in seconds
        /// </summary>
        public int NetworkRecoveryIntervalSeconds { get; set; } = 10;

        /// <summary>
        /// Whether to persist messages to disk
        /// </summary>
        public bool PersistentMessages { get; set; } = true;

        /// <summary>
        /// Message priority (0-9, where 9 is highest)
        /// </summary>
        public byte? MessagePriority { get; set; } = null;

        /// <summary>
        /// Message TTL in milliseconds (null for no expiration)
        /// </summary>
        public int? MessageTtlMs { get; set; } = null;
    }
}
