using Worker.Application.Ports;

namespace Worker.Infrastructure.Hangfire;

/// <summary>
/// Single, concretely-typed entry point that Hangfire schedules against.
/// Scheduling jobs through the <see cref="IRecurringJob"/> interface directly
/// is unsafe: Hangfire stores the declaring type of the expression, and with
/// multiple <see cref="IRecurringJob"/> registrations the activator resolves the
/// last one for every trigger. Dispatching by <c>JobId</c> guarantees the right
/// job runs.
/// </summary>
public sealed class RecurringJobDispatcher(IEnumerable<IRecurringJob> jobs)
{
    public Task ExecuteAsync(string jobId, CancellationToken cancellationToken)
    {
        IRecurringJob job = jobs.FirstOrDefault(j => j.JobId == jobId)
            ?? throw new InvalidOperationException(
                $"No recurring job is registered with id '{jobId}'.");

        return job.ExecuteAsync(cancellationToken);
    }
}
