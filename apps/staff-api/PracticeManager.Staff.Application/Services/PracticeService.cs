using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Dtos;
using PracticeManager.Staff.Application.Json;
using PracticeManager.Staff.Domain.Constants;
using PracticeManager.Staff.Domain.Entities;
using PracticeManager.Staff.Domain.Enums;

namespace PracticeManager.Staff.Application.Services;

public sealed class PracticeService : IPracticeService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly TimeProvider _clock;

    public PracticeService(IAppDbContext db, ICurrentUser user, TimeProvider clock)
    {
        _db = db;
        _user = user;
        _clock = clock;
    }

    private IQueryable<Practice> Scoped()
        => _user.IsAdmin ? _db.Practices : _db.Practices.Where(p => p.TeacherId == _user.TeacherId);

    private async Task<Practice> ScopedPracticeAsync(Guid id, CancellationToken ct)
        => await Scoped().FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw Errors.NotFound("Практика не найдена");

    private async Task<PracticeParticipant> ScopedParticipantAsync(Guid id, CancellationToken ct)
        => await (from participant in _db.PracticeParticipants
                  join practice in Scoped() on participant.PracticeId equals practice.Id
                  where participant.Id == id
                  select participant).FirstOrDefaultAsync(ct)
           ?? throw Errors.NotFound("Участник практики не найден");

    public async Task<PagedResult<object>> ListAsync(Paging paging, IReadOnlyDictionary<string, string?> filters, CancellationToken cancellationToken = default)
    {
        var query = Scoped().AsNoTracking().AsQueryable();
        if (filters.TryGetValue("academicYear", out var year) && !string.IsNullOrWhiteSpace(year)) query = query.Where(p => p.AcademicYear == year);
        if (filters.TryGetValue("groupId", out var group) && Guid.TryParse(group, out var gid)) query = query.Where(p => p.GroupId == gid);
        if (filters.TryGetValue("teacherId", out var teacher) && Guid.TryParse(teacher, out var tid)) query = query.Where(p => p.TeacherId == tid);
        if (filters.TryGetValue("practiceTypeId", out var type) && Guid.TryParse(type, out var ptid)) query = query.Where(p => p.PracticeTypeId == ptid);
        if (filters.TryGetValue("status", out var status) && !string.IsNullOrWhiteSpace(status)) query = query.Where(p => p.Status.ToString() == status);
        if (filters.TryGetValue("dateFrom", out var from) && DateOnly.TryParse(from, out var df)) query = query.Where(p => p.StartDate >= df);
        if (filters.TryGetValue("dateTo", out var to) && DateOnly.TryParse(to, out var dt)) query = query.Where(p => p.EndDate <= dt);
        if (!string.IsNullOrWhiteSpace(paging.Search)) query = query.Where(p => p.Name.Contains(paging.Search));
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(p => p.StartDate).Skip(paging.Skip).Take(paging.Take).Cast<object>().ToListAsync(cancellationToken);
        return new PagedResult<object>(items, Math.Max(paging.Page, 1), paging.Take, total);
    }

    public async Task<object> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var practice = await ScopedPracticeAsync(id, cancellationToken);
        var stages = await _db.PracticeStages.Where(s => s.PracticeId == id && !s.IsArchived).OrderBy(s => s.Order).AsNoTracking().ToListAsync(cancellationToken);
        var participantCount = await _db.PracticeParticipants.CountAsync(p => p.PracticeId == id, cancellationToken);
        var contracts = await (from link in _db.PracticeContracts
                               join contract in _db.Contracts on link.ContractId equals contract.Id
                               where link.PracticeId == id
                               select new { contract.Id, contract.Number, contract.Status }).ToListAsync(cancellationToken);
        return new
        {
            practice,
            stages,
            participantCount,
            contracts,
            statusLabel = StatusLabels.Get(practice.Status),
            readiness = await ReadinessDataAsync(practice, cancellationToken)
        };
    }

    public async Task<object> CreateAsync(JsonElement body, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var practice = new Practice { Id = Guid.NewGuid(), Status = PracticeStatus.draft, CreatedAt = _clock.GetUtcNow() };
        JsonMapper.Apply(body, practice, "Id", "Status", "CreatedAt");
        if (practice.CurriculumPracticeId == Guid.Empty) practice.CurriculumPracticeId = null;

        var rowId = JsonMapper.Guid(body, "curriculumPracticeId");
        if (rowId != Guid.Empty)
        {
            var row = await _db.CurriculumPractices.FindAsync([rowId], cancellationToken)
                      ?? throw Errors.Unprocessable("Строка учебного плана не найдена");
            var plan = await _db.CurriculumPlans.FindAsync([row.CurriculumPlanId], cancellationToken)
                       ?? throw Errors.Unprocessable("Учебный план не найден");
            var group = await _db.StudentGroups.FindAsync([practice.GroupId], cancellationToken)
                        ?? throw Errors.Unprocessable("Группа не найдена");
            if (group.SpecialtyId != plan.SpecialtyId || group.AdmissionYear != plan.AdmissionYear)
                throw Errors.Unprocessable("Группа не соответствует специальности и году набора учебного плана");
            practice.CurriculumPracticeId = row.Id;
            practice.Name = string.IsNullOrWhiteSpace(practice.Name) ? row.Name : practice.Name;
            practice.PracticeTypeId ??= row.PracticeTypeId;
            practice.ProfessionalModule ??= await _db.ProfessionalModules.Where(m => m.Id == row.ProfessionalModuleId)
                .Select(m => m.Code + " " + m.Name).FirstOrDefaultAsync(cancellationToken);
            practice.Course ??= row.Course;
            practice.Hours ??= row.Hours;
            if (practice.StartDate == default) practice.StartDate = row.PlannedStart ?? default;
            if (practice.EndDate == default) practice.EndDate = row.PlannedEnd ?? default;
            practice.AcademicYear ??= plan.AcademicYear;
        }

        if (string.IsNullOrWhiteSpace(practice.Name)) throw Errors.BadRequest("Укажите наименование практики");
        if (practice.EndDate < practice.StartDate) throw Errors.Unprocessable("Дата окончания раньше даты начала");
        _db.Practices.Add(practice);
        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(practice.Id, cancellationToken);
    }

    public async Task<object> UpdateAsync(Guid id, JsonElement body, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var practice = await _db.Practices.FindAsync([id], cancellationToken) ?? throw Errors.NotFound("Практика не найдена");
        JsonMapper.Apply(body, practice, "Id", "CreatedAt", "CurriculumPracticeId");
        if (practice.EndDate < practice.StartDate) throw Errors.Unprocessable("Дата окончания раньше даты начала");
        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var practice = await _db.Practices.FindAsync([id], cancellationToken) ?? throw Errors.NotFound("Практика не найдена");
        if (practice.Status != PracticeStatus.draft) throw Errors.Conflict("Удалять можно только черновик практики");
        if (await _db.PracticeParticipants.AnyAsync(p => p.PracticeId == id, cancellationToken))
            throw Errors.Conflict("В практике уже есть участники");
        _db.Practices.Remove(practice);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<object> ChangeStatusAsync(Guid id, string status, CancellationToken cancellationToken = default)
    {
        var practice = await ScopedPracticeAsync(id, cancellationToken);
        if (!_user.IsAdmin && status is not ("active" or "completed")) throw Errors.Forbidden("Преподаватель может начать или завершить свою практику");
        if (!Enum.TryParse<PracticeStatus>(status, true, out var target) || target == PracticeStatus.draft)
            throw Errors.BadRequest("Недопустимый статус практики");
        var allowed = new Dictionary<PracticeStatus, PracticeStatus[]>
        {
            [PracticeStatus.draft] = [PracticeStatus.planned, PracticeStatus.cancelled],
            [PracticeStatus.planned] = [PracticeStatus.active, PracticeStatus.cancelled],
            [PracticeStatus.active] = [PracticeStatus.completed, PracticeStatus.cancelled],
            [PracticeStatus.completed] = [],
            [PracticeStatus.cancelled] = []
        };
        if (!allowed[practice.Status].Contains(target))
            throw Errors.Conflict($"Переход из статуса {practice.Status} в {target} запрещён");
        if (target == PracticeStatus.active && practice.TeacherId is null)
            throw Errors.Unprocessable("Для начала практики назначьте преподавателя");
        practice.Status = target;
        await _db.SaveChangesAsync(cancellationToken);
        return new { practice.Id, status = target, statusLabel = StatusLabels.Get(target) };
    }

    public async Task<PagedResult<object>> ListParticipantsAsync(Guid practiceId, Paging paging, CancellationToken cancellationToken = default)
    {
        _ = await ScopedPracticeAsync(practiceId, cancellationToken);
        var query = from p in _db.PracticeParticipants.AsNoTracking()
                    where p.PracticeId == practiceId
                    select p;
        var total = await query.CountAsync(cancellationToken);
        var participants = await query.OrderBy(p => p.Id).Skip(paging.Skip).Take(paging.Take).ToListAsync(cancellationToken);
        var result = new List<object>();
        foreach (var participant in participants)
        {
            var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == participant.StudentId, cancellationToken);
            var organization = participant.OrganizationId is { } oid
                ? await _db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == oid, cancellationToken)
                : null;
            result.Add(new
            {
                participant.Id,
                student = student is null ? null : new { student.Id, fullName = FullName(student), groupId = student.GroupId },
                organization = organization is null ? null : new { organization.Id, organization.Name },
                participant.ExternalSupervisorName,
                participant.ExternalSupervisorPosition,
                participant.Status,
                statusLabel = StatusLabels.Get(participant.Status),
                participant.ProgressPercent,
                documents = await DocumentCountsAsync(participant.Id, cancellationToken)
            });
        }
        return new PagedResult<object>(result, Math.Max(paging.Page, 1), paging.Take, total);
    }

    public async Task<object> AddParticipantsAsync(Guid practiceId, IReadOnlyList<Guid> studentIds, Guid? organizationId, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var practice = await ScopedPracticeAsync(practiceId, cancellationToken);
        if (practice.Status is PracticeStatus.completed or PracticeStatus.cancelled)
            throw Errors.Conflict("Нельзя добавлять участников в завершённую или отменённую практику");
        var students = await _db.Students.Where(s => studentIds.Contains(s.Id)).ToListAsync(cancellationToken);
        var foreign = students.Where(s => s.GroupId != practice.GroupId).Select(s => s.Id).ToList();
        if (foreign.Count > 0) throw Errors.Unprocessable("Студенты не принадлежат группе практики", new Dictionary<string, string[]> { ["studentIds"] = foreign.Select(f => f.ToString()).ToArray() });
        var duplicates = await _db.PracticeParticipants.Where(p => p.PracticeId == practiceId && studentIds.Contains(p.StudentId))
            .Select(p => p.StudentId).ToListAsync(cancellationToken);
        if (duplicates.Count > 0) throw Errors.Conflict("Студенты уже добавлены: " + string.Join(", ", duplicates));

        var stages = await _db.PracticeStages.Where(s => s.PracticeId == practiceId && !s.IsArchived).OrderBy(s => s.Order).ToListAsync(cancellationToken);
        foreach (var studentId in studentIds.Distinct())
        {
            if (students.All(s => s.Id != studentId)) throw Errors.Unprocessable("Студент не найден: " + studentId);
            var participant = new PracticeParticipant
            {
                Id = Guid.NewGuid(),
                PracticeId = practiceId,
                StudentId = studentId,
                OrganizationId = organizationId,
                PlaceType = organizationId is null ? PlaceType.college : PlaceType.organization,
                Status = ParticipantStatus.assigned,
                CurrentStageId = stages.FirstOrDefault()?.Id
            };
            _db.PracticeParticipants.Add(participant);
            foreach (var stage in stages)
                _db.ParticipantStages.Add(new ParticipantStage
                {
                    Id = Guid.NewGuid(), ParticipantId = participant.Id, StageId = stage.Id, Status = StageStatus.notStarted
                });
            await EnsureDocumentsAsync(participant.Id, practice.PracticeTypeId, cancellationToken);
        }
        await _db.SaveChangesAsync(cancellationToken);
        return await ListParticipantsAsync(practiceId, new Paging(1, 100), cancellationToken);
    }

    public async Task DeleteParticipantAsync(Guid practiceId, Guid participantId, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        _ = await ScopedPracticeAsync(practiceId, cancellationToken);
        var participant = await _db.PracticeParticipants.FirstOrDefaultAsync(p => p.Id == participantId && p.PracticeId == practiceId, cancellationToken)
                          ?? throw Errors.NotFound("Участник не найден");
        if (await _db.Documents.AnyAsync(d => d.ParticipantId == participantId, cancellationToken)
            || await _db.Assessments.AnyAsync(a => a.ParticipantId == participantId, cancellationToken))
            throw Errors.Conflict("У участника есть документы или аттестация");
        _db.PracticeParticipants.Remove(participant);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<object> GetParticipantAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var participant = await ScopedParticipantAsync(id, cancellationToken);
        var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == participant.StudentId, cancellationToken)
                      ?? throw Errors.NotFound("Студент не найден");
        var group = await _db.StudentGroups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == student.GroupId, cancellationToken);
        var practice = await _db.Practices.AsNoTracking().FirstOrDefaultAsync(p => p.Id == participant.PracticeId, cancellationToken)
                       ?? throw Errors.NotFound("Практика не найдена");
        var organization = participant.OrganizationId is { } oid
            ? await _db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == oid, cancellationToken) : null;
        var stages = await (from ps in _db.ParticipantStages.AsNoTracking()
                             join s in _db.PracticeStages.AsNoTracking().Where(s => !s.IsArchived) on ps.StageId equals s.Id
                            where ps.ParticipantId == id
                            orderby s.Order
                             select new { ps.Id, stageId = s.Id, s.Name, ps.Status, ps.CompletedAt, ps.CompletedHours, s.PlannedHours }).ToListAsync(cancellationToken);
        var tasks = await _db.Tasks.AsNoTracking().Where(t => t.ParticipantId == id)
            .GroupBy(t => 1).Select(g => new
            {
                total = g.Count(),
                submitted = g.Count(t => t.Status == TaskStatus.submitted),
                accepted = g.Count(t => t.Status == TaskStatus.accepted)
            }).FirstOrDefaultAsync(cancellationToken) ?? new { total = 0, submitted = 0, accepted = 0 };
        var assessment = await _db.Assessments.AsNoTracking().FirstOrDefaultAsync(a => a.ParticipantId == id, cancellationToken);
        var currentStage = stages.FirstOrDefault(s => s.stageId == participant.CurrentStageId);

        return new
        {
            participant.Id,
            practiceId = participant.PracticeId,
            studentId = participant.StudentId,
            currentStageId = participant.CurrentStageId,
            student = new { student.Id, fullName = FullName(student), group = group?.Name },
            organization = organization is null ? null : new { organization.Id, organization.Name },
            placeType = participant.PlaceType,
            externalSupervisor = new
            {
                fullName = participant.ExternalSupervisorName,
                position = participant.ExternalSupervisorPosition,
                phone = participant.ExternalSupervisorPhone
            },
            participant.Status,
            statusLabel = StatusLabels.Get(participant.Status),
            participant.ProgressPercent,
            currentStage = currentStage is null ? null : new { currentStage.Id, currentStage.Name, currentStage.Status },
            stages,
            tasks,
            documents = await DocumentCountsAsync(id, cancellationToken),
            assessment
        };
    }

    public async Task<object> GetParticipantTasksAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _ = await ScopedParticipantAsync(id, cancellationToken);
        return await _db.Tasks.AsNoTracking().Where(t => t.ParticipantId == id)
            .OrderBy(t => t.Deadline).ToListAsync(cancellationToken);
    }

    public async Task<object> GetParticipantDiaryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _ = await ScopedParticipantAsync(id, cancellationToken);
        return await _db.DiaryEntries.AsNoTracking().Where(e => e.ParticipantId == id)
            .OrderBy(e => e.Date).ThenBy(e => e.SortOrder).ToListAsync(cancellationToken);
    }

    public async Task<object> UpdateParticipantAsync(Guid id, JsonElement body, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var participant = await ScopedParticipantAsync(id, cancellationToken);
        JsonMapper.Apply(body, participant, "Id", "PracticeId", "StudentId");
        await _db.SaveChangesAsync(cancellationToken);
        return await GetParticipantAsync(id, cancellationToken);
    }

    public async Task<object> GetStagesAsync(Guid practiceId, CancellationToken cancellationToken = default)
    {
        _ = await ScopedPracticeAsync(practiceId, cancellationToken);
        return await _db.PracticeStages.AsNoTracking().Where(s => s.PracticeId == practiceId && !s.IsArchived)
            .OrderBy(s => s.Order).ToListAsync(cancellationToken);
    }

    public async Task<object> AddStageAsync(Guid practiceId, JsonElement body, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        _ = await ScopedPracticeAsync(practiceId, cancellationToken);
        var stage = new PracticeStage { Id = Guid.NewGuid(), PracticeId = practiceId };
        JsonMapper.Apply(body, stage, "Id", "PracticeId");
        if (string.IsNullOrWhiteSpace(stage.Name)) throw Errors.BadRequest("Укажите название этапа");
        if (await _db.PracticeStages.AnyAsync(s => s.PracticeId == practiceId && s.Order == stage.Order, cancellationToken))
            throw Errors.Conflict("Этап с таким номером уже существует");
        _db.PracticeStages.Add(stage);
        var participants = await _db.PracticeParticipants.Where(p => p.PracticeId == practiceId).ToListAsync(cancellationToken);
        foreach (var participant in participants)
            _db.ParticipantStages.Add(new ParticipantStage { Id = Guid.NewGuid(), ParticipantId = participant.Id, StageId = stage.Id });
        await _db.SaveChangesAsync(cancellationToken);
        await RecalculateProgressAsync(participants.Select(p => p.Id), cancellationToken);
        return stage;
    }

    public async Task<object> UpdateStageAsync(Guid practiceId, Guid stageId, JsonElement body, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var stage = await _db.PracticeStages.FirstOrDefaultAsync(s => s.Id == stageId && s.PracticeId == practiceId, cancellationToken)
                    ?? throw Errors.NotFound("Этап не найден");
        JsonMapper.Apply(body, stage, "Id", "PracticeId");
        await _db.SaveChangesAsync(cancellationToken);
        return stage;
    }

    public async Task DeleteStageAsync(Guid practiceId, Guid stageId, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var stage = await _db.PracticeStages.FirstOrDefaultAsync(s => s.Id == stageId && s.PracticeId == practiceId, cancellationToken)
                    ?? throw Errors.NotFound("Этап не найден");
        var participants = await _db.PracticeParticipants.Where(p => p.PracticeId == practiceId).ToListAsync(cancellationToken);
        stage.IsArchived = true;
        await _db.SaveChangesAsync(cancellationToken);
        await RecalculateProgressAsync(participants.Select(p => p.Id), cancellationToken);
    }

    public async Task<object> SetParticipantStageAsync(Guid participantId, Guid stageId, string status, CancellationToken cancellationToken = default)
    {
        var participant = await ScopedParticipantAsync(participantId, cancellationToken);
        if (!Enum.TryParse<StageStatus>(status, true, out var target)) throw Errors.BadRequest("Недопустимый статус этапа");
        var participantStage = await _db.ParticipantStages.FirstOrDefaultAsync(s => s.ParticipantId == participantId && s.StageId == stageId, cancellationToken)
                               ?? throw Errors.NotFound("Этап участника не найден");
        participantStage.Status = target;
        participantStage.CompletedAt = target == StageStatus.completed ? _clock.GetUtcNow() : null;

        var all = await (from ps in _db.ParticipantStages
                          join s in _db.PracticeStages.Where(s => !s.IsArchived) on ps.StageId equals s.Id
                         where ps.ParticipantId == participantId
                         orderby s.Order
                         select new { ps, s.Id }).ToListAsync(cancellationToken);
        var next = target == StageStatus.completed
            ? all.FirstOrDefault(x => x.ps.Status != StageStatus.completed)?.Id
            : all.FirstOrDefault()?.Id;
        participant.CurrentStageId = next ?? participant.CurrentStageId;
        if (next is null && all.All(x => x.ps.Status == StageStatus.completed)) participant.Status = ParticipantStatus.completed;
        else if (participant.Status == ParticipantStatus.assigned) participant.Status = ParticipantStatus.inProgress;

        if (target == StageStatus.completed)
        {
            var student = await _db.Students.FindAsync([participant.StudentId], cancellationToken);
            if (student is not null)
                _db.Notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(), StudentId = student.Id, Title = "Этап практики завершён",
                    Message = "Преподаватель отметил завершение этапа практики.", Link = $"/participants/{participantId}",
                    CreatedAt = _clock.GetUtcNow()
                });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await RecalculateProgressAsync([participantId], cancellationToken);
        return await GetParticipantAsync(participantId, cancellationToken);
    }

    public async Task<object> GetReadinessAsync(Guid practiceId, CancellationToken cancellationToken = default)
    {
        var practice = await ScopedPracticeAsync(practiceId, cancellationToken);
        return await ReadinessDataAsync(practice, cancellationToken);
    }

    public async Task<PagedResult<object>> ListContractsAsync(Guid practiceId, Paging paging, CancellationToken cancellationToken = default)
    {
        _ = await ScopedPracticeAsync(practiceId, cancellationToken);
        var query = from link in _db.PracticeContracts.AsNoTracking()
                    join contract in _db.Contracts.AsNoTracking() on link.ContractId equals contract.Id
                    where link.PracticeId == practiceId
                    select contract;
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip(paging.Skip).Take(paging.Take).Cast<object>().ToListAsync(cancellationToken);
        return new PagedResult<object>(items, Math.Max(paging.Page, 1), paging.Take, total);
    }

    public async Task<object> LinkContractAsync(Guid practiceId, Guid contractId, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        _ = await ScopedPracticeAsync(practiceId, cancellationToken);
        _ = await _db.Contracts.FindAsync([contractId], cancellationToken) ?? throw Errors.NotFound("Договор не найден");
        if (await _db.PracticeContracts.AnyAsync(l => l.PracticeId == practiceId && l.ContractId == contractId, cancellationToken))
            throw Errors.Conflict("Договор уже привязан к практике");
        var link = new PracticeContract { PracticeId = practiceId, ContractId = contractId, CreatedAt = _clock.GetUtcNow() };
        _db.PracticeContracts.Add(link);
        await _db.SaveChangesAsync(cancellationToken);
        return link;
    }

    public async Task UnlinkContractAsync(Guid practiceId, Guid contractId, CancellationToken cancellationToken = default)
    {
        RequireAdmin();
        var link = await _db.PracticeContracts.FirstOrDefaultAsync(l => l.PracticeId == practiceId && l.ContractId == contractId, cancellationToken)
                   ?? throw Errors.NotFound("Связь практики и договора не найдена");
        _db.PracticeContracts.Remove(link);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<object> ReadinessDataAsync(Practice practice, CancellationToken ct)
    {
        var participants = await _db.PracticeParticipants.AsNoTracking().Where(p => p.PracticeId == practice.Id).ToListAsync(ct);
        var noOrganization = participants.Count(p => p.OrganizationId is null);
        var noSupervisor = participants.Count(p => string.IsNullOrWhiteSpace(p.ExternalSupervisorName));
        var hasContract = await _db.PracticeContracts.AnyAsync(l => l.PracticeId == practice.Id, ct);
        var groupCount = await _db.Students.CountAsync(s => s.GroupId == practice.GroupId, ct);
        var missingDocuments = 0;
        foreach (var participant in participants)
        {
            var required = await _db.PracticeTypeDocumentRequirements.CountAsync(r => r.PracticeTypeId == practice.PracticeTypeId && r.IsRequired, ct);
            var accepted = await _db.Documents.CountAsync(d => d.ParticipantId == participant.Id && d.Status == DocumentStatus.accepted, ct);
            if (accepted < required) missingDocuments++;
        }
        return new
        {
            practiceId = practice.Id,
            missingOrganization = noOrganization,
            missingSupervisor = noSupervisor,
            hasContract,
            missingDocuments,
            unassignedStudents = Math.Max(0, groupCount - participants.Count),
            warnings = new[]
            {
                noOrganization > 0 ? $"Не назначена организация: {noOrganization}" : null,
                !hasContract ? "Договор не привязан" : null,
                missingDocuments > 0 ? $"Не приняты документы: {missingDocuments}" : null
            }.Where(x => x is not null).ToArray()
        };
    }

    private async Task<object> DocumentCountsAsync(Guid participantId, CancellationToken ct)
    {
        var statuses = await _db.Documents.AsNoTracking().Where(d => d.ParticipantId == participantId)
            .GroupBy(d => d.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);
        var count = new Dictionary<string, int>
        {
            ["total"] = statuses.Sum(s => s.count),
            ["accepted"] = 0, ["submitted"] = 0, ["returned"] = 0, ["draft"] = 0, ["notUploaded"] = 0
        };
        foreach (var item in statuses) count[item.status.ToString()] = item.count;
        return count;
    }

    private async Task EnsureDocumentsAsync(Guid participantId, Guid? practiceTypeId, CancellationToken ct)
    {
        var requirements = await _db.PracticeTypeDocumentRequirements
            .Where(r => r.PracticeTypeId == practiceTypeId && r.IsRequired).ToListAsync(ct);
        foreach (var requirement in requirements)
        {
            if (await _db.Documents.AnyAsync(d => d.ParticipantId == participantId && d.DocumentTypeId == requirement.DocumentTypeId, ct)) continue;
            var type = await _db.DocumentTypes.FindAsync([requirement.DocumentTypeId], ct);
            _db.Documents.Add(new Document
            {
                Id = Guid.NewGuid(), ParticipantId = participantId, DocumentTypeId = requirement.DocumentTypeId,
                Name = type?.Name ?? "Документ", Status = DocumentStatus.notUploaded,
                CreatedAt = _clock.GetUtcNow(), UpdatedAt = _clock.GetUtcNow()
            });
        }
    }

    private async Task RecalculateProgressAsync(IEnumerable<Guid> participantIds, CancellationToken ct)
    {
        foreach (var id in participantIds)
        {
            var participant = await _db.PracticeParticipants.FindAsync([id], ct);
            if (participant is null) continue;
            var stages = await _db.ParticipantStages.CountAsync(s => s.ParticipantId == id && _db.PracticeStages.Any(p => p.Id == s.StageId && !p.IsArchived), ct);
            var completed = await _db.ParticipantStages.CountAsync(s => s.ParticipantId == id && s.Status == StageStatus.completed && _db.PracticeStages.Any(p => p.Id == s.StageId && !p.IsArchived), ct);
            participant.ProgressPercent = stages == 0 ? 0 : (int)Math.Round(completed * 100.0 / stages);
        }
        await _db.SaveChangesAsync(ct);
    }

    private static string FullName(Student student)
        => string.Join(" ", new[] { student.LastName, student.FirstName, student.MiddleName }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private void RequireAdmin()
    {
        if (!_user.IsAdmin) throw Errors.Forbidden("Операция доступна только учебной части");
    }
}
