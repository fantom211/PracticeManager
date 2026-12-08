using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PracticeManager.Api.Contracts;
using PracticeManager.Api.Data;

namespace PracticeManager.Api.Services.ExternalApis;

public sealed class StudentOutboxDispatcher(IServiceScopeFactory scopes, ILogger<StudentOutboxDispatcher> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var client = scope.ServiceProvider.GetRequiredService<TeacherApiClient>();
                var pending = await db.StudentOutboxMessages.Where(m => m.DeliveredAt == null)
                    .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).Take(20).ToListAsync(stoppingToken);
                foreach (var message in pending)
                {
                    if (message.NextAttemptAt > DateTimeOffset.UtcNow) break;
                    message.Attempts++;
                    try
                    {
                        var change = JsonSerializer.Deserialize<StudentChangeEvent>(message.Payload, Json)
                            ?? throw new ExternalApiException("Пустое событие в очереди.");
                        await client.PublishAsync(change, stoppingToken);
                        message.DeliveredAt = DateTimeOffset.UtcNow;
                        message.LastError = null;
                    }
                    catch (ExternalApiException ex)
                    {
                        message.LastError = ex.Message;
                        message.NextAttemptAt = DateTimeOffset.UtcNow.AddSeconds(Math.Min(300, 5 * Math.Pow(2, Math.Min(message.Attempts, 6))));
                        logger.LogWarning("Teacher API delivery deferred for {EventId}: {Error}", message.Id, ex.Message);
                    }
                    await db.SaveChangesAsync(stoppingToken);
                    if (message.DeliveredAt == null) break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Student outbox dispatch failed; messages will be retried."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
