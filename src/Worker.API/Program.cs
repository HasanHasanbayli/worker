using Hangfire;
using Hangfire.SqlServer;
using Worker.Application;
using Worker.Application.Ports;
using Worker.Infrastructure;
using Worker.Infrastructure.Hangfire;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
IServiceCollection services = builder.Services;
IConfiguration configuration = builder.Configuration;

services.AddHangfire(config =>
{
    config.SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UseSqlServerStorage(configuration.GetConnectionString("HangfireConnection"),
            new SqlServerStorageOptions
            {
                SchemaName = "Hangfire",
                QueuePollInterval = TimeSpan.FromSeconds(1)
            });
});

services.AddHangfireServer();
services.AddHealthChecks();

// App layers
services.AddWorkerApplication();
services.AddInfrastructure(configuration);

WebApplication app = builder.Build();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = [new HangfireDashboardAuthorizationFilter(app.Environment)]
});

// Register recurring jobs
using (var scope = app.Services.CreateScope())
{
    var manager = scope.ServiceProvider.GetRequiredService<HangfireRecurringJobScheduler>();

    manager.RegisterAll();
}

// Runtime job state management (enable/disable without redeploy)
RouteGroupBuilder jobs = app.MapGroup("/jobs");

jobs.MapGet("/", async (IJobStateService jobStateService, CancellationToken cancellationToken) =>
    Results.Ok(await jobStateService.GetAllAsync(cancellationToken)));

jobs.MapPost("/{jobId}/enable",
    async (string jobId, IJobStateService jobStateService, CancellationToken cancellationToken) =>
    {
        await jobStateService.SetActiveAsync(jobId, true, cancellationToken);
        return Results.NoContent();
    });

jobs.MapPost("/{jobId}/disable",
    async (string jobId, IJobStateService jobStateService, CancellationToken cancellationToken) =>
    {
        await jobStateService.SetActiveAsync(jobId, false, cancellationToken);
        return Results.NoContent();
    });

app.UseHealthChecks("/health");

app.Run();