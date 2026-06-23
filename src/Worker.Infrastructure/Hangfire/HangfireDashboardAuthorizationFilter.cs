using Hangfire.Dashboard;
using Microsoft.Extensions.Hosting;

namespace Worker.Infrastructure.Hangfire;

/// <summary>
/// Restricts access to the Hangfire dashboard. By default the dashboard is only
/// reachable in the Development environment; wire up real authentication before
/// exposing it anywhere else.
/// </summary>
public sealed class HangfireDashboardAuthorizationFilter(IHostEnvironment environment)
    : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        return environment.IsDevelopment();
    }
}
