# TLM.Core - Telemetry Message Processing Core Library

## Overview
This library provides the core components for telemetry message processing, including DTOs (Data Transfer Objects), normalization utilities, and extension methods for handling messages from IoT Hub.

## Structure

### 📁 Models
Contains the data transfer objects (DTOs) for message processing:

- **`IoTHubEnvelope.cs`**: Wrapper for messages received from Azure IoT Hub
  - Contains message metadata, body, properties, and system properties
  - Supports both standard and edge device scenarios

- **`NormalizedMessage.cs`**: Standardized format for all processed messages
  - Unified structure regardless of original format
  - Includes telemetry data, metadata, location, and QoS information
  - Contains `GeoLocation` class for geographical data

- **`TelemetryMessage.cs`**: Structured telemetry data model
  - Common sensor readings (temperature, humidity, pressure, etc.)
  - Device status and configuration
  - Extensible through additional sensors dictionary

- **`MessageFormat.cs`**: Enum defining supported message formats
  - JSON, Avro, Protobuf, XML, PlainText, Binary, CSV

### 📁 Normalization
Message normalization utilities for converting various formats to the standardized `NormalizedMessage`:

- **`IMessageNormalizer.cs`**: Interface contract for message normalizers
  - Methods: `CanNormalize()`, `NormalizeAsync()`, `Validate()`
  - Property: `SupportedFormat`

- **`JsonMessageNormalizer.cs`**: JSON message parser and normalizer
  - Automatic field detection and extraction
  - Nested object flattening
  - Timestamp and location extraction
  - Metadata field filtering

- **`AvroMessageNormalizer.cs`**: Apache Avro format handler
  - Schema management and caching
  - Binary data deserialization
  - Support for custom schemas via `RegisterSchema()`
  - Default telemetry schema included

- **`MessageNormalizerFactory.cs`**: Factory for creating appropriate normalizers
  - Automatic format detection
  - Normalizer registration and management
  - Support for custom normalizers

### 📁 Extensions
Extension methods to enhance message processing capabilities:

- **`MessageExtensions.cs`**: Utility extensions for message manipulation
  - JSON serialization (`ToJson()`)
  - Telemetry data access and manipulation
  - Message validation
  - Cloning and merging capabilities
  - Pattern-based telemetry search
  - Age and latency calculations

## Key Features

### 1. Format-Agnostic Processing
The normalization layer abstracts away format differences, allowing uniform processing of messages regardless of their original format (JSON, Avro, etc.).

### 2. Extensibility
- Custom normalizers can be registered via `MessageNormalizerFactory`
- Custom Avro schemas can be registered at runtime
- Additional telemetry fields supported through dictionaries

### 3. Type Safety
- Strongly-typed DTOs ensure compile-time safety
- Generic methods for telemetry value extraction with type conversion

### 4. Performance Considerations
- Lazy initialization of collections
- Efficient pattern matching for telemetry extraction
- Schema caching for Avro processing

## Usage Examples

### Basic Message Normalization
```csharp
var factory = new MessageNormalizerFactory();
var envelope = new IoTHubEnvelope 
{ 
    Body = jsonBytes, 
    ContentType = "application/json" 
};

var normalizer = factory.GetNormalizer(envelope);
if (normalizer != null)
{
    var normalized = await normalizer.NormalizeAsync(envelope);
    // Process normalized message
}
```

### Accessing Telemetry Data
```csharp
// Get specific telemetry value
var temperature = message.GetTelemetryValue<double>("temperature", 0.0);

// Get telemetry by pattern
var sensorData = message.GetTelemetryByPattern("sensor.*");

// Add or update telemetry
message.SetTelemetryValue("newSensor", 42.5);
```

### Message Validation
```csharp
if (message.Validate(out var errors))
{
    // Message is valid
}
else
{
    // Handle validation errors
    foreach (var error in errors)
    {
        Console.WriteLine($"Validation error: {error}");
    }
}
```

## Unit Testing Targets

The following components are prime candidates for unit testing:

1. **Normalizers**: Test format detection, parsing, and normalization logic
2. **Factory**: Test normalizer selection and registration
3. **Extensions**: Test utility methods and edge cases
4. **Models**: Test serialization/deserialization and validation

## Dependencies

- .NET 8.0
- Apache.Avro (1.12.0) - For Avro message processing
- RabbitMQ.Client (7.1.2) - For future message queue integration
- System.Text.Json - For JSON processing

## Next Steps

1. Implement unit tests for all normalizers
2. Add support for additional formats (Protobuf, XML)
3. Implement compression support for message bodies
4. Add metrics and telemetry for normalization performance
5. Create benchmarks for different message formats
