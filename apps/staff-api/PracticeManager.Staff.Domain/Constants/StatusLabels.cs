using PracticeManager.Staff.Domain.Enums;

namespace PracticeManager.Staff.Domain.Constants;

/// <summary>Единый словарь русских подписей статусов для API и отчётов.</summary>
public static class StatusLabels
{
    private static readonly Dictionary<string, string> Values = new()
    {
        [nameof(DocumentStatus.notUploaded)] = "Не загружен",
        [nameof(DocumentStatus.draft)] = "Черновик",
        [nameof(DocumentStatus.submitted)] = "На проверке",
        [nameof(DocumentStatus.returned)] = "Возвращён на доработку",
        [nameof(DocumentStatus.accepted)] = "Принят",
        [nameof(ParticipantStatus.assigned)] = "Назначен",
        [nameof(ParticipantStatus.notStarted)] = "Не начат",
        [nameof(ParticipantStatus.inProgress)] = "В процессе",
        [nameof(ParticipantStatus.completed)] = "Завершён",
        [nameof(ParticipantStatus.failed)] = "Не сдал",
        [nameof(StageStatus.notStarted)] = "Не начат",
        [nameof(StageStatus.inProgress)] = "В процессе",
        [nameof(StageStatus.completed)] = "Завершён",
        [nameof(TaskStatus.assigned)] = "Назначено",
        [nameof(TaskStatus.inProgress)] = "В процессе",
        [nameof(TaskStatus.submitted)] = "На проверке",
        [nameof(TaskStatus.accepted)] = "Принято",
        [nameof(TaskStatus.returned)] = "Возвращено",
        [nameof(AssessmentResult.notAssessed)] = "Не аттестован",
        [nameof(AssessmentResult.passed)] = "Аттестован",
        [nameof(AssessmentResult.failed)] = "Не аттестован",
        [nameof(PracticeStatus.draft)] = "Черновик",
        [nameof(PracticeStatus.planned)] = "Запланирована",
        [nameof(PracticeStatus.active)] = "Идёт",
        [nameof(PracticeStatus.completed)] = "Завершена",
        [nameof(PracticeStatus.cancelled)] = "Отменена",
        [nameof(ContractStatus.draft)] = "Черновик",
        [nameof(ContractStatus.onApproval)] = "На согласовании",
        [nameof(ContractStatus.active)] = "Действует",
        [nameof(ContractStatus.expired)] = "Истёк",
        [nameof(ContractStatus.terminated)] = "Расторгнут"
    };

    public static string Get(string status) => Values.TryGetValue(status, out var label) ? label : status;
    public static string Get<T>(T status) where T : struct, Enum => Get(status.ToString());
}
