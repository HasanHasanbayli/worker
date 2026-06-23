using Worker.Application.Ports;

namespace Worker.Infrastructure.Hangfire;

public class SqlJobStateService(ISqlSessionFactory sqlSessionFactory) : IJobStateService
{
    public async Task<bool> IsActiveAsync(string jobId, CancellationToken cancellationToken)
    {
        await using var sqlSession = await sqlSessionFactory.OpenAsync(cancellationToken);

        const string sql = "SELECT State FROM Hangfire.RecurringJobState WHERE JobId = @JobId";

        var state = await sqlSession.ScalarAsync<bool>(
            sql: sql,
            parameters: [new SqlParameter("@JobId", jobId)],
            cancellationToken: cancellationToken);

        return state;
    }

    public async Task SetActiveAsync(string jobId, bool isActive, CancellationToken cancellationToken)
    {
        await using var sqlSession = await sqlSessionFactory.OpenAsync(cancellationToken);

        const string sql = """
                           UPDATE Hangfire.RecurringJobState
                           SET State = @State,
                               UpdatedAt = SYSUTCDATETIME()
                           WHERE JobId = @JobId;
                           """;

        await sqlSession.ExecuteAsync(
            sql: sql,
            parameters:
            [
                new SqlParameter("@JobId", jobId),
                new SqlParameter("@State", isActive)
            ],
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<JobState>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var sqlSession = await sqlSessionFactory.OpenAsync(cancellationToken);

        const string sql =
            "SELECT JobId, State, UpdatedAt FROM Hangfire.RecurringJobState ORDER BY JobId;";

        var rows = await sqlSession.QueryAsync(sql, cancellationToken: cancellationToken);

        return rows
            .Select(row => new JobState(
                JobId: (string)row["JobId"]!,
                IsActive: (bool)row["State"]!,
                UpdatedAt: (DateTime)row["UpdatedAt"]!))
            .ToList();
    }
}
