using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using TLM.Core.Models;
using TLM.Core.Normalization;
using Xunit;

namespace TLM.Tests.Normalization
{
    public class JsonMessageNormalizerTests
    {
        private readonly JsonMessageNormalizer _normalizer;

        public JsonMessageNormalizerTests()
        {
            _normalizer = new JsonMessageNormalizer();
        }

        [Fact]
        public void SupportedFormat_ShouldReturnJson()
        {
            // Act & Assert
            _normalizer.SupportedFormat.Should().Be(MessageFormat.Json);
        }

        [Fact]
        public void CanNormalize_WithJsonContentType_ShouldReturnTrue()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                ContentType = "application/json",
                Body = Encoding.UTF8.GetBytes("{\"test\": \"data\"}")
            };

            // Act
            var result = _normalizer.CanNormalize(envelope);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public void CanNormalize_WithJsonStructure_ShouldReturnTrue()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = Encoding.UTF8.GetBytes("{\"temperature\": 25.5}")
            };

            // Act
            var result = _normalizer.CanNormalize(envelope);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public void CanNormalize_WithNonJsonData_ShouldReturnFalse()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = Encoding.UTF8.GetBytes("not json data")
            };

            // Act
            var result = _normalizer.CanNormalize(envelope);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void CanNormalize_WithNullEnvelope_ShouldReturnFalse()
        {
            // Act
            var result = _normalizer.CanNormalize(null!);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void CanNormalize_WithEmptyBody_ShouldReturnFalse()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = Array.Empty<byte>()
            };

            // Act
            var result = _normalizer.CanNormalize(envelope);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task NormalizeAsync_WithSimpleTelemetryData_ShouldExtractCorrectly()
        {
            // Arrange - Sample from IoT Hub Development Guide
            var telemetryData = new
            {
                deviceId = "sensor-001",
                timestamp = "2024-01-15T10:30:00Z",
                temperature = 25.5,
                humidity = 60.2,
                pressure = 1013.25
            };

            var envelope = new IoTHubEnvelope
            {
                MessageId = "msg-001",
                DeviceId = "sensor-001",
                EnqueuedTimeUtc = DateTime.UtcNow,
                Body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData)),
                Properties = new Dictionary<string, string>
                {
                    ["deviceType"] = "TemperatureSensor"
                }
            };

            // Act
            var result = await _normalizer.NormalizeAsync(envelope);

            // Assert
            result.Should().NotBeNull();
            result.MessageId.Should().Be("msg-001");
            result.DeviceId.Should().Be("sensor-001");
            result.DeviceType.Should().Be("TemperatureSensor");
            result.OriginalFormat.Should().Be("json");
            result.Telemetry.Should().ContainKey("temperature").WhoseValue.Should().Be(25.5);
            result.Telemetry.Should().ContainKey("humidity").WhoseValue.Should().Be(60.2);
            result.Telemetry.Should().ContainKey("pressure").WhoseValue.Should().Be(1013.25);
        }

        [Fact]
        public async Task NormalizeAsync_WithNestedTelemetryData_ShouldFlattenCorrectly()
        {
            // Arrange - Complex nested structure from IoT Hub Development Guide
            var telemetryData = new
            {
                deviceId = "industrial-sensor-001",
                timestamp = "2024-01-15T10:30:00Z",
                telemetry = new
                {
                    temperature = new
                    {
                        value = 75.5,
                        unit = "fahrenheit",
                        accuracy = 0.1
                    },
                    vibration = new
                    {
                        x = 0.5,
                        y = 0.3,
                        z = 0.8
                    }
                }
            };

            var envelope = new IoTHubEnvelope
            {
                MessageId = "msg-002",
                DeviceId = "industrial-sensor-001",
                EnqueuedTimeUtc = DateTime.UtcNow,
                Body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData))
            };

            // Act
            var result = await _normalizer.NormalizeAsync(envelope);

            // Assert
            result.Should().NotBeNull();
            result.Telemetry.Should().ContainKey("temperature.value").WhoseValue.Should().Be(75.5);
            result.Telemetry.Should().ContainKey("temperature.unit").WhoseValue.Should().Be("fahrenheit");
            result.Telemetry.Should().ContainKey("temperature.accuracy").WhoseValue.Should().Be(0.1);
            result.Telemetry.Should().ContainKey("vibration.x").WhoseValue.Should().Be(0.5);
            result.Telemetry.Should().ContainKey("vibration.y").WhoseValue.Should().Be(0.3);
            result.Telemetry.Should().ContainKey("vibration.z").WhoseValue.Should().Be(0.8);
        }

        [Fact]
        public async Task NormalizeAsync_WithLocationData_ShouldExtractLocation()
        {
            // Arrange - GPS-enabled device payload
            var telemetryData = new
            {
                deviceId = "vehicle-tracker-001",
                timestamp = "2024-01-15T10:30:00Z",
                location = new
                {
                    latitude = 47.6062,
                    longitude = -122.3321,
                    altitude = 100.5,
                    accuracy = 5.0,
                    source = "GPS"
                },
                speed = 65.5,
                fuel = 75.0
            };

            var envelope = new IoTHubEnvelope
            {
                MessageId = "msg-003",
                DeviceId = "vehicle-tracker-001",
                EnqueuedTimeUtc = DateTime.UtcNow,
                Body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData))
            };

            // Act
            var result = await _normalizer.NormalizeAsync(envelope);

            // Assert
            result.Should().NotBeNull();
            result.Location.Should().NotBeNull();
            result.Location!.Latitude.Should().Be(47.6062);
            result.Location.Longitude.Should().Be(-122.3321);
            result.Location.Altitude.Should().Be(100.5);
            result.Location.Accuracy.Should().Be(5.0);
            result.Location.Source.Should().Be("GPS");
            result.Telemetry.Should().ContainKey("speed").WhoseValue.Should().Be(65.5);
            result.Telemetry.Should().ContainKey("fuel").WhoseValue.Should().Be(75.0);
        }

        [Fact]
        public async Task NormalizeAsync_WithArrayData_ShouldHandleCorrectly()
        {
            // Arrange - Device with multiple sensor readings
            var telemetryData = new
            {
                deviceId = "multi-sensor-001",
                timestamp = "2024-01-15T10:30:00Z",
                sensors = new[]
                {
                    new { id = "temp1", value = 25.5 },
                    new { id = "temp2", value = 26.0 },
                    new { id = "temp3", value = 24.8 }
                },
                status = "active"
            };

            var envelope = new IoTHubEnvelope
            {
                MessageId = "msg-004",
                DeviceId = "multi-sensor-001",
                EnqueuedTimeUtc = DateTime.UtcNow,
                Body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData))
            };

            // Act
            var result = await _normalizer.NormalizeAsync(envelope);

            // Assert
            result.Should().NotBeNull();
            result.Telemetry.Should().ContainKey("sensors");
            var sensors = result.Telemetry["sensors"] as List<object>;
            sensors.Should().NotBeNull();
            sensors!.Count.Should().Be(3);
        }

        [Fact]
        public async Task NormalizeAsync_WithCorrelationAndSessionIds_ShouldExtractFromProperties()
        {
            // Arrange
            var telemetryData = new
            {
                deviceId = "device-001",
                temperature = 25.5
            };

            var envelope = new IoTHubEnvelope
            {
                MessageId = "msg-005",
                DeviceId = "device-001",
                EnqueuedTimeUtc = DateTime.UtcNow,
                Body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData)),
                Properties = new Dictionary<string, string>
                {
                    ["correlationId"] = "corr-123",
                    ["sessionId"] = "session-456"
                }
            };

            // Act
            var result = await _normalizer.NormalizeAsync(envelope);

            // Assert
            result.Should().NotBeNull();
            result.CorrelationId.Should().Be("corr-123");
            result.SessionId.Should().Be("session-456");
        }

        [Fact]
        public async Task NormalizeAsync_WithUnixTimestamp_ShouldConvertCorrectly()
        {
            // Arrange - Unix timestamp format
            var telemetryData = new
            {
                deviceId = "unix-device-001",
                timestamp = 1705316400, // Unix timestamp for 2024-01-15T10:00:00Z
                temperature = 25.5
            };

            var envelope = new IoTHubEnvelope
            {
                MessageId = "msg-006",
                DeviceId = "unix-device-001",
                EnqueuedTimeUtc = DateTime.UtcNow,
                Body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData))
            };

            // Act
            var result = await _normalizer.NormalizeAsync(envelope);

            // Assert
            result.Should().NotBeNull();
            result.Timestamp.Should().BeCloseTo(
                new DateTime(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc),
                TimeSpan.FromSeconds(1));
        }

        [Fact]
        public void Validate_WithValidJson_ShouldReturnTrue()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = Encoding.UTF8.GetBytes("{\"valid\": \"json\"}")
            };

            // Act
            var result = _normalizer.Validate(envelope);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public void Validate_WithInvalidJson_ShouldReturnFalse()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = Encoding.UTF8.GetBytes("{invalid json}")
            };

            // Act
            var result = _normalizer.Validate(envelope);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task NormalizeAsync_WithMissingMessageId_ShouldGenerateNewId()
        {
            // Arrange
            var telemetryData = new { temperature = 25.5 };
            var envelope = new IoTHubEnvelope
            {
                MessageId = null!,
                DeviceId = "device-001",
                EnqueuedTimeUtc = DateTime.UtcNow,
                Body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData))
            };

            // Act
            var result = await _normalizer.NormalizeAsync(envelope);

            // Assert
            result.Should().NotBeNull();
            result.MessageId.Should().NotBeNullOrEmpty();
            Guid.TryParse(result.MessageId, out _).Should().BeTrue();
        }

        [Fact]
        public async Task NormalizeAsync_WithFlatLocationStructure_ShouldExtractLocation()
        {
            // Arrange - Flat location structure
            var telemetryData = new
            {
                deviceId = "flat-location-device",
                timestamp = "2024-01-15T10:30:00Z",
                latitude = 47.6062,
                longitude = -122.3321,
                temperature = 25.5
            };

            var envelope = new IoTHubEnvelope
            {
                MessageId = "msg-007",
                DeviceId = "flat-location-device",
                EnqueuedTimeUtc = DateTime.UtcNow,
                Body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData))
            };

            // Act
            var result = await _normalizer.NormalizeAsync(envelope);

            // Assert
            result.Should().NotBeNull();
            result.Location.Should().NotBeNull();
            result.Location!.Latitude.Should().Be(47.6062);
            result.Location.Longitude.Should().Be(-122.3321);
        }

        [Fact]
        public async Task NormalizeAsync_ThrowsException_WhenEnvelopeIsInvalid()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = Encoding.UTF8.GetBytes("not json")
            };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _normalizer.NormalizeAsync(envelope));
        }
    }
}
