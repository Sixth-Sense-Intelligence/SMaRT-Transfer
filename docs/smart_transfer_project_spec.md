# SMaRT Transfer - Project Specification

## Project Overview

SMaRT Transfer is a lightweight, enterprise-grade file transfer application designed to automate data movement from client premises to SFTP servers. Built as a .NET Core CLI application, it provides a web-based management interface while running as a background service.

## Project Deliverables

### 1. Core Application Components
- **CLI Application**: Main executable with service capabilities
- **Web Interface**: Responsive web UI accessible on port 9876
- **REST API**: Backend services for configuration and monitoring
- **Configuration Management**: JSON-based configuration with hot-reload
- **Logging System**: Structured logging with multiple output formats
- **Documentation**: User manual, API documentation, and deployment guides

### 2. Supported Data Sources
- **PostgreSQL Database**: Query-based data extraction
- **File System**: File monitoring and batch transfers
- **Future-ready architecture** for additional source types

### 3. Transfer Capabilities
- **SFTP Destinations**: Secure file transfer with authentication
- **Scheduling Options**: Daily, weekly, monthly, and file-watch triggers
- **File Naming**: Parameterized naming with date/time variables
- **Error Handling**: Retry mechanisms and failure notifications
- **Memory Efficiency**: Streaming transfers for large datasets

## Technical Requirements

### System Requirements
- **.NET Core 8.0** or higher
- **Operating System**: Windows 10/11, Linux (Ubuntu 20.04+), macOS 10.15+
- **Memory**: Minimum 512MB RAM, recommended 1GB+
- **Disk Space**: 100MB for application, additional space for temporary files
- **Network**: Outbound HTTPS (443) and SFTP (22/custom) access

### Architecture Requirements

#### 1. Application Structure
```
SMaRTTransfer/
├── src/
│   ├── SMaRTTransfer.CLI/           # Main CLI application
│   ├── SMaRTTransfer.Core/          # Business logic and services
│   ├── SMaRTTransfer.Data/          # Data access and models
│   ├── SMaRTTransfer.Web/           # Web API and static files
│   └── SMaRTTransfer.Tests/         # Unit and integration tests
├── docs/                            # Documentation
├── scripts/                         # Deployment and service scripts
└── config/                          # Configuration templates
```

#### 2. Technology Stack
- **Framework**: .NET Core 8.0
- **Web Framework**: ASP.NET Core (Minimal APIs)
- **Database**: SQLite (embedded configuration storage)
- **SFTP Client**: SSH.NET library
- **PostgreSQL Client**: Npgsql
- **Scheduling**: Quartz.NET
- **Logging**: Serilog
- **Serialization**: System.Text.Json
- **Frontend**: HTML5, CSS3, JavaScript (no frameworks)

#### 3. Memory Management Strategy
- **Streaming**: Use IAsyncEnumerable for large datasets
- **Disposable Pattern**: Proper disposal of database connections and file handles
- **Buffer Management**: Configurable buffer sizes for file operations
- **Garbage Collection**: Explicit GC calls after large operations
- **Connection Pooling**: Reuse database connections efficiently

### Performance Requirements
- **Concurrent Transfers**: Support up to 10 simultaneous transfers
- **Memory Usage**: Maximum 200MB per active transfer
- **Transfer Speed**: Minimum 10MB/s on gigabit networks
- **Startup Time**: Application ready in under 10 seconds
- **Response Time**: Web UI responses under 1 second

### Security Requirements
- **SFTP Authentication**: Support for password and key-based authentication
- **Configuration Encryption**: Sensitive data encrypted at rest
- **Web Interface**: Basic authentication for management interface
- **Network Security**: HTTPS for web interface, secure SFTP transfers
- **Audit Logging**: All transfer activities logged with timestamps

## Implementation Details

### 1. Core Architecture

#### Main CLI Application (`Program.cs`)
```csharp
public class Program
{
    public static async Task Main(string[] args)
    {
        var host = CreateHostBuilder(args).Build();
        
        // Handle CLI commands or run as service
        if (args.Length > 0)
        {
            await HandleCliCommands(args, host.Services);
        }
        else
        {
            await host.RunAsync();
        }
    }
    
    private static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .UseWindowsService()
            .UseSystemd()
            .ConfigureServices(ConfigureServices)
            .UseSerilog();
}
```

