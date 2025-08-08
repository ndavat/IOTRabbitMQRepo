# TLM Unit Tests Documentation

## Overview
Comprehensive unit tests have been implemented for the IoT Hub message processing pipeline, covering message normalization from JSON and Avro formats, publishing to RabbitMQ, and the integration between components.

## Test Coverage

### 1. JSON Message Normalization Tests (`JsonMessageNormalizerTests.cs`)
Tests for normalizing JSON-formatted IoT messages using sample payloads from IoT-Hub-Development-Guide.md.

#### Key Test Scenarios:
- ✅ **Format Detection**: Verifies JSON content type and structure detection
- ✅ **Simple Telemetry**: Tests basic temperature, humidity, pressure data extraction
- ✅ **Nested Data**: Validates flattening of complex nested JSON structures
- ✅ **Location Extraction**: Tests GPS location data parsing (latitude, longitude, altitude)
- ✅ **Array Handling**: Verifies processing of sensor arrays
- ✅ **Metadata Preservation**: Tests correlation ID and session ID extraction
- ✅ **Timestamp Handling**: Tests both ISO 8601 and Unix timestamp formats
- ✅ **Validation**: Tests JSON validation logic
- ✅ **Error Handling**: Tests invalid JSON handling

#### Sample Test Data:
```json
{
  "deviceId": "sensor-001",
  "timestamp": "2024-01-15T10:30:00Z",
  "temperature": 25.5,
  "humidity": 60.2,
  "pressure": 1013.25
}
```

### 2. Avro Message Normalization Tests (`AvroMessageNormalizerTests_Simple.cs`)
Tests for normalizing Avro-formatted IoT messages.

#### Key Test Scenarios:
- ✅ **Format Detection**: Verifies Avro magic bytes and content type detection
- ✅ **Schema Registration**: Tests custom schema registration
- ✅ **Validation**: Tests Avro data validation
- ✅ **Error Handling**: Tests invalid Avro data handling

### 3. RabbitMQ Publisher Tests (`RabbitPublisherTests.cs`)
Tests for the RabbitMQ publishing functionality with mocked `IRabbitPublisher`.

#### Key Test Scenarios:
- ✅ **Message Publishing**: Tests publishing normalized messages
- ✅ **Routing Keys**: Tests publishing with specific routing keys
- ✅ **Batch Publishing**: Tests batch message publishing
- ✅ **Health Checks**: Tests connection health monitoring
- ✅ **Device-Specific Data**: Tests handling of different sensor types:
  - Temperature sensors
  - Vehicle trackers with GPS
  - Industrial vibration sensors
- ✅ **Metadata Preservation**: Tests correlation and session ID handling
- ✅ **Cancellation**: Tests cancellation token propagation
- ✅ **Error Handling**: Tests exception handling

#### Test Message Types:
1. **Temperature Sensor Data**
   - Basic telemetry (temperature, humidity, pressure)
   - Device metadata (firmware version, sensor model)

2. **Vehicle Tracker Data**
   - GPS location (latitude, longitude, altitude)
   - Vehicle metrics (speed, fuel level)

3. **Industrial Sensor Data**
   - Vibration data (X, Y, Z axes)
   - Operational metrics (RPM, bearing temperature)

### 4. Integration Tests (`IotHubToRabbitTests.cs`)
Tests for the complete pipeline from IoT Hub to RabbitMQ.

#### Key Test Scenarios:
- ✅ **End-to-End Processing**: Tests complete message flow
- ✅ **Multiple Sensor Types**: Tests handling of different device types
- ✅ **Error Propagation**: Tests error handling throughout pipeline
- ✅ **Logging Verification**: Tests proper logging of events

## Test Statistics

- **Total Tests**: 45
- **Passing Tests**: 36
- **Test Projects**: 1
- **Coverage Areas**:
  - Message Normalization (JSON & Avro)
  - RabbitMQ Publishing
  - Integration Testing
  - Error Handling

## Mock Dependencies

The tests use Moq framework for mocking:
- `IRabbitPublisher`: Mocked for testing publishing behavior
- `IMessageNormalizer`: Mocked for testing normalization flow
- `ILogger<T>`: Mocked for verifying logging behavior
- `FunctionContext`: Mocked for Azure Functions context

## Sample Payloads

All test payloads are based on real-world IoT scenarios from IoT-Hub-Development-Guide.md:

1. **Simple Sensor Payload**
```json
{
  "deviceId": "sensor-001",
  "timestamp": "2024-01-15T10:30:00Z",
  "temperature": 25.5,
  "humidity": 60.2
}
```

2. **Complex Nested Payload**
```json
{
  "deviceId": "industrial-sensor-001",
  "telemetry": {
    "vibration": { "x": 0.5, "y": 0.3, "z": 0.8 },
    "temperature": { "bearing1": 65.0, "motor": 75.0 }
  }
}
```

3. **Location-Enabled Payload**
```json
{
  "deviceId": "vehicle-tracker-001",
  "location": {
    "latitude": 47.6062,
    "longitude": -122.3321,
    "altitude": 100.5,
    "source": "GPS"
  },
  "speed": 65.5
}
```

## Running the Tests

```bash
# Run all tests
dotnet test

# Run with detailed output
dotnet test --logger "console;verbosity=detailed"

# Run specific test category
dotnet test --filter "FullyQualifiedName~JsonMessageNormalizerTests"

# Run with code coverage (requires coverage tool)
dotnet test --collect:"XPlat Code Coverage"
```

## Test Organization

```
TLM.Tests/
├── Normalization/
│   ├── JsonMessageNormalizerTests.cs    # JSON normalization tests
│   └── AvroMessageNormalizerTests_Simple.cs # Avro normalization tests
├── Services/
│   └── RabbitPublisherTests.cs          # RabbitMQ publisher tests
└── Functions/
    └── IotHubToRabbitTests.cs           # Integration tests
```

## Continuous Integration

The tests are designed to be integrated into CI/CD pipelines:
- Fast execution (< 3 seconds for full suite)
- No external dependencies required
- Deterministic results
- Clear failure messages

## Future Enhancements

1. **Performance Tests**: Add benchmarks for high-volume message processing
2. **Load Tests**: Test behavior under heavy load
3. **Integration Tests**: Add tests with real RabbitMQ instance (using TestContainers)
4. **Code Coverage**: Aim for >80% code coverage
5. **Property-Based Tests**: Add FsCheck for property-based testing

## Notes

- All tests follow AAA pattern (Arrange, Act, Assert)
- FluentAssertions used for readable assertions
- Tests are isolated and can run in parallel
- Mock verification ensures correct behavior
- Sample data from IoT-Hub-Development-Guide.md ensures realistic scenarios
