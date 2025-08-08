using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TLM.Core.Models;

namespace TLM.Core.Normalization
{
    /// <summary>
    /// Normalizer for JSON formatted messages
    /// </summary>
    public class JsonMessageNormalizer : IMessageNormalizer
    {
        private readonly JsonSerializerOptions _jsonOptions;

        public JsonMessageNormalizer()
        {
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            };
        }

        /// <inheritdoc />
        public MessageFormat SupportedFormat => MessageFormat.Json;

        /// <inheritdoc />
        public bool CanNormalize(IoTHubEnvelope envelope)
        {
            if (envelope == null || envelope.Body == null || envelope.Body.Length == 0)
                return false;

            // Check content type
            if (!string.IsNullOrEmpty(envelope.ContentType))
            {
                var contentType = envelope.ContentType.ToLowerInvariant();
                if (contentType.Contains("json"))
                    return true;
            }

            // Try to detect JSON by examining the content
            try
            {
                var content = Encoding.UTF8.GetString(envelope.Body).Trim();
                return (content.StartsWith("{") && content.EndsWith("}")) ||
                       (content.StartsWith("[") && content.EndsWith("]"));
            }
            catch
            {
                return false;
            }
        }

        /// <inheritdoc />
        public async Task<NormalizedMessage> NormalizeAsync(IoTHubEnvelope envelope)
        {
            if (!CanNormalize(envelope))
                throw new ArgumentException("Envelope does not contain valid JSON data");

            var json = Encoding.UTF8.GetString(envelope.Body);
            var jsonDocument = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            });

            var normalizedMessage = new NormalizedMessage
            {
                MessageId = envelope.MessageId ?? Guid.NewGuid().ToString(),
                DeviceId = envelope.DeviceId,
                Timestamp = ExtractTimestamp(jsonDocument.RootElement),
                ReceivedTimestamp = envelope.EnqueuedTimeUtc,
                OriginalFormat = "json",
                Metadata = envelope.Properties ?? new Dictionary<string, string>()
            };

            // Extract telemetry data
            normalizedMessage.Telemetry = ExtractTelemetry(jsonDocument.RootElement);

            // Extract device type if present
            if (jsonDocument.RootElement.TryGetProperty("deviceType", out var deviceTypeElement))
            {
                normalizedMessage.DeviceType = deviceTypeElement.GetString() ?? string.Empty;
            }
            else if (envelope.Properties.TryGetValue("deviceType", out var deviceType))
            {
                normalizedMessage.DeviceType = deviceType;
            }

            // Extract location if present
            normalizedMessage.Location = ExtractLocation(jsonDocument.RootElement);

            // Set correlation and session IDs from properties if available
            if (envelope.Properties.TryGetValue("correlationId", out var correlationId))
            {
                normalizedMessage.CorrelationId = correlationId;
            }

            if (envelope.Properties.TryGetValue("sessionId", out var sessionId))
            {
                normalizedMessage.SessionId = sessionId;
            }

            jsonDocument.Dispose();

            return await Task.FromResult(normalizedMessage);
        }

        /// <inheritdoc />
        public bool Validate(IoTHubEnvelope envelope)
        {
            if (!CanNormalize(envelope))
                return false;

            try
            {
                var json = Encoding.UTF8.GetString(envelope.Body);
                using var jsonDocument = JsonDocument.Parse(json);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private DateTime ExtractTimestamp(JsonElement root)
        {
            // Common timestamp field names
            var timestampFields = new[] { "timestamp", "time", "dateTime", "eventTime", "ts", "createdAt" };

            foreach (var field in timestampFields)
            {
                if (root.TryGetProperty(field, out var timestampElement))
                {
                    if (timestampElement.ValueKind == JsonValueKind.String)
                    {
                        if (DateTime.TryParse(timestampElement.GetString(), out var timestamp))
                            return timestamp;
                    }
                    else if (timestampElement.ValueKind == JsonValueKind.Number)
                    {
                        // Assume Unix timestamp
                        var unixTime = timestampElement.GetInt64();
                        return DateTimeOffset.FromUnixTimeSeconds(unixTime).UtcDateTime;
                    }
                }
            }

            return DateTime.UtcNow;
        }

        private Dictionary<string, object> ExtractTelemetry(JsonElement root)
        {
            var telemetry = new Dictionary<string, object>();

            // If root has a "telemetry" or "data" property, extract from there
            if (root.TryGetProperty("telemetry", out var telemetryElement))
            {
                ExtractProperties(telemetryElement, telemetry);
            }
            else if (root.TryGetProperty("data", out var dataElement))
            {
                ExtractProperties(dataElement, telemetry);
            }
            else
            {
                // Extract all properties as telemetry
                ExtractProperties(root, telemetry);
            }

            return telemetry;
        }

        private void ExtractProperties(JsonElement element, Dictionary<string, object> target, string prefix = "")
        {
            foreach (var property in element.EnumerateObject())
            {
                var key = string.IsNullOrEmpty(prefix) ? property.Name : $"{prefix}.{property.Name}";

                // Skip metadata fields
                if (IsMetadataField(property.Name))
                    continue;

                switch (property.Value.ValueKind)
                {
                    case JsonValueKind.Object:
                        ExtractProperties(property.Value, target, key);
                        break;
                    case JsonValueKind.Array:
                        target[key] = ExtractArray(property.Value);
                        break;
                    case JsonValueKind.String:
                        target[key] = property.Value.GetString() ?? string.Empty;
                        break;
                    case JsonValueKind.Number:
                        if (property.Value.TryGetInt64(out var longValue))
                            target[key] = longValue;
                        else
                            target[key] = property.Value.GetDouble();
                        break;
                    case JsonValueKind.True:
                    case JsonValueKind.False:
                        target[key] = property.Value.GetBoolean();
                        break;
                    case JsonValueKind.Null:
                        target[key] = null!;
                        break;
                }
            }
        }

        private object ExtractArray(JsonElement arrayElement)
        {
            var items = new List<object>();
            foreach (var item in arrayElement.EnumerateArray())
            {
                switch (item.ValueKind)
                {
                    case JsonValueKind.String:
                        items.Add(item.GetString() ?? string.Empty);
                        break;
                    case JsonValueKind.Number:
                        if (item.TryGetInt64(out var longValue))
                            items.Add(longValue);
                        else
                            items.Add(item.GetDouble());
                        break;
                    case JsonValueKind.True:
                    case JsonValueKind.False:
                        items.Add(item.GetBoolean());
                        break;
                    case JsonValueKind.Object:
                        var obj = new Dictionary<string, object>();
                        ExtractProperties(item, obj);
                        items.Add(obj);
                        break;
                    default:
                        items.Add(null!);
                        break;
                }
            }
            return items;
        }

        private GeoLocation? ExtractLocation(JsonElement root)
        {
            // Check for location object
            if (root.TryGetProperty("location", out var locationElement) ||
                root.TryGetProperty("geoLocation", out locationElement) ||
                root.TryGetProperty("position", out locationElement))
            {
                if (locationElement.TryGetProperty("latitude", out var lat) &&
                    locationElement.TryGetProperty("longitude", out var lon))
                {
                    var location = new GeoLocation
                    {
                        Latitude = lat.GetDouble(),
                        Longitude = lon.GetDouble()
                    };

                    if (locationElement.TryGetProperty("altitude", out var alt))
                        location.Altitude = alt.GetDouble();

                    if (locationElement.TryGetProperty("accuracy", out var acc))
                        location.Accuracy = acc.GetDouble();

                    if (locationElement.TryGetProperty("source", out var src))
                        location.Source = src.GetString() ?? string.Empty;

                    return location;
                }
            }

            // Check for flat structure
            if (root.TryGetProperty("latitude", out var flatLat) &&
                root.TryGetProperty("longitude", out var flatLon))
            {
                return new GeoLocation
                {
                    Latitude = flatLat.GetDouble(),
                    Longitude = flatLon.GetDouble()
                };
            }

            return null;
        }

        private bool IsMetadataField(string fieldName)
        {
            var metadataFields = new[]
            {
                "timestamp", "time", "datetime", "eventtime", "ts", "createdat",
                "deviceid", "devicetype", "messageid", "correlationid", "sessionid",
                "location", "geolocation", "position", "latitude", "longitude"
            };

            return metadataFields.Contains(fieldName.ToLowerInvariant());
        }
    }
}