#### Service Registration
```csharp
private static void ConfigureServices(IServiceCollection services)
{
    // Core services
    services.AddSingleton<ITransferService, TransferService>();
    services.AddSingleton<ISchedulerService, QuartzSchedulerService>();
    services.AddSingleton<IConfigurationService, ConfigurationService>();
    
    // Data access
    services.AddSingleton<ITransferJobRepository, TransferJobRepository>();
    services.AddSingleton<IConnectionRepository, ConnectionRepository>();
    
    // External clients
    services.AddTransient<ISftpClient, SftpClientWrapper>();
    services.AddTransient<IPostgreSqlClient, PostgreSqlClient>();
    services.AddTransient<IFileSystemClient, FileSystemClient>();
    
    // Web API
    services.AddControllers();
    services.AddSignalR(); // For real-time updates
}
```

### 2. Data Models

#### Transfer Job Model
```csharp
public class TransferJob
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public SourceType SourceType { get; set; }
    public Guid SourceConnectionId { get; set; }
    public Guid DestinationConnectionId { get; set; }
    public string Query { get; set; } // For database sources
    public string FilePattern { get; set; } // For file sources
    public string DestinationFileName { get; set; }
    public ScheduleType ScheduleType { get; set; }
    public string CronExpression { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastRunAt { get; set; }
    public TransferStatus LastRunStatus { get; set; }
    public string LastErrorMessage { get; set; }
    public TransferStatistics Statistics { get; set; }
}

public enum SourceType
{
    PostgreSQL,
    FileSystem
}

public enum ScheduleType
{
    Manual,
    Daily,
    Weekly,
    Monthly,
    WatchForChanges
}

public enum TransferStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Cancelled
}
```

#### Connection Models
```csharp
public abstract class ConnectionBase
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public ConnectionType Type { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
}

public class PostgreSqlConnection : ConnectionBase
{
    public string Host { get; set; }
    public int Port { get; set; } = 5432;
    public string Database { get; set; }
    public string Username { get; set; }
    public string Password { get; set; } // Encrypted
    public string ConnectionString => BuildConnectionString();
}

public class SftpConnection : ConnectionBase
{
    public string Host { get; set; }
    public int Port { get; set; } = 22;
    public string Username { get; set; }
    public string Password { get; set; } // Encrypted
    public string PrivateKeyPath { get; set; }
    public string RemoteBasePath { get; set; }
}

public class FileSystemConnection : ConnectionBase
{
    public string BasePath { get; set; }
    public string FilePattern { get; set; }
    public bool IncludeSubdirectories { get; set; }
}
```

### 3. Core Services Implementation

#### Transfer Service
```csharp
public interface ITransferService
{
    Task<TransferResult> ExecuteTransferAsync(TransferJob job, CancellationToken cancellationToken = default);
    Task<bool> TestConnectionAsync(Guid connectionId);
    IAsyncEnumerable<TransferLogEntry> GetTransferLogsAsync(Guid? jobId = null);
}

public class TransferService : ITransferService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TransferService> _logger;
    private readonly SemaphoreSlim _concurrencySemaphore;

    public TransferService(IServiceProvider serviceProvider, ILogger<TransferService> logger, IConfiguration config)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        var maxConcurrency = config.GetValue<int>("Transfer:MaxConcurrency", 5);
        _concurrencySemaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
    }

    public async Task<TransferResult> ExecuteTransferAsync(TransferJob job, CancellationToken cancellationToken = default)
    {
        await _concurrencySemaphore.WaitAsync(cancellationToken);
        
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var result = new TransferResult { JobId = job.Id, StartTime = DateTime.UtcNow };
            
            _logger.LogInformation("Starting transfer job {JobName} ({JobId})", job.Name, job.Id);
            
            // Get source and destination connections
            var sourceConn = await GetConnectionAsync(job.SourceConnectionId, scope.ServiceProvider);
            var destConn = await GetConnectionAsync(job.DestinationConnectionId, scope.ServiceProvider);
            
            // Execute transfer based on source type
            switch (job.SourceType)
            {
                case SourceType.PostgreSQL:
                    result = await ExecuteDatabaseTransferAsync(job, sourceConn, destConn, cancellationToken);
                    break;
                case SourceType.FileSystem:
                    result = await ExecuteFileTransferAsync(job, sourceConn, destConn, cancellationToken);
                    break;
                default:
                    throw new NotSupportedException($"Source type {job.SourceType} is not supported");
            }
            
            result.EndTime = DateTime.UtcNow;
            result.Duration = result.EndTime - result.StartTime;
            
            _logger.LogInformation("Completed transfer job {JobName} in {Duration}", 
                job.Name, result.Duration);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Transfer job {JobName} failed", job.Name);
            throw;
        }
        finally
        {
            _concurrencySemaphore.Release();
            
            // Force garbage collection after transfer
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }
}
```

#### Memory-Efficient Database Transfer
```csharp
private async Task<TransferResult> ExecuteDatabaseTransferAsync(
    TransferJob job, 
    PostgreSqlConnection source, 
    SftpConnection destination, 
    CancellationToken cancellationToken)
{
    var result = new TransferResult();
    var tempFilePath = Path.GetTempFileName();
    
    try
    {
        // Stream data from database to temporary file
        using var connection = new NpgsqlConnection(source.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        
        using var command = new NpgsqlCommand(job.Query, connection);
        using var reader = await command.ExecuteReaderAsync(cancellationToken);
        
        // Use streaming to write CSV without loading all data into memory
        using var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 65536);
        using var writer = new StreamWriter(fileStream, Encoding.UTF8, bufferSize: 65536);
        
        // Write CSV header
        var columnNames = Enumerable.Range(0, reader.FieldCount)
            .Select(reader.GetName);
        await writer.WriteLineAsync(string.Join(",", columnNames));
        
        long recordCount = 0;
        var buffer = new StringBuilder(1024);
        
        while (await reader.ReadAsync(cancellationToken))
        {
            buffer.Clear();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                if (i > 0) buffer.Append(',');
                
                var value = reader.GetValue(i);
                if (value != DBNull.Value)
                {
                    var stringValue = value.ToString();
                    if (stringValue.Contains(',') || stringValue.Contains('"') || stringValue.Contains('\n'))
                    {
                        buffer.Append('"').Append(stringValue.Replace("\"", "\"\"")).Append('"');
                    }
                    else
                    {
                        buffer.Append(stringValue);
                    }
                }
            }
            
            await writer.WriteLineAsync(buffer.ToString());
            recordCount++;
            
            // Periodic memory cleanup for large datasets
            if (recordCount % 10000 == 0)
            {
                await writer.FlushAsync();
                if (recordCount % 100000 == 0)
                {
                    GC.Collect(0, GCCollectionMode.Optimized);
                }
            }
        }
        
        await writer.FlushAsync();
        result.RecordsTransferred = recordCount;
        
        // Upload file to SFTP
        var fileName = ProcessFileNameTemplate(job.DestinationFileName);
        await UploadToSftpAsync(tempFilePath, fileName, destination, cancellationToken);
        
        result.Status = TransferStatus.Completed;
        result.FileSizeBytes = new FileInfo(tempFilePath).Length;
        
        return result;
    }
    finally
    {
        // Clean up temporary file
        if (File.Exists(tempFilePath))
        {
            File.Delete(tempFilePath);
        }
    }
}
```

#### SFTP Upload with Memory Management
```csharp
private async Task UploadToSftpAsync(string localFilePath, string remoteFileName, 
    SftpConnection connection, CancellationToken cancellationToken)
{
    using var sftpClient = new SftpClient(connection.Host, connection.Port, 
        connection.Username, connection.Password);
    
    await Task.Run(() => sftpClient.Connect(), cancellationToken);
    
    try
    {
        var remotePath = Path.Combine(connection.RemoteBasePath, remoteFileName)
            .Replace('\\', '/'); // Ensure Unix-style path separators
        
        using var fileStream = new FileStream(localFilePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1048576);
        
        sftpClient.UploadFile(fileStream, remotePath, canOverride: true, 
            uploadCallback: (uploaded) =>
            {
                // Progress callback could be used for UI updates
                var progress = (double)uploaded / fileStream.Length * 100;
                _logger.LogDebug("Upload progress: {Progress:F2}%", progress);
            });
    }
    finally
    {
        if (sftpClient.IsConnected)
        {
            sftpClient.Disconnect();
        }
    }
}
```

