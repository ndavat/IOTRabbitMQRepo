using System;
using System.Collections.Generic;

namespace TLM.Core.Models
{
    /// <summary>
    /// Represents a telemetry message with structured data
    /// </summary>
    public class TelemetryMessage
    {
        /// <summary>
        /// Device identifier
        /// </summary>
        public string DeviceId { get; set; } = string.Empty;

        /// <summary>
        /// Timestamp of the telemetry reading
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Temperature reading in Celsius
        /// </summary>
        public double? Temperature { get; set; }

        /// <summary>
        /// Humidity percentage (0-100)
        /// </summary>
        public double? Humidity { get; set; }

        /// <summary>
        /// Pressure in hPa
        /// </summary>
        public double? Pressure { get; set; }

        /// <summary>
        /// Battery level percentage (0-100)
        /// </summary>
        public double? BatteryLevel { get; set; }

        /// <summary>
        /// Signal strength (RSSI) in dBm
        /// </summary>
        public int? SignalStrength { get; set; }

        /// <summary>
        /// Device status
        /// </summary>
        public string Status { get; set; } = "active";

        /// <summary>
        /// Additional sensor readings
        /// </summary>
        public Dictionary<string, double> AdditionalSensors { get; set; } = new Dictionary<string, double>();

        /// <summary>
        /// Device configuration or settings
        /// </summary>
        public Dictionary<string, string> Configuration { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Alert or warning flags
        /// </summary>
        public List<string> Alerts { get; set; } = new List<string>();

        /// <summary>
        /// Firmware version
        /// </summary>
        public string? FirmwareVersion { get; set; }

        /// <summary>
        /// Network type (e.g., "WiFi", "LTE", "LoRa")
        /// </summary>
        public string? NetworkType { get; set; }
    }
}
