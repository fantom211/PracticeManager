using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PracticeManager.Api.Contracts;
using PracticeManager.Api.Data;

namespace PracticeManager.Api.Services.ExternalApis;

public sealed class StaffSnapshotAdapter(StaffApiTransport api, MissingStaffApiStubs stubs, AppDbContext db,
    IConfiguration configuration, ILogger<StaffSnapshotAdapter> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private StaffBindings Bindings(Guid studentId)
    {
        var json = configuration["ExternalApis:Staff:BindingsJson"];
        var result = string.IsNullOrWhiteSpace(json)
            ? new StaffBindings(studentId, studentId, false, [], [])
            : JsonSerializer.Deserialize<StaffBindings>(json, Json)
                ?? throw new ExternalApiException("Пустые соответствия UUID Staff API.");
        if (result.LocalStudentId != studentId || result.StudentId == Guid.Empty || result.Participants == null || result.Documents == null)
            throw new ExternalApiException("Некорректные соответствия UUID Staff API.");
        return result;
    }

    private StaffParticipantBinding? Binding(StaffBindings bindings, Guid id)
    {
        if (bindings.Participants.TryGetValue(id, out var binding)) return binding;
        if (!bindings.AllowUnmappedFixtures) return new StaffParticipantBinding(id, null, null);
        stubs.Unmapped(id);
        return null;
    }

    private async Task<StaffParticipant> ParticipantAsync(StaffBindings bindings, StaffParticipantBinding binding, CancellationToken ct)
    {
        var participant = await api.GetAsync<StaffParticipant>($"api/v1/participants/{binding.ParticipantId}", ct);
        if (participant.Id != binding.ParticipantId || participant.Student?.Id != bindings.StudentId)
            throw new ExternalApiException("Участник Staff API принадлежит другому студенту.");
        return participant;
    }

    public async Task<AcademicStudentSnapshot> AcademicAsync(Guid studentId, CancellationToken ct)
    {
        var baseline = await stubs.BaselineAsync<AcademicStudentSnapshot>("Academic", studentId, ct);
        var bindings = Bindings(studentId);
        var student = await api.GetAsync<StaffStudent>($"api/v1/students/{bindings.StudentId}", ct);
        var group = await api.GetAsync<StaffGroup>($"api/v1/groups/{student.GroupId}", ct);
        var specialty = await api.GetAsync<StaffSpecialty>($"api/v1/specialties/{group.SpecialtyId}", ct);
        var profile = baseline.Profile with
        {
            LastName = student.LastName, FirstName = student.FirstName, MiddleName = student.MiddleName,
            FullNameDative = student.FullNameDative ?? "", FullNameGenitive = student.FullNameGenitive ?? "",
            StudentNumber = student.StudentNumber ?? "", Phone = student.Phone, Email = student.Email,
            GroupName = group.Name, AdmissionYear = group.AdmissionYear, GraduationYear = group.GraduationYear,
            SpecialtyCode = specialty.Code, SpecialtyName = specialty.Name
        };
        var plans = new List<AcademicPracticePlan>();
        var curricula = await api.GetAllAsync<StaffPlan>($"api/v1/curriculum-plans?specialtyId={group.SpecialtyId}&admissionYear={group.AdmissionYear}", ct);
        var rows = new List<StaffCurriculumRow>();
        foreach (var curriculum in curricula)
            rows.AddRange(await api.GetAllAsync<StaffCurriculumRow>($"api/v1/curriculum-plans/{curriculum.Id}/practices", ct));

        foreach (var local in baseline.Practices)
        {
            var binding = Binding(bindings, local.ParticipantId);
            if (binding == null) { plans.Add(local); continue; }
            var participant = await ParticipantAsync(bindings, binding, ct);
            var detail = await api.GetAsync<StaffPracticeDetail>($"api/v1/practices/{participant.PracticeId}", ct);
            var practice = detail.Practice;
            if (practice.GroupId != group.Id) throw new ExternalApiException("Практика Staff API относится к другой группе.");
            var stages = OrderedStages(detail.Stages);
            var hours = stubs.StageHours(binding.PlannedHours, local.Stages.OrderBy(s => s.Order).Select(s => s.PlannedHours).ToArray(), "plannedHours", local.ParticipantId, stages.Count);
            if (practice.Hours == null || hours.Sum() != practice.Hours)
                throw new ExternalApiException("Staff API не содержит часов этапов. Настройте PlannedHours в BindingsJson с суммой Hours практики.");
            var row = rows.SingleOrDefault(r => r.Id == practice.CurriculumPracticeId)
                ?? throw new ExternalApiException("Не найдена строка учебного плана Staff API для практики.");
            var module = await api.GetAsync<StaffModule>($"api/v1/professional-modules/{row.ProfessionalModuleId}", ct);
            var type = practice.PracticeTypeId.HasValue
                ? await api.GetAsync<StaffPracticeType>($"api/v1/practice-types/{practice.PracticeTypeId}", ct)
                : throw new ExternalApiException("В Staff API не указан вид практики.");
            plans.Add(local with
            {
                Name = practice.Name, TypeName = type.Name, ModuleCode = module.Code, ModuleName = module.Name,
                StartDate = practice.StartDate, EndDate = practice.EndDate, Hours = practice.Hours.Value,
                Stages = stages.Select((s, index) => new AcademicStageInput(
                    LocalStageId(local.Stages, s), s.Order, s.Name, practice.Course ?? row.Course, row.Semester,
                    s.PlannedStart, s.PlannedEnd, hours[index])).ToList()
            });
        }
        return baseline with { Profile = profile, Practices = plans };
    }

    public async Task<TeacherStudentSnapshot> TeachingAsync(Guid studentId, CancellationToken ct)
    {
        var baseline = await stubs.BaselineAsync<TeacherStudentSnapshot>("Teacher", studentId, ct);
        var academic = await stubs.BaselineAsync<AcademicStudentSnapshot>("Academic", studentId, ct);
        var bindings = Bindings(studentId);
        var states = new List<TeacherParticipantState>();
        foreach (var local in baseline.Participants)
        {
            var binding = Binding(bindings, local.ParticipantId);
            if (binding == null) { states.Add(local); continue; }
            var participant = await ParticipantAsync(bindings, binding, ct);
            var detail = await api.GetAsync<StaffPracticeDetail>($"api/v1/practices/{participant.PracticeId}", ct);
            var stages = OrderedStages(detail.Stages);
            var localStages = academic.Practices.Single(p => p.ParticipantId == local.ParticipantId).Stages.OrderBy(s => s.Order).ToList();
            var completed = stubs.StageHours(binding.CompletedHours,
                localStages.Select(s => local.Stages.FirstOrDefault(p => p.StageId == s.Id)?.CompletedHours ?? 0).ToArray(),
                "completedHours", local.ParticipantId, stages.Count);
            var progress = stages.Select((stage, index) => new TeacherStageInput(LocalStageId(localStages, stage),
                participant.Stages.Single(s => s.StageId == stage.Id).Status, completed[index])).ToList();
            var current = participant.CurrentStage == null ? null : participant.Stages.SingleOrDefault(s => s.Id == participant.CurrentStage.Id);
            var currentIndex = current == null ? -1 : stages.FindIndex(s => s.Id == current.StageId);
            if (current != null && currentIndex < 0)
                throw new ExternalApiException("Текущий этап Staff API отсутствует в плане учебной части.");
            var teacher = detail.Practice.TeacherId.HasValue
                ? await api.GetAsync<StaffTeacher>($"api/v1/teachers/{detail.Practice.TeacherId}", ct)
                : throw new ExternalApiException("В Staff API не назначен преподаватель.");
            var organization = participant.Organization == null ? null
                : (await api.GetAsync<StaffOrganizationDetail>($"api/v1/organizations/{participant.Organization.Id}", ct)).Organization;
            var remoteTasks = await api.GetAsync<List<StaffTask>>($"api/v1/participants/{participant.Id}/tasks", ct);
            if (remoteTasks.Any(t => !t.Deadline.HasValue))
                throw new ExternalApiException("Задача Staff API без срока несовместима с обязательным Deadline студента; срок не выдумывается.");
            var remoteDocuments = await api.GetAllAsync<StaffDocument>($"api/v1/participants/{participant.Id}/documents", ct);
            var documents = new List<TeacherDocumentState>();
            foreach (var document in local.Documents)
            {
                if (!bindings.Documents.TryGetValue(document.Id, out var remoteId)) { documents.Add(document); continue; }
                if (!remoteDocuments.Any(d => d.Id == remoteId)) throw new ExternalApiException("Документ Staff API не принадлежит сопоставленному участнику.");
                var remote = await api.GetAsync<StaffDocumentDetail>($"api/v1/documents/{remoteId}", ct);
                var localDocument = await LocalDocumentAsync(studentId, document.Id, ct);
                var version = remote.Versions.SingleOrDefault(v => v.Id == remote.Document.CurrentVersionId);
                // Separate databases may have unrelated v1 files: a matching number alone is unsafe.
                var matches = version != null && localDocument != null &&
                    string.Equals(version.Sha256, localDocument, StringComparison.OrdinalIgnoreCase);
                if (!matches)
                {
                    logger.LogWarning("Staff review not applied: file hashes differ for local document {DocumentId}.", document.Id);
                    documents.Add(document);
                    continue;
                }
                var comments = remote.Reviews.Where(review => review.DocumentVersionId == version!.Id).Select(review => new TeacherCommentDto(review.Id, document.Id,
                    document.VersionNumber, $"{teacher.LastName} {teacher.FirstName} {teacher.MiddleName}".Trim(), "Преподаватель",
                    review.Decision == "accept" ? "acceptance" : "return", review.Comment ?? "Документ принят.",
                    review.Comment ?? "Документ принят.", review.CreatedAt)).ToList();
                documents.Add(document with { Status = remote.Document.Status, Comments = comments });
            }
            var assessment = participant.Assessment;
            stubs.MissingTeachingFields(local.ParticipantId);
            states.Add(local with
            {
                Status = PracticeStatus(detail.Practice.Status), CurrentStageId = currentIndex < 0 ? null : LocalStageId(localStages, stages[currentIndex]),
                Stages = progress,
                CollegeSupervisor = new ExternalTeacherProfile(local.CollegeSupervisor.Id, teacher.LastName, teacher.FirstName,
                    teacher.MiddleName, teacher.Position, teacher.Phone),
                Organization = organization == null ? local.Organization : new OrganizationDetails(organization.Name,
                    organization.ActualAddress ?? organization.LegalAddress, organization.Phone, organization.Email, organization.Inn, organization.ContactPerson),
                OrganizationSupervisor = new SupervisorInfo(participant.ExternalSupervisor.FullName ?? "", participant.ExternalSupervisor.Position, participant.ExternalSupervisor.Phone),
                Tasks = remoteTasks.Select(t => new TaskItem(t.Id, t.Title, t.Description, t.Deadline!.Value, t.Status, t.Status, t.TeacherComment, t.IsGroup)).ToList(),
                Assessment = assessment == null ? null : new AssessmentInfo(assessment.Grade, assessment.Result, assessment.Result,
                    assessment.AssessedAt.HasValue ? DateOnly.FromDateTime(assessment.AssessedAt.Value.UtcDateTime) : null, assessment.Comment),
                Documents = documents
            });
        }
        return baseline with { Participants = states };
    }

    private Task<string?> LocalDocumentAsync(Guid studentId, Guid documentId, CancellationToken ct) =>
        db.Documents.Where(d => d.Id == documentId && d.DeletedAt == null && d.Participant!.StudentId == studentId)
            .Select(d => d.CurrentVersion == null ? null : d.CurrentVersion.Sha256).FirstOrDefaultAsync(ct);

    private static Guid LocalStageId(List<AcademicStageInput> local, StaffStage remote) =>
        local.FirstOrDefault(s => s.Id == remote.Id)?.Id ?? local.FirstOrDefault(s => s.Order == remote.Order)?.Id ?? remote.Id;

    private static List<StaffStage> OrderedStages(List<StaffStage> stages)
    {
        var sorted = stages.OrderBy(s => s.Order).ToList();
        if (sorted.Any(s => s.Order < 1) || sorted.Select(s => s.Order).Distinct().Count() != sorted.Count ||
            sorted.Select(s => s.Id).Distinct().Count() != sorted.Count)
            throw new ExternalApiException("План Staff API содержит дубли или некорректный порядок этапов.");
        return sorted;
    }

    private static string PracticeStatus(string status) => status switch
    {
        "draft" or "planned" => "notStarted", "active" => "inProgress", "completed" => "completed", "cancelled" => "failed",
        _ => throw new ExternalApiException("Неизвестный PracticeStatus Staff API.")
    };
}
