namespace Worker.Application.Ports;

public interface IJobStateService
{
    Task<bool> IsActiveAsync(string jobId, CancellationToken cancellationToken);

    Task SetActiveAsync(string jobId, bool isActive, CancellationToken cancellationToken);

    Task<IReadOnlyList<JobState>> GetAllAsync(CancellationToken cancellationToken);
}

public sealed record JobState(string JobId, bool IsActive, DateTime UpdatedAt);
