using System;
using System.Collections.Generic;

namespace TLM.Core.Models
{
    /// <summary>
    /// Represents a normalized message after processing from various formats
    /// </summary>
    public class NormalizedMessage
    {
        /// <summary>
        /// Unique identifier for the message
        /// </summary>
        public string MessageId { get; set; } = string.Empty;

        /// <summary>
        /// The device ID that sent the message
        /// </summary>
        public string DeviceId { get; set; } = string.Empty;

        /// <summary>
        /// Device type or model
        /// </summary>
        public string DeviceType { get; set; } = string.Empty;

        /// <summary>
        /// Timestamp when the telemetry was generated
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Timestamp when the message was received/processed
        /// </summary>
        public DateTime ReceivedTimestamp { get; set; }

        /// <summary>
        /// The telemetry data as key-value pairs
        /// </summary>
        public Dictionary<string, object> Telemetry { get; set; } = new Dictionary<string, object>();

        /// <summary>
        /// Metadata about the message
        /// </summary>
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Message format (e.g., "json", "avro", "protobuf")
        /// </summary>
        public string OriginalFormat { get; set; } = string.Empty;

        /// <summary>
        /// Schema version of the message
        /// </summary>
        public string SchemaVersion { get; set; } = "1.0";

        /// <summary>
        /// Location information if available
        /// </summary>
        public GeoLocation? Location { get; set; }

        /// <summary>
        /// Quality of Service level
        /// </summary>
        public int QosLevel { get; set; } = 0;

        /// <summary>
        /// Indicates if the message is retained
        /// </summary>
        public bool IsRetained { get; set; } = false;

        /// <summary>
        /// Priority of the message (0-9, 0 being highest)
        /// </summary>
        public int Priority { get; set; } = 5;

        /// <summary>
        /// Correlation ID for tracking related messages
        /// </summary>
        public string? CorrelationId { get; set; }

        /// <summary>
        /// Session ID for message grouping
        /// </summary>
        public string? SessionId { get; set; }
    }

    /// <summary>
    /// Represents geographical location
    /// </summary>
    public class GeoLocation
    {
        /// <summary>
        /// Latitude coordinate
        /// </summary>
        public double Latitude { get; set; }

        /// <summary>
        /// Longitude coordinate
        /// </summary>
        public double Longitude { get; set; }

        /// <summary>
        /// Altitude in meters
        /// </summary>
        public double? Altitude { get; set; }

        /// <summary>
        /// Accuracy in meters
        /// </summary>
        public double? Accuracy { get; set; }

        /// <summary>
        /// Source of the location data
        /// </summary>
        public string Source { get; set; } = string.Empty;
    }
}
