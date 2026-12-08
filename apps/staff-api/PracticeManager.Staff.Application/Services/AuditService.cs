using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Dtos;

namespace PracticeManager.Staff.Application.Services;

public sealed class AuditService : IAuditService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public AuditService(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<PagedResult<object>> ListAsync(Paging paging, IReadOnlyDictionary<string, string?> filters, CancellationToken cancellationToken = default)
    {
        if (!_user.IsAdmin) throw Errors.Forbidden("Журнал аудита доступен только учебной части");
        var query = _db.AuditLogs.AsNoTracking().AsQueryable();
        if (filters.TryGetValue("userId", out var user) && Guid.TryParse(user, out var uid)) query = query.Where(a => a.UserId == uid);
        if (filters.TryGetValue("entityType", out var entity) && !string.IsNullOrWhiteSpace(entity)) query = query.Where(a => a.EntityType == entity);
        if (filters.TryGetValue("entityId", out var entityId) && !string.IsNullOrWhiteSpace(entityId)) query = query.Where(a => a.EntityId == entityId);
        if (filters.TryGetValue("action", out var action) && !string.IsNullOrWhiteSpace(action)) query = query.Where(a => a.Action == action);
        if (filters.TryGetValue("dateFrom", out var from) && DateTimeOffset.TryParse(from, out var df)) query = query.Where(a => a.CreatedAt >= df);
        if (filters.TryGetValue("dateTo", out var to) && DateTimeOffset.TryParse(to, out var dt)) query = query.Where(a => a.CreatedAt <= dt);
        if (!string.IsNullOrWhiteSpace(paging.Search))
            query = query.Where(a => a.UserEmail.Contains(paging.Search) || a.Action.Contains(paging.Search) || a.EntityType.Contains(paging.Search));
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(a => a.CreatedAt).Skip(paging.Skip).Take(paging.Take).Cast<object>().ToListAsync(cancellationToken);
        return new PagedResult<object>(items, Math.Max(paging.Page, 1), paging.Take, total);
    }
}
