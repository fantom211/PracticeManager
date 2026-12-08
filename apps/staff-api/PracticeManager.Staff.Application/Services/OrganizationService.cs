using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Dtos;
using PracticeManager.Staff.Application.Json;
using PracticeManager.Staff.Application.Validation;
using PracticeManager.Staff.Domain.Entities;
using PracticeManager.Staff.Domain.Enums;

namespace PracticeManager.Staff.Application.Services;

public sealed class OrganizationService : IOrganizationService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public OrganizationService(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    private IQueryable<Guid> VisibleIds()
    {
        if (_user.IsAdmin) return _db.Organizations.Select(o => o.Id);
        return _db.PracticeParticipants.Where(p => p.OrganizationId != null)
            .Join(_db.Practices.Where(p => p.TeacherId == _user.TeacherId),
                p => p.PracticeId, p => p.Id, (p, _) => p.OrganizationId!.Value).Distinct();
    }

    public async Task<PagedResult<object>> ListAsync(Paging paging, IReadOnlyDictionary<string, string?> filters, CancellationToken cancellationToken = default)
    {
        var visible = VisibleIds();
        var query = _db.Organizations.AsNoTracking().Where(o => visible.Contains(o.Id));
        if (filters.TryGetValue("hasActiveContract", out var active) && bool.TryParse(active, out var flag))
            query = flag
                ? query.Where(o => _db.Contracts.Any(c => c.OrganizationId == o.Id && c.Status == ContractStatus.active))
                : query.Where(o => !_db.Contracts.Any(c => c.OrganizationId == o.Id && c.Status == ContractStatus.active));
        if (!string.IsNullOrWhiteSpace(paging.Search))
            query = query.Where(o => o.Name.Contains(paging.Search) || (o.Inn != null && o.Inn.Contains(paging.Search)));
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(o => o.Name).Skip(paging.Skip).Take(paging.Take).Cast<object>().ToListAsync(cancellationToken);
        return new PagedResult<object>(items, Math.Max(paging.Page, 1), paging.Take, total);
    }

    public async Task<object> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!await VisibleIds().AnyAsync(x => x == id, cancellationToken))
            throw Errors.NotFound("Организация не найдена");

        var organization = await _db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
                           ?? throw Errors.NotFound("Организация не найдена");
        var contracts = await _db.Contracts.AsNoTracking().Where(c => c.OrganizationId == id).ToListAsync(cancellationToken);
        var practiceIds = await _db.PracticeParticipants.AsNoTracking()
            .Where(p => p.OrganizationId == id).Select(p => p.PracticeId).Distinct().ToListAsync(cancellationToken);
        var practices = await _db.Practices.AsNoTracking().Where(p => practiceIds.Contains(p.Id)).ToListAsync(cancellationToken);
        var studentIds = await _db.PracticeParticipants.AsNoTracking().Where(p => p.OrganizationId == id)
            .Select(p => p.StudentId).Distinct().ToListAsync(cancellationToken);
        var students = await _db.Students.AsNoTracking().Where(s => studentIds.Contains(s.Id))
            .Select(s => new { s.Id, fullName = s.LastName + " " + s.FirstName + " " + s.MiddleName, s.GroupId }).ToListAsync(cancellationToken);
        return new
        {
            organization,
            contracts,
            practices,
            students,
            contactPersons = new[]
            {
                new { name = organization.ContactPerson, position = organization.ContactPersonPosition, phone = organization.ContactPersonPhone },
                new { name = organization.DirectorFullName, position = organization.DirectorPosition, phone = (string?)null }
            }.Where(x => !string.IsNullOrWhiteSpace(x.name)).ToArray()
        };
    }

    public async Task<object> CreateAsync(JsonElement body, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var organization = new Organization { Id = Guid.NewGuid() };
        JsonMapper.Apply(body, organization, "Id");
        Validate(organization);
        _db.Organizations.Add(organization);
        await _db.SaveChangesAsync(cancellationToken);
        return organization;
    }

    public async Task<object> UpdateAsync(Guid id, JsonElement body, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var organization = await _db.Organizations.FindAsync([id], cancellationToken) ?? throw Errors.NotFound("Организация не найдена");
        JsonMapper.Apply(body, organization, "Id");
        Validate(organization);
        await _db.SaveChangesAsync(cancellationToken);
        return organization;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var organization = await _db.Organizations.FindAsync([id], cancellationToken) ?? throw Errors.NotFound("Организация не найдена");
        if (await _db.Contracts.AnyAsync(c => c.OrganizationId == id, cancellationToken)
            || await _db.PracticeParticipants.AnyAsync(p => p.OrganizationId == id, cancellationToken))
            throw Errors.Conflict("Нельзя удалить организацию: она связана с договорами или практиками");
        _db.Organizations.Remove(organization);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<object>> WithoutActiveContractAsync(Paging paging, CancellationToken cancellationToken = default)
    {
        var active = _db.Contracts.Where(c => c.Status == ContractStatus.active).Select(c => c.OrganizationId);
        var visible = VisibleIds();
        var query = _db.Organizations.AsNoTracking().Where(o => visible.Contains(o.Id) && !active.Contains(o.Id)
            && _db.PracticeParticipants.Any(p => p.OrganizationId == o.Id));
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(o => o.Name).Skip(paging.Skip).Take(paging.Take).Cast<object>().ToListAsync(cancellationToken);
        return new PagedResult<object>(items, Math.Max(paging.Page, 1), paging.Take, total);
    }

    private static void Validate(Organization organization)
    {
        if (string.IsNullOrWhiteSpace(organization.Name))
            throw Errors.BadRequest("Укажите наименование организации");
        var errors = new Dictionary<string, string[]>();
        if (!string.IsNullOrWhiteSpace(organization.Inn) && !RussianValidators.IsInn(organization.Inn))
            errors["inn"] = ["ИНН должен содержать 10 или 12 цифр и корректную контрольную сумму"];
        if (!string.IsNullOrWhiteSpace(organization.Kpp) && !RussianValidators.IsKpp(organization.Kpp))
            errors["kpp"] = ["КПП должен содержать 9 цифр"];
        if (!string.IsNullOrWhiteSpace(organization.Ogrn) && !RussianValidators.IsOgrn(organization.Ogrn))
            errors["ogrn"] = ["ОГРН должен содержать 13 или 15 цифр и корректную контрольную сумму"];
        if (errors.Count > 0) throw Errors.BadRequest("Некорректные реквизиты организации", errors);
    }

    private void RequireAdmin()
    {
        if (!_user.IsAdmin) throw Errors.Forbidden("Операция доступна только учебной части");
    }
}
