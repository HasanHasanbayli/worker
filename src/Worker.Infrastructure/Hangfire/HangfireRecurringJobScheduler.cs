using Hangfire;
using Microsoft.Extensions.Configuration;
using Worker.Application.Ports;

namespace Worker.Infrastructure.Hangfire;

public class HangfireRecurringJobScheduler(
    IEnumerable<IRecurringJob> jobs,
    IConfiguration configuration)
{
    public void RegisterAll()
    {
        TimeZoneInfo timeZone = ResolveTimeZone();

        foreach (IRecurringJob job in jobs)
        {
            string[] crons = job.Cron;

            for (int index = 0; index < crons.Length; index++)
            {
                string recurringJobId = crons.Length == 1
                    ? job.JobId
                    : $"{job.JobId}:{index}";

                // Captured in a local so the value is baked into the job arguments
                // rather than re-read from the loop variable at execution time.
                string dispatchJobId = job.JobId;

                RecurringJob.AddOrUpdate<RecurringJobDispatcher>(
                    recurringJobId: recurringJobId,
                    methodCall: dispatcher => dispatcher.ExecuteAsync(dispatchJobId, CancellationToken.None),
                    cronExpression: crons[index],
                    options: new RecurringJobOptions
                    {
                        TimeZone = timeZone
                    }
                );
            }
        }
    }

    private TimeZoneInfo ResolveTimeZone()
    {
        string? timeZoneId = configuration["Hangfire:TimeZoneId"];

        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