### 4. Web API Implementation

#### Transfer Jobs API
```csharp
[ApiController]
[Route("api/transfer-jobs")]
public class TransferJobsController : ControllerBase
{
    private readonly ITransferJobRepository _repository;
    private readonly ITransferService _transferService;
    private readonly ISchedulerService _schedulerService;

    [HttpGet]
    public async Task<ActionResult<List<TransferJob>>> GetTransferJobs()
    {
        var jobs = await _repository.GetAllAsync();
        return Ok(jobs);
    }

    [HttpPost]
    public async Task<ActionResult<TransferJob>> CreateTransferJob([FromBody] CreateTransferJobRequest request)
    {
        var job = new TransferJob
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            SourceType = request.SourceType,
            SourceConnectionId = request.SourceConnectionId,
            DestinationConnectionId = request.DestinationConnectionId,
            Query = request.Query,
            FilePattern = request.FilePattern,
            DestinationFileName = request.DestinationFileName,
            ScheduleType = request.ScheduleType,
            CronExpression = request.CronExpression,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.CreateAsync(job);
        
        if (job.ScheduleType != ScheduleType.Manual)
        {
            await _schedulerService.ScheduleJobAsync(job);
        }

        return CreatedAtAction(nameof(GetTransferJob), new { id = job.Id }, job);
    }

    [HttpPost("{id}/execute")]
    public async Task<ActionResult> ExecuteTransferJob(Guid id)
    {
        var job = await _repository.GetByIdAsync(id);
        if (job == null)
        {
            return NotFound();
        }

        // Execute in background
        _ = Task.Run(async () =>
        {
            try
            {
                await _transferService.ExecuteTransferAsync(job);
            }
            catch (Exception ex)
            {
                // Log error - execution result will be stored in job status
                _logger.LogError(ex, "Background execution of job {JobId} failed", id);
            }
        });

        return Accepted();
    }
}
```

#### Real-time Updates with SignalR
```csharp
[Route("api/logs")]
public class LogsController : ControllerBase
{
    private readonly ITransferService _transferService;
    private readonly IHubContext<LogsHub> _hubContext;

    [HttpGet]
    public async IAsyncEnumerable<TransferLogEntry> GetLogs([FromQuery] Guid? jobId = null)
    {
        await foreach (var logEntry in _transferService.GetTransferLogsAsync(jobId))
        {
            yield return logEntry;
        }
    }
}

public class LogsHub : Hub
{
    public async Task JoinGroup(string groupName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
    }
}
```

### 5. Configuration Management

#### Application Settings (`appsettings.json`)
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "Transfer": {
    "MaxConcurrency": 5,
    "TimeoutMinutes": 30,
    "RetryAttempts": 3,
    "RetryDelaySeconds": 30,
    "TempDirectory": "./temp",
    "BufferSizeKB": 64
  },
  "Web": {
    "Port": 9876,
    "EnableHttps": false,
    "CorsOrigins": ["http://localhost:9876"]
  },
  "Database": {
    "ConnectionString": "Data Source=smart_transfer.db",
    "EnableSensitiveDataLogging": false
  },
  "Serilog": {
    "MinimumLevel": "Information",
    "WriteTo": [
      {
        "Name": "Console"
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/smart-transfer-.txt",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30,
          "fileSizeLimitBytes": 10485760,
          "rollOnFileSizeLimit": true
        }
      }
    ]
  }
}
```

### 6. Deployment and Service Installation

#### Windows Service Installation Script (`install-service.ps1`)
```powershell
$serviceName = "SMaRTTransfer"
$serviceDisplayName = "SMaRT Transfer Service"
$serviceDescription = "Automated file transfer service for SMaRT system"
$executablePath = (Get-Location).Path + "\SMaRTTransfer.exe"

# Stop service if running
if (Get-Service $serviceName -ErrorAction SilentlyContinue) {
    Stop-Service $serviceName
    sc.exe delete $serviceName
}

# Create service
sc.exe create $serviceName binPath=$executablePath DisplayName="$serviceDisplayName" start=auto
sc.exe description $serviceName "$serviceDescription"

