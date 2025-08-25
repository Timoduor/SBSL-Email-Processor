using System.Diagnostics;

using TickerQ.Utilities.Base;
using TickerQ.Utilities.Enums;

namespace SBSL.EmailFilesProcessor.TickerJobs.System;

public class HeartbeatJob
{
    public CancellationToken CancellationToken { get; set; }

    private ILogger<HeartbeatJob> HeartBeatLogger { get; }

    public HeartbeatJob(ILogger<HeartbeatJob> heartBeatLogger)
    {
        HeartBeatLogger = heartBeatLogger;
    }

    [TickerFunction(functionName: "HeartbeatTimeTickerJob", TickerTaskPriority.LongRunning)]
    public async Task ExecuteTimeTickerAsync()
    {
        Console.WriteLine($"Time Ticker Heartbeat at {DateTime.UtcNow}");
        Debug.WriteLine($"Time Ticker Heartbeat at {DateTime.UtcNow}");

        HeartBeatLogger.LogInformation($"Time Ticker Heartbeat at {DateTime.UtcNow}");

    }

    [TickerFunction(functionName: "HeartbeatCronTickerJob", TickerTaskPriority.LongRunning)]
    public async Task ExecuteCronTickerAsync()
    {
        Console.WriteLine($"Cron Ticker Heartbeat at {DateTime.UtcNow}");
        Debug.WriteLine($"Cron Ticker Heartbeat at {DateTime.UtcNow}");

        HeartBeatLogger.LogInformation($"Cron Ticker Heartbeat at {DateTime.UtcNow}");
    }
}