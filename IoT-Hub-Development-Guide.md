# Comprehensive Guide: Running and Debugging the IoT Hub Codebase

Based on the analysis of this codebase, this is a .NET-based IoT Hub solution with Azure Functions that processes telemetry data from IoT devices. Here's a comprehensive step-by-step guide:

## 📋 Table of Contents
1. [Project Overview](#project-overview)
2. [Prerequisites](#prerequisites)
3. [Environment Setup](#environment-setup)
4. [Building the Solution](#building-the-solution)
5. [Running Individual Components](#running-individual-components)
6. [Debugging Guide](#debugging-guide)
7. [Testing Strategy](#testing-strategy)
8. [Troubleshooting](#troubleshooting)
9. [Architecture Understanding](#architecture-understanding)

## 🏗️ Project Overview

This IoT Hub solution consists of multiple components:

### Core Azure Functions:
- **TLM.Distributor**: Main distributor for IoT Hub messages
- **TLM.SQLSink**: Stores processed data to SQL database
- **TLM.MosquittoTrigger**: Handles MQTT messages
- **Cumulus.IOT.ConciergeLogging**: Logging service

### Supporting Libraries:
- **Framework**: Core decoding and normalization logic
- **TLM.Data**: Database access layer
- **TLM.DTO**: Data transfer objects
- **Chevron.Common** & **Cumulus.Common**: Shared message types

### Test Applications:
- **AvroClient**: Test client for sending Avro messages
- **TLM.MeasurementFilter.ConsoleDemo**: Console demo application

## 🔧 Prerequisites

### Required Software:
1. **Visual Studio 2019/2022** or **VS Code**
2. **.NET Core 2.1 SDK** (main target framework)
3. **.NET Core 3.1 SDK** (for console demo)
4. **Azure Functions Core Tools v2**
5. **Azure Storage Emulator** or **Azurite**
6. **SQL Server** (local or Azure)

### Azure Services Required:
- Azure IoT Hub
- Azure Service Bus
- Azure Event Hubs
- Azure Cosmos DB
- Azure SQL Database
- Azure Blob Storage

## 🚀 Environment Setup

### Step 1: Install Required Tools

```powershell
# Install Azure Functions Core Tools v2 (required for .NET Core 2.1)
npm install -g azure-functions-core-tools@2

# Verify installation
func --version
```

### Step 2: Install Azure Storage Emulator
Download and install from Microsoft's website or use Azurite:
```powershell
npm install -g azurite
```

### Step 3: Configure Connection Strings

#### For Development (local.settings.json):
Each Azure Function project needs a `local.settings.json` file. The main one is in `TLM.Distributor`:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet",
    "IoTHubConnection": "YOUR_IOT_HUB_CONNECTION_STRING",
    "ServiceBusConnection": "YOUR_SERVICE_BUS_CONNECTION_STRING",
    "SQLConnection": "YOUR_SQL_CONNECTION_STRING",
    "ArchiveConnectionString": "YOUR_STORAGE_CONNECTION_STRING",
    "DeviceLedgerEventHubConnectionString": "YOUR_EVENT_HUB_CONNECTION_STRING"
  }
}
```

#### For Local SQL Server:
```json
"SQLConnection": "Server=(localdb)\\MSSQLLocalDB;Database=IOT_Data;Integrated Security=true;"
```

## 🔨 Building the Solution

### Step 1: Restore NuGet Packages
```powershell
cd c:\wk\IOTHub
dotnet restore TLM.sln
```

### Step 2: Build the Entire Solution
```powershell
dotnet build TLM.sln --configuration Debug
```

### Step 3: Build Individual Projects
```powershell
# Build specific projects
dotnet build TLM.Distributor\TLM.Distributor.csproj
dotnet build TLM.SQLSink\TLM.SQLSink.csproj
dotnet build Framework\Framework.csproj
```

## ▶️ Running Individual Components

### 1. Running the Console Demo Application
```powershell
cd TLM.MeasurementFilter.ConsoleDemo
dotnet run
```

### 2. Running the Avro Test Client
```powershell
cd AvroClient
dotnet run
```

### 3. Running Azure Functions Locally

#### Start Storage Emulator (if using local storage):
```powershell
# Using Azure Storage Emulator
AzureStorageEmulator.exe start

# OR using Azurite
azurite --silent --location c:\azurite --debug c:\azurite\debug.log
```

#### Run the Distributor Function:
```powershell
cd TLM.Distributor
func start --port 7071
```

#### Run the SQL Sink Function:
```powershell
cd TLM.SQLSink
func start --port 7072
```

#### Run Multiple Functions Simultaneously:
Open separate PowerShell windows for each function with different ports.

## 🐛 Debugging Guide

### Visual Studio Debugging

#### Step 1: Set Startup Projects
1. Right-click the solution in Visual Studio
2. Select "Set StartUp Projects"
3. Choose "Multiple startup projects"
4. Set desired projects to "Start"

#### Step 2: Configure Function Debugging
1. Set breakpoints in your function code
2. Ensure `local.settings.json` has correct connection strings
3. Start debugging (F5)

#### Step 3: Debug Azure Functions
1. Install Azure Functions extension for VS Code (if using VS Code)
2. Use F5 to start debugging
3. Functions will run on localhost with specified ports

### VS Code Debugging

#### Launch.json Configuration:
```json
{
  "version": "0.2.0",
  "configurations": [
    {
      "name": "Debug Azure Function",
      "type": "coreclr",
      "request": "launch",
      "program": "func",
      "args": ["start"],
      "cwd": "${workspaceFolder}/TLM.Distributor",
      "stopAtEntry": false,
      "console": "integratedTerminal"
    }
  ]
}
```

### Step-by-Step Debugging Process

#### 1. Debug Data Flow:
```powershell
# Terminal 1: Start Distributor
cd TLM.Distributor
func start --port 7071

# Terminal 2: Start SQL Sink  
cd TLM.SQLSink
func start --port 7072

# Terminal 3: Send test message
cd AvroClient
dotnet run
```

#### 2. Monitor Logs:
- Watch console output in each terminal
- Check Application Insights (if configured)
- Monitor SQL database for inserted records

#### 3. Test Message Flow:
1. **Input**: IoT device sends message to IoT Hub
2. **Distributor**: Processes and routes message
3. **SQL Sink**: Stores processed data
4. **Verification**: Check database for new records

## 🧪 Testing Strategy

### Unit Tests
```powershell
# Run all tests
dotnet test TLM.sln

# Run specific test projects
dotnet test TLM.Distributor.Tests\TLM.Distributor.Tests.csproj
dotnet test TLM.SQLSink.Tests\TLM.SQLSink.Tests.csproj
dotnet test Framework.Tests\Framework.Tests.csproj
```

### Integration Testing
```powershell
# Test with sample data
cd TLM.MeasurementFilter.ConsoleDemo
dotnet run

# Send test messages
cd AvroClient
dotnet run
```

### End-to-End Testing

#### Step 1: Prepare Test Environment
1. Ensure all Azure services are running
2. Configure connection strings
3. Start all required functions

#### Step 2: Send Test Messages
```powershell
# Use AvroClient to send test messages
cd AvroClient
dotnet run
```

#### Step 3: Verify Data Flow
1. Check function logs for message processing
2. Verify data in SQL database
3. Check Service Bus queues
4. Monitor blob storage for archived messages

## 🚨 Troubleshooting

### Common Issues and Solutions

#### 1. Function Not Starting
```powershell
# Check if port is in use
netstat -an | findstr :7071

# Kill process using port (if needed)
taskkill /PID <process_id> /F

# Try different port
func start --port 7073
```

#### 2. Connection String Issues
- Verify all connection strings in `local.settings.json`
- Ensure Azure services are accessible
- Check firewall settings

#### 3. Package Restore Issues
```powershell
# Clear NuGet cache
dotnet nuget locals all --clear

# Restore packages
dotnet restore --force
```

#### 4. Storage Emulator Issues
```powershell
# Reset storage emulator
AzureStorageEmulator.exe clear all
AzureStorageEmulator.exe init
AzureStorageEmulator.exe start
```

### Debugging Tips

#### 1. Enable Detailed Logging
In `host.json`:
```json
{
  "version": "2.0",
  "logging": {
    "logLevel": {
      "default": "Information",
      "Function": "Information"
    }
  }
}
```

#### 2. Monitor Performance
- Use Application Insights for detailed telemetry
- Monitor SQL database performance
- Check Service Bus message processing times

#### 3. Validate Message Format
- Ensure incoming messages match expected schema
- Check Avro serialization/deserialization
- Validate JSON message structure

## 🏛️ Architecture Understanding

### Message Flow:
1. **IoT Device** → **IoT Hub** → **Distributor Function**
2. **Distributor** → **Service Bus Topic** → **SQL Sink Function**
3. **SQL Sink** → **SQL Database**
4. **Distributor** → **Event Hub** (for device ledger)
5. **Distributor** → **Blob Storage** (for archiving)

### Key Components:
- **Decoders**: Process raw device data (TML Protocol B/D)
- **Normalizers**: Convert data to standard format
- **Distributors**: Route messages to appropriate sinks
- **Filters**: Apply business logic to measurements

### Development Workflow:
1. Make code changes
2. Build solution
3. Start required functions
4. Send test messages
5. Verify data processing
6. Debug issues
7. Repeat

## 📝 Quick Start Checklist

### First-Time Setup:
- [ ] Install .NET Core 2.1 and 3.1 SDKs
- [ ] Install Azure Functions Core Tools v2
- [ ] Install Azure Storage Emulator or Azurite
- [ ] Configure connection strings in `local.settings.json`
- [ ] Build the solution: `dotnet build TLM.sln`

### Daily Development:
- [ ] Start storage emulator
- [ ] Start required Azure Functions
- [ ] Run tests: `dotnet test TLM.sln`
- [ ] Send test messages with AvroClient
- [ ] Monitor logs and database

### Before Deployment:
- [ ] Run all unit tests
- [ ] Perform end-to-end testing
- [ ] Validate configuration settings
- [ ] Check Azure service connectivity

---

This guide provides a comprehensive foundation for running and debugging your IoT Hub codebase. Start with the basics (building and running) before moving to more complex debugging scenarios.

**Last Updated**: July 23, 2025
