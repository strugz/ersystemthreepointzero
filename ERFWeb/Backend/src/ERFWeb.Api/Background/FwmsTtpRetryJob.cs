using ERFWeb.Infrastructure.Support;
using Microsoft.Extensions.Options;

namespace ERFWeb.Api.Background;

/// <summary>
/// Once an hour, sends again the closed concerns FWMS did not record (no answer, 401 or 5xx), for three days after
/// the close. Off while <c>FwmsTtp</c> is not set up. FWMS answers a repeated reference with the same TTP, so a
/// retry never makes a second one.
/// </summary>
public sealed class FwmsTtpRetryJob(
    IServiceScopeFactory scopes,
    IOptions<FwmsTtpOptions> options,
    ILogger<FwmsTtpRetryJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.IsConfigured)
        {
            logger.LogInformation("FWMS TTP retries are off (FwmsTtp:Url and FwmsTtp:ApiKey are not set).");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var tried = await scope.ServiceProvider.GetRequiredService<FwmsTtpSender>().RetryDueAsync(ct);
            if (tried > 0)
            {
                logger.LogInformation("FWMS TTP retry run: {Tried} concern(s) sent again.", tried);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "FWMS TTP retry run failed; the next run goes ahead in an hour.");
        }
    }
}
