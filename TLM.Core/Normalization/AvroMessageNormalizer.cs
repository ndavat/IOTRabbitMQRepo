using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avro;
using Avro.Generic;
using Avro.IO;
using TLM.Core.Models;

namespace TLM.Core.Normalization
{
    /// <summary>
    /// Normalizer for Apache Avro formatted messages
    /// </summary>
    public class AvroMessageNormalizer : IMessageNormalizer
    {
        private readonly Dictionary<string, Schema> _schemaCache;

        public AvroMessageNormalizer()
        {
            _schemaCache = new Dictionary<string, Schema>();
            InitializeDefaultSchemas();
        }

        /// <inheritdoc />
        public MessageFormat SupportedFormat => MessageFormat.Avro;

        /// <inheritdoc />
        public bool CanNormalize(IoTHubEnvelope envelope)
        {
            if (envelope == null || envelope.Body == null || envelope.Body.Length == 0)
                return false;

            // Check content type
            if (!string.IsNullOrEmpty(envelope.ContentType))
            {
                var contentType = envelope.ContentType.ToLowerInvariant();
                if (contentType.Contains("avro"))
                    return true;
            }

            // Check for Avro magic bytes (Obj + version)
            if (envelope.Body.Length > 4)
            {
                return envelope.Body[0] == 'O' &&
                       envelope.Body[1] == 'b' &&
                       envelope.Body[2] == 'j' &&
                       envelope.Body[3] == 0x01;
            }

            return false;
        }

