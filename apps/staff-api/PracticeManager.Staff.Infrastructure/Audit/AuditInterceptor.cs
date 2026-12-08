using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Domain.Entities;

namespace PracticeManager.Staff.Infrastructure.Audit;

public sealed class AuditInterceptor : SaveChangesInterceptor
{
    private static readonly string[] SecretMarkers = ["password", "token", "secret", "hash", "key"];
    private readonly ICurrentUser _user;
    private readonly TimeProvider _clock;

    public AuditInterceptor(ICurrentUser user, TimeProvider clock)
    {
        _user = user;
        _clock = clock;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        WriteAudit(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        WriteAudit(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void WriteAudit(DbContext? context)
    {
        if (context is null) return;
        var entries = context.ChangeTracker.Entries()
            .Where(e => e.Entity is not AuditLog && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();
        if (entries.Count == 0) return;

        foreach (var entry in entries)
        {
            var action = entry.State switch
            {
                EntityState.Added => "create",
                EntityState.Modified => "update",
                _ => "delete"
            };
            var key = entry.Metadata.FindPrimaryKey();
            var entityId = key is null ? string.Empty : string.Join(",", key.Properties.Select(p => entry.Property(p.Name).CurrentValue));
            context.Set<AuditLog>().Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = _user.UserId,
                UserEmail = _user.Email,
                Role = _user.Role,
                Action = action,
                EntityType = entry.Metadata.GetTableName() ?? entry.Entity.GetType().Name,
                EntityId = entityId,
                OldValuesJson = entry.State == EntityState.Added ? null : Snapshot(entry, false),
                NewValuesJson = entry.State == EntityState.Deleted ? null : Snapshot(entry, true),
                IpAddress = _user.IpAddress,
                UserAgent = _user.UserAgent?[..Math.Min(_user.UserAgent.Length, 512)],
                TraceId = _user.TraceId,
                CreatedAt = _clock.GetUtcNow()
            });
        }
    }

    private static string? Snapshot(EntityEntry entry, bool current)
    {
        var values = new Dictionary<string, object?>();
        foreach (var property in entry.Properties)
        {
            if (SecretMarkers.Any(m => property.Metadata.Name.Contains(m, StringComparison.OrdinalIgnoreCase)))
            {
                values[property.Metadata.Name] = "[скрыто]";
                continue;
            }
            var value = current ? property.CurrentValue : property.OriginalValue;
            values[property.Metadata.Name] = value is string text && text.Length > 2000 ? text[..2000] : value;
        }
        return JsonSerializer.Serialize(values);
    }
}