# Start service
Start-Service $serviceName

Write-Host "SMaRT Transfer service installed and started successfully"
Write-Host "Web interface will be available at http://localhost:9876"
```

#### Linux Systemd Service (`smart-transfer.service`)
```ini
[Unit]
Description=SMaRT Transfer Service
After=network.target

[Service]
Type=notify
ExecStart=/opt/smart-transfer/SMaRTTransfer
WorkingDirectory=/opt/smart-transfer
User=smart-transfer
Group=smart-transfer
Restart=always
RestartSec=10
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false

[Install]
WantedBy=multi-user.target
```

### 7. Testing Strategy

#### Unit Tests Structure
```csharp
[TestClass]
public class TransferServiceTests
{
    private Mock<IServiceProvider> _serviceProvider;
    private Mock<ILogger<TransferService>> _logger;
    private TransferService _transferService;

    [TestInitialize]
    public void Setup()
    {
        _serviceProvider = new Mock<IServiceProvider>();
        _logger = new Mock<ILogger<TransferService>>();
        
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                {"Transfer:MaxConcurrency", "2"}
            })
            .Build();
            
        _transferService = new TransferService(_serviceProvider.Object, _logger.Object, config);
    }

    [TestMethod]
    public async Task ExecuteTransferAsync_PostgreSQLSource_CompletesSuccessfully()
    {
        // Arrange
        var job = CreateTestTransferJob(SourceType.PostgreSQL);
        // ... setup mocks
        
        // Act
        var result = await _transferService.ExecuteTransferAsync(job);
        
        // Assert
        Assert.AreEqual(TransferStatus.Completed, result.Status);
        Assert.IsTrue(result.RecordsTransferred > 0);
    }
}
```

### 8. Performance Monitoring

#### Memory Usage Tracking
```csharp
public class PerformanceMonitor : IHostedService
{
    private readonly ILogger<PerformanceMonitor> _logger;
    private readonly Timer _timer;

    public PerformanceMonitor(ILogger<PerformanceMonitor> logger)
    {
        _logger = logger;
        _timer = new Timer(CheckMemoryUsage, null, TimeSpan.Zero, TimeSpan.FromMinutes(5));
    }

    private void CheckMemoryUsage(object state)
    {
        var process = Process.GetCurrentProcess();
        var memoryMB = process.WorkingSet64 / 1024 / 1024;
        
        _logger.LogInformation("Current memory usage: {MemoryMB} MB", memoryMB);
        
        if (memoryMB > 500) // Alert threshold
        {
            _logger.LogWarning("High memory usage detected: {MemoryMB} MB", memoryMB);
            GC.Collect();
        }
    }
}
```

## Development Timeline

### Phase 1: Core Infrastructure (2 weeks)
- Project setup and architecture
- Basic CLI application with service capabilities
- Configuration management system
- Logging infrastructure
- Basic web API structure

### Phase 2: Data Access Layer (1 week)
- SQLite database setup
- Repository pattern implementation
- Connection management
- Basic CRUD operations

### Phase 3: Transfer Engine (2 weeks)
- PostgreSQL data extraction with streaming
- File system monitoring
- SFTP upload functionality
- Memory-efficient processing
- Error handling and retry logic

### Phase 4: Scheduling System (1 week)
- Quartz.NET integration
- Job scheduling and management
- Cron expression support
- File watching implementation

### Phase 5: Web Interface (1 week)
- Static file serving
- REST API completion
- Real-time updates with SignalR
- Frontend integration

### Phase 6: Testing and Polish (1 week)
- Unit test implementation
- Integration testing
- Performance optimization
- Documentation completion
- Deployment scripts

## Maintenance and Support

### Logging and Monitoring
- Structured logging with Serilog
- Performance counters
- Health check endpoints
- Error alerting mechanisms

### Configuration Management
- Hot-reload configuration changes
- Environment-specific settings
- Encrypted sensitive data storage
- Configuration validation

### Updates and Patches
- Self-updating mechanism consideration
- Backward compatibility maintenance
- Database migration support
- Configuration schema versioning

This specification provides a comprehensive foundation for developing SMaRT Transfer as a production-ready, enterprise-grade file transfer solution with efficient memory management and robust error handling capabilities.