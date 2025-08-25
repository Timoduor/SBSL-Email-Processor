using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.ViewModels;

using TickerQ.Utilities.Base;
using TickerQ.Utilities.Enums;

namespace SBSL.EmailFilesProcessor.TickerJobs.System;

public class LogsCleanupJob
{
    private readonly IServiceScopeFactory ServiceScopeFactory;

    public LogsCleanupJob(IServiceScopeFactory serviceScopeFactory)
    {
        ServiceScopeFactory = serviceScopeFactory;
    }

    [TickerFunction(functionName: "LogsCleanupExecutor", cronExpression: "0 */4 * * *", TickerTaskPriority.Low)]//run 6 times a day
    public async Task Execute()
    {
        // Implementation for log cleanup
        using (IServiceScope scope = ServiceScopeFactory.CreateScope())
        {
            ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            int archiveAfterDays = Convert.ToInt32((await dbContext.Configurations.FirstOrDefaultAsync(b => b.Key == nameof(AppSetting.ArchiveAgeInDays)))
                ?.Value);

            dbContext.Logs.RemoveRange(dbContext.Logs.Where(l => l.Timestamp < DateTime.UtcNow.AddDays(-archiveAfterDays)));

            _ = await dbContext.SaveChangesAsync();
        }
    }
}