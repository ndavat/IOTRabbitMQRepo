using System;
using System.Collections.Generic;

namespace TLM.Core.Models
{
    /// <summary>
    /// Represents an envelope for messages received from Azure IoT Hub
    /// </summary>
    public class IoTHubEnvelope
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
        /// The IoT Hub name
        /// </summary>
        public string IoTHubName { get; set; } = string.Empty;

        /// <summary>
        /// Timestamp when the message was enqueued in IoT Hub
        /// </summary>
        public DateTime EnqueuedTimeUtc { get; set; }

        /// <summary>
        /// The raw message body (could be JSON, Avro, or other format)
        /// </summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// Content type of the message (e.g., "application/json", "avro/binary")
        /// </summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>
        /// Content encoding of the message (e.g., "utf-8", "gzip")
        /// </summary>
        public string ContentEncoding { get; set; } = string.Empty;

        /// <summary>
        /// Custom properties attached to the message
        /// </summary>
        public Dictionary<string, string> Properties { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// System properties from IoT Hub
        /// </summary>
        public Dictionary<string, object> SystemProperties { get; set; } = new Dictionary<string, object>();

        /// <summary>
        /// Connection device ID (for edge scenarios)
        /// </summary>
        public string? ConnectionDeviceId { get; set; }

        /// <summary>
        /// Connection module ID (for edge scenarios)
        /// </summary>
        public string? ConnectionModuleId { get; set; }
    }
}
