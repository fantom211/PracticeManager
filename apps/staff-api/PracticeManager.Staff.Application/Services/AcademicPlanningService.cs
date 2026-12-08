using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Domain.Entities;

namespace PracticeManager.Staff.Application.Services;

public sealed class AcademicPlanningService(IAppDbContext db, ICurrentUser user)
{
    public async Task<object> RequirementsAsync(Guid id, CancellationToken ct)
    {
        if (!await db.PracticeTypes.AnyAsync(p => p.Id == id, ct)) throw Errors.NotFound("Вид практики не найден");
        return await db.PracticeTypeDocumentRequirements.AsNoTracking().Where(r => r.PracticeTypeId == id).OrderBy(r => r.Order).ToListAsync(ct);
    }

    public async Task<object> SetRequirementsAsync(Guid id, RequirementsInput input, CancellationToken ct)
    {
        if (!user.IsAdmin) throw Errors.Forbidden("Требования изменяет только учебная часть");
        await RequirementsAsync(id, ct);
        if (input.Items == null || input.Items.Select(x => x.DocumentTypeId).Distinct().Count() != input.Items.Count || input.Items.Any(x => x.Order < 0 || x.StageOrder < 1)) throw Errors.BadRequest("Проверьте порядок и дубли типов документов");
        var types = input.Items.Select(x => x.DocumentTypeId).ToArray();
        if (await db.DocumentTypes.CountAsync(t => types.Contains(t.Id), ct) != types.Length) throw Errors.NotFound("Тип документа не найден");
        var old = await db.PracticeTypeDocumentRequirements.Where(r => r.PracticeTypeId == id).ToListAsync(ct);
        foreach (var row in old.Where(r => !types.Contains(r.DocumentTypeId))) db.PracticeTypeDocumentRequirements.Remove(row);
        foreach (var item in input.Items)
        {
            var row = old.SingleOrDefault(r => r.DocumentTypeId == item.DocumentTypeId);
            if (row == null) { row = new PracticeTypeDocumentRequirement { Id = Guid.NewGuid(), PracticeTypeId = id, DocumentTypeId = item.DocumentTypeId }; db.PracticeTypeDocumentRequirements.Add(row); }
            row.IsRequired = item.IsRequired;
            row.Order = item.Order;
            row.StageOrder = item.StageOrder;
        }
        await db.SaveChangesAsync(ct);
        return await RequirementsAsync(id, ct);
    }

    public async Task<object> SetStagesAsync(Guid id, StagesInput input, CancellationToken ct)
    {
        if (!user.IsAdmin) throw Errors.Forbidden("План изменяет только учебная часть");
        var practice = await db.Practices.SingleOrDefaultAsync(p => p.Id == id, ct) ?? throw Errors.NotFound("Практика не найдена");
        var stages = input.Stages;
        if (stages == null || stages.Count == 0 || stages.Any(s => s.Id == Guid.Empty || s.Order < 1 || string.IsNullOrWhiteSpace(s.Name) || s.PlannedHours < 0 || s.Course < 1 || s.Semester < 1)
            || stages.Select(s => s.Id).Distinct().Count() != stages.Count || stages.Select(s => s.Order).Distinct().Count() != stages.Count) throw Errors.BadRequest("Передайте этапы с уникальными UUID и положительным порядком");
        if (practice.Hours == null || stages.Sum(s => s.PlannedHours) != practice.Hours) throw Errors.BadRequest("Сумма часов этапов должна совпадать с часами практики");
        if (stages.Any(s => s.PlannedStart < practice.StartDate || s.PlannedEnd > practice.EndDate || s.PlannedStart > s.PlannedEnd)) throw Errors.BadRequest("Сроки этапов должны находиться в границах практики");
        var ids = stages.Select(s => s.Id).ToArray();
        if (await db.PracticeStages.AnyAsync(s => ids.Contains(s.Id) && s.PracticeId != id, ct)) throw Errors.BadRequest("Этап принадлежит другой практике");
        var old = await db.PracticeStages.Where(s => s.PracticeId == id).ToListAsync(ct);
        foreach (var item in stages)
        {
            if (await db.ParticipantStages.AnyAsync(s => s.StageId == item.Id && s.CompletedHours > item.PlannedHours, ct)) throw Errors.Conflict("Плановые часы меньше уже выполненных");
        }
        await using var transaction = await db.BeginTransactionAsync(ct);
        // Release unique order values before arbitrary reordering, without deleting stage history.
        foreach (var row in old) row.Order = int.MinValue + old.IndexOf(row);
        await db.SaveChangesAsync(ct);
        foreach (var row in old.Where(s => !ids.Contains(s.Id))) row.IsArchived = true;
        var participants = await db.PracticeParticipants.Where(p => p.PracticeId == id).Select(p => p.Id).ToListAsync(ct);
        foreach (var item in stages)
        {
            var row = old.SingleOrDefault(s => s.Id == item.Id);
            if (row == null)
            {
                row = new PracticeStage { Id = item.Id, PracticeId = id };
                db.PracticeStages.Add(row);
                foreach (var participant in participants) db.ParticipantStages.Add(new ParticipantStage { Id = Guid.NewGuid(), ParticipantId = participant, StageId = item.Id, CompletedHours = 0 });
            }
            row.IsArchived = false; row.Order = item.Order; row.Name = item.Name.Trim(); row.Description = item.Description;
            row.Course = item.Course; row.Semester = item.Semester; row.PlannedHours = item.PlannedHours; row.PlannedStart = item.PlannedStart; row.PlannedEnd = item.PlannedEnd;
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await db.PracticeStages.AsNoTracking().Where(s => s.PracticeId == id && !s.IsArchived).OrderBy(s => s.Order).ToListAsync(ct);
    }
}

public sealed record RequirementsInput(IReadOnlyList<RequirementInput> Items);
public sealed record RequirementInput(Guid DocumentTypeId, bool IsRequired, int Order, int? StageOrder);
public sealed record StagesInput(IReadOnlyList<PlannedStageInput> Stages);
public sealed record PlannedStageInput(Guid Id, int Order, string Name, string? Description, int? Course, int? Semester, DateOnly? PlannedStart, DateOnly? PlannedEnd, int PlannedHours);