        /// <inheritdoc />
        public async Task<NormalizedMessage> NormalizeAsync(IoTHubEnvelope envelope)
        {
            if (!CanNormalize(envelope))
                throw new ArgumentException("Envelope does not contain valid Avro data");

            var normalizedMessage = new NormalizedMessage
            {
                MessageId = envelope.MessageId ?? Guid.NewGuid().ToString(),
                DeviceId = envelope.DeviceId,
                ReceivedTimestamp = envelope.EnqueuedTimeUtc,
                OriginalFormat = "avro",
                Metadata = envelope.Properties ?? new Dictionary<string, string>()
            };

            try
            {
                // Get schema from properties or use default
                var schema = GetSchema(envelope);
                
                using var stream = new MemoryStream(envelope.Body);
                var reader = new GenericDatumReader<GenericRecord>(schema, schema);
                var decoder = new BinaryDecoder(stream);
                var record = reader.Read(null!, decoder);

                // Extract data from Avro record
                normalizedMessage.Timestamp = ExtractTimestamp(record);
                normalizedMessage.DeviceType = ExtractDeviceType(record, envelope);
                normalizedMessage.Telemetry = ExtractTelemetry(record);
                normalizedMessage.Location = ExtractLocation(record);

                // Set correlation and session IDs from properties if available
                if (envelope.Properties.TryGetValue("correlationId", out var correlationId))
                {
                    normalizedMessage.CorrelationId = correlationId;
                }

                if (envelope.Properties.TryGetValue("sessionId", out var sessionId))
                {
                    normalizedMessage.SessionId = sessionId;
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to parse Avro message: {ex.Message}", ex);
            }

            return await Task.FromResult(normalizedMessage);
        }

        /// <inheritdoc />
        public bool Validate(IoTHubEnvelope envelope)
        {
            if (!CanNormalize(envelope))
                return false;

            try
            {
                var schema = GetSchema(envelope);
                using var stream = new MemoryStream(envelope.Body);
                var reader = new GenericDatumReader<GenericRecord>(schema, schema);
                var decoder = new BinaryDecoder(stream);
                reader.Read(null!, decoder);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void InitializeDefaultSchemas()
        {
            // Default telemetry schema
            var telemetrySchema = @"
            {
                ""type"": ""record"",
                ""name"": ""TelemetryMessage"",
                ""namespace"": ""com.tlm.telemetry"",
                ""fields"": [
                    {""name"": ""deviceId"", ""type"": ""string""},
                    {""name"": ""timestamp"", ""type"": ""long""},
                    {""name"": ""temperature"", ""type"": [""null"", ""double""], ""default"": null},
                    {""name"": ""humidity"", ""type"": [""null"", ""double""], ""default"": null},
                    {""name"": ""pressure"", ""type"": [""null"", ""double""], ""default"": null},
                    {""name"": ""batteryLevel"", ""type"": [""null"", ""double""], ""default"": null},
                    {""name"": ""location"", ""type"": [""null"", {
                        ""type"": ""record"",
                        ""name"": ""Location"",
                        ""fields"": [
                            {""name"": ""latitude"", ""type"": ""double""},
                            {""name"": ""longitude"", ""type"": ""double""},
                            {""name"": ""altitude"", ""type"": [""null"", ""double""], ""default"": null}
                        ]
                    }], ""default"": null}
                ]
            }";

            _schemaCache["default"] = Schema.Parse(telemetrySchema);
        }

        private Schema GetSchema(IoTHubEnvelope envelope)
        {
            // Try to get schema from properties
            if (envelope.Properties.TryGetValue("avroSchema", out var schemaName) &&
                _schemaCache.TryGetValue(schemaName, out var cachedSchema))
            {
                return cachedSchema;
            }

            // Try to parse embedded schema
            if (envelope.Properties.TryGetValue("schema", out var schemaJson))
            {
                try
                {
                    return Schema.Parse(schemaJson);
                }
                catch
                {
                    // Fall through to default
                }
            }

            // Return default schema
            return _schemaCache["default"];
        }

        private DateTime ExtractTimestamp(GenericRecord record)
        {
            // Try common timestamp field names
            var timestampFields = new[] { "timestamp", "time", "eventTime", "ts" };

            foreach (var field in timestampFields)
            {
                if (record.Schema.Contains(field))
                {
                    var value = record[field];
                    if (value is long unixTime)
                    {
                        return DateTimeOffset.FromUnixTimeMilliseconds(unixTime).UtcDateTime;
                    }
                    else if (value is string dateString)
                    {
                        if (DateTime.TryParse(dateString, out var timestamp))
                            return timestamp;
                    }
                }
            }

            return DateTime.UtcNow;
        }

        private string ExtractDeviceType(GenericRecord record, IoTHubEnvelope envelope)
        {
            if (record.Schema.Contains("deviceType"))
            {
                var deviceType = record["deviceType"];
                if (deviceType != null)
                    return deviceType.ToString() ?? string.Empty;
            }

            if (envelope.Properties.TryGetValue("deviceType", out var propDeviceType))
            {
                return propDeviceType;
            }

            return string.Empty;
        }

        private Dictionary<string, object> ExtractTelemetry(GenericRecord record)
        {
            var telemetry = new Dictionary<string, object>();

            foreach (var field in record.Schema.Fields)
            {
                // Skip metadata fields
                if (IsMetadataField(field.Name))
                    continue;

                var value = record[field.Name];
                if (value != null)
                {
                    if (value is GenericRecord nestedRecord)
                    {
                        // Flatten nested records
                        var nestedData = ExtractTelemetry(nestedRecord);
                        foreach (var kvp in nestedData)
                        {
                            telemetry[$"{field.Name}.{kvp.Key}"] = kvp.Value;
                        }
                    }
                    else
                    {
                        telemetry[field.Name] = ConvertAvroValue(value);
                    }
                }
            }

            return telemetry;
        }

        private object ConvertAvroValue(object avroValue)
        {
            return avroValue switch
            {
                GenericFixed fixedValue => Convert.ToBase64String(fixedValue.Value),
                byte[] bytes => Convert.ToBase64String(bytes),
                GenericEnum enumValue => enumValue.Value,
                _ => avroValue
            };
        }

        private GeoLocation? ExtractLocation(GenericRecord record)
        {
            // Check for location field
            if (record.Schema.Contains("location"))
            {
                var locationValue = record["location"];
                if (locationValue is GenericRecord locationRecord)
                {
                    var location = new GeoLocation();

                    if (locationRecord.Schema.Contains("latitude"))
                        location.Latitude = Convert.ToDouble(locationRecord["latitude"]);

                    if (locationRecord.Schema.Contains("longitude"))
                        location.Longitude = Convert.ToDouble(locationRecord["longitude"]);

                    if (locationRecord.Schema.Contains("altitude"))
                    {
                        var altitude = locationRecord["altitude"];
                        if (altitude != null)
                            location.Altitude = Convert.ToDouble(altitude);
                    }

                    if (locationRecord.Schema.Contains("accuracy"))
                    {
                        var accuracy = locationRecord["accuracy"];
                        if (accuracy != null)
                            location.Accuracy = Convert.ToDouble(accuracy);
                    }

                    return location;
                }
            }

            // Check for flat structure
            if (record.Schema.Contains("latitude") && record.Schema.Contains("longitude"))
            {
                var lat = record["latitude"];
                var lon = record["longitude"];
                
                if (lat != null && lon != null)
                {
                    return new GeoLocation
                    {
                        Latitude = Convert.ToDouble(lat),
                        Longitude = Convert.ToDouble(lon)
                    };
                }
            }

            return null;
        }

        private bool IsMetadataField(string fieldName)
        {
            var metadataFields = new[]
            {
                "timestamp", "time", "datetime", "eventtime", "ts",
                "deviceid", "devicetype", "messageid", "correlationid", "sessionid",
                "location", "geolocation", "position"
            };

            return Array.Exists(metadataFields, field => 
                field.Equals(fieldName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Register a custom Avro schema
        /// </summary>
        /// <param name="name">Schema name</param>
        /// <param name="schemaJson">Schema JSON definition</param>
        public void RegisterSchema(string name, string schemaJson)
        {
            _schemaCache[name] = Schema.Parse(schemaJson);
        }
    }
}
