using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using TLM.Core.Models;

namespace TLM.Core.Extensions
{
    /// <summary>
    /// Extension methods for message processing
    /// </summary>
    public static class MessageExtensions
    {
        /// <summary>
        /// Convert a normalized message to JSON string
        /// </summary>
        /// <param name="message">The normalized message</param>
        /// <param name="indented">Whether to format with indentation</param>
        /// <returns>JSON representation of the message</returns>
        public static string ToJson(this NormalizedMessage message, bool indented = false)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = indented,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            return JsonSerializer.Serialize(message, options);
        }

        /// <summary>
        /// Convert IoT Hub envelope body to string
        /// </summary>
        /// <param name="envelope">The IoT Hub envelope</param>
        /// <param name="encoding">Text encoding to use (defaults to UTF-8)</param>
        /// <returns>String representation of the body</returns>
        public static string GetBodyAsString(this IoTHubEnvelope envelope, Encoding? encoding = null)
        {
            if (envelope.Body == null || envelope.Body.Length == 0)
                return string.Empty;

            encoding ??= Encoding.UTF8;
            return encoding.GetString(envelope.Body);
        }

        /// <summary>
        /// Check if the message contains telemetry data
        /// </summary>
        /// <param name="message">The normalized message</param>
        /// <returns>True if telemetry data exists</returns>
        public static bool HasTelemetry(this NormalizedMessage message)
        {
            return message.Telemetry != null && message.Telemetry.Count > 0;
        }

        /// <summary>
        /// Get telemetry value by key
        /// </summary>
        /// <typeparam name="T">Expected type of the value</typeparam>
        /// <param name="message">The normalized message</param>
        /// <param name="key">Telemetry key</param>
        /// <param name="defaultValue">Default value if key not found</param>
        /// <returns>The telemetry value or default</returns>
        public static T GetTelemetryValue<T>(this NormalizedMessage message, string key, T defaultValue = default!)
        {
            if (message.Telemetry == null || !message.Telemetry.TryGetValue(key, out var value))
                return defaultValue;

            try
            {
                if (value is T typedValue)
                    return typedValue;

                if (value is IConvertible)
                    return (T)Convert.ChangeType(value, typeof(T));

                if (value is JsonElement jsonElement)
                    return JsonSerializer.Deserialize<T>(jsonElement.GetRawText())!;

                return defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }

        /// <summary>
        /// Merge telemetry data from another message
        /// </summary>
        /// <param name="message">The target message</param>
        /// <param name="source">The source message</param>
        /// <param name="overwrite">Whether to overwrite existing values</param>
        public static void MergeTelemetry(this NormalizedMessage message, NormalizedMessage source, bool overwrite = false)
        {
            if (source.Telemetry == null)
                return;

            message.Telemetry ??= new Dictionary<string, object>();

            foreach (var kvp in source.Telemetry)
            {
                if (overwrite || !message.Telemetry.ContainsKey(kvp.Key))
                {
                    message.Telemetry[kvp.Key] = kvp.Value;
                }
            }
        }

        /// <summary>
        /// Add or update a telemetry value
        /// </summary>
        /// <param name="message">The normalized message</param>
        /// <param name="key">Telemetry key</param>
        /// <param name="value">Telemetry value</param>
        public static void SetTelemetryValue(this NormalizedMessage message, string key, object value)
        {
            message.Telemetry ??= new Dictionary<string, object>();
            message.Telemetry[key] = value;
        }

        /// <summary>
        /// Get all telemetry keys that match a pattern
        /// </summary>
        /// <param name="message">The normalized message</param>
        /// <param name="pattern">Pattern to match (supports wildcards with *)</param>
        /// <returns>Matching telemetry entries</returns>
        public static Dictionary<string, object> GetTelemetryByPattern(this NormalizedMessage message, string pattern)
        {
            if (message.Telemetry == null)
                return new Dictionary<string, object>();

            var regex = new System.Text.RegularExpressions.Regex(
                "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*") + "$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            return message.Telemetry
                .Where(kvp => regex.IsMatch(kvp.Key))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

        /// <summary>
        /// Calculate message age based on timestamp
        /// </summary>
        /// <param name="message">The normalized message</param>
        /// <returns>Age of the message</returns>
        public static TimeSpan GetAge(this NormalizedMessage message)
        {
            return DateTime.UtcNow - message.Timestamp;
        }

        /// <summary>
        /// Calculate processing latency
        /// </summary>
        /// <param name="message">The normalized message</param>
        /// <returns>Processing latency</returns>
        public static TimeSpan GetProcessingLatency(this NormalizedMessage message)
        {
            return message.ReceivedTimestamp - message.Timestamp;
        }

        /// <summary>
        /// Check if message has location data
        /// </summary>
        /// <param name="message">The normalized message</param>
        /// <returns>True if location data exists</returns>
        public static bool HasLocation(this NormalizedMessage message)
        {
            return message.Location != null;
        }

        /// <summary>
        /// Get a formatted location string
        /// </summary>
        /// <param name="location">The geo location</param>
        /// <returns>Formatted location string</returns>
        public static string ToFormattedString(this GeoLocation location)
        {
            if (location == null)
                return string.Empty;

            var parts = new List<string>
            {
                $"Lat: {location.Latitude:F6}",
                $"Lon: {location.Longitude:F6}"
            };

            if (location.Altitude.HasValue)
                parts.Add($"Alt: {location.Altitude.Value:F2}m");

            if (location.Accuracy.HasValue)
                parts.Add($"Acc: ±{location.Accuracy.Value:F2}m");

            if (!string.IsNullOrEmpty(location.Source))
                parts.Add($"Source: {location.Source}");

            return string.Join(", ", parts);
        }

        /// <summary>
        /// Create a deep copy of the normalized message
        /// </summary>
        /// <param name="message">The message to clone</param>
        /// <returns>A deep copy of the message</returns>
        public static NormalizedMessage Clone(this NormalizedMessage message)
        {
            var json = JsonSerializer.Serialize(message);
            return JsonSerializer.Deserialize<NormalizedMessage>(json)!;
        }

        /// <summary>
        /// Validate if the message meets basic requirements
        /// </summary>
        /// <param name="message">The message to validate</param>
        /// <param name="errors">List of validation errors</param>
        /// <returns>True if valid</returns>
        public static bool Validate(this NormalizedMessage message, out List<string> errors)
        {
            errors = new List<string>();

            if (string.IsNullOrEmpty(message.MessageId))
                errors.Add("MessageId is required");

            if (string.IsNullOrEmpty(message.DeviceId))
                errors.Add("DeviceId is required");

            if (message.Timestamp == default)
                errors.Add("Timestamp is required");

            if (message.ReceivedTimestamp == default)
                errors.Add("ReceivedTimestamp is required");

            return errors.Count == 0;
        }
    }
}
