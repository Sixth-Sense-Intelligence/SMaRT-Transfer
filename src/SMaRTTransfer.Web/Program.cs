using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SMaRTTransfer.Core.Services;
using SMaRTTransfer.Data;
using SMaRTTransfer.Data.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Trace);
// Ensure verbose logs for SchedulerService are always shown (including Trace)
builder.Logging.AddFilter((category, level) =>
    category == typeof(SchedulerService).FullName || level >= LogLevel.Information);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Add Entity Framework
builder.Services.AddDbContext<SmartTransferDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=smart_transfer.db"));

// Add repositories
builder.Services.AddScoped<IConnectionRepository, ConnectionRepository>();
builder.Services.AddScoped<ITransferJobRepository, TransferJobRepository>();
builder.Services.AddScoped<ITransferLogRepository, TransferLogRepository>();

// Add core services
builder.Services.AddScoped<IFileSystemClient, FileSystemClient>();
builder.Services.AddScoped<ISftpClient, SftpClientWrapper>();
builder.Services.AddScoped<ITransferService, TransferService>();
builder.Services.AddScoped<ITransferLogService, TransferLogService>();

// Add hosted services
builder.Services.AddHostedService<FileWatcherService>();
builder.Services.AddHostedService<SchedulerService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

// Serve static files (for UI)
app.UseStaticFiles();

app.UseRouting();

app.MapControllers();

// Default route to serve the UI
app.MapFallbackToFile("index.html");

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<SmartTransferDbContext>();
    dbContext.Database.EnsureCreated();
}

app.Run();
