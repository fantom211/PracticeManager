using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Domain.Entities;

namespace PracticeManager.Staff.Infrastructure.Data.Configurations;

internal static class IntegrationConfigurations
{
    public static void Configure(ModelBuilder model)
    {
        Map<AssignmentTemplate>(model, "assignment_templates");
        Map<ParticipantAssignment>(model, "participant_assignments");
        Map<TeacherComment>(model, "teacher_comments");
        Map<TeacherNotification>(model, "teacher_notifications");
        Map<StudentEventReceipt>(model, "student_event_receipts");
        Map<ContractParticipant>(model, "contract_participants");
        model.Entity<ContractParticipant>().HasIndex(x => new { x.ContractId, x.ParticipantId }).IsUnique();
        model.Entity<ContractParticipant>().HasIndex(x => x.ParticipantId);
        model.Entity<ContractParticipant>().HasOne<ContractEntity>().WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<ContractParticipant>().HasOne<PracticeParticipant>().WithMany().HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<StudentEventReceipt>().Property(x => x.Payload).HasColumnType("jsonb");
        model.Entity<PracticeTypeDocumentRequirement>().Property(x => x.Order).HasColumnName("order");
        model.Entity<PracticeTypeDocumentRequirement>().Property(x => x.StageOrder).HasColumnName("stage_order");
        model.Entity<ParticipantAssignment>().HasIndex(x => x.ParticipantId).IsUnique();
        model.Entity<ParticipantAssignment>().HasOne<PracticeParticipant>().WithMany().HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ParticipantAssignment>().HasOne<AssignmentTemplate>().WithMany().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<TeacherComment>().HasOne<Document>().WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<TeacherNotification>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<TeacherNotification>().HasIndex(x => new { x.UserId, x.IsRead });
        model.Entity<PracticeStage>().Property(x => x.PlannedHours).HasColumnName("planned_hours");
        model.Entity<PracticeStage>().Property(x => x.Course).HasColumnName("course");
        model.Entity<PracticeStage>().Property(x => x.Semester).HasColumnName("semester");
        model.Entity<PracticeStage>().Property(x => x.IsArchived).HasColumnName("is_archived");
        model.Entity<ParticipantStage>().Property(x => x.CompletedHours).HasColumnName("completed_hours");
        model.Entity<Document>().Property(x => x.PracticeStageId).HasColumnName("practice_stage_id");
        model.Entity<Document>().Property(x => x.PrintStatus).HasColumnName("print_status");
        model.Entity<Document>().Property(x => x.IsRequired).HasColumnName("is_required");
        model.Entity<Document>().Property(x => x.DueDate).HasColumnName("due_date");
        model.Entity<Document>().Property(x => x.DeletedAt).HasColumnName("deleted_at");
        model.Entity<Document>().HasOne<PracticeStage>().WithMany().HasForeignKey(x => x.PracticeStageId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Document>().ToTable(t => t.HasCheckConstraint("ck_documents_print_status", "print_status IN ('notSubmitted','submitted','accepted','returned')"));
        model.Entity<PracticeStage>().ToTable(t => t.HasCheckConstraint("ck_stages_hours", "planned_hours IS NULL OR planned_hours >= 0"));
        model.Entity<ParticipantStage>().ToTable(t => t.HasCheckConstraint("ck_completed_hours", "completed_hours IS NULL OR completed_hours >= 0"));
    }

    private static void Map<T>(ModelBuilder model, string table) where T : class
    {
        var entity = model.Entity<T>();
        entity.ToTable(table);
        entity.HasKey("Id");
        foreach (var property in entity.Metadata.GetProperties())
            property.SetColumnName(string.Concat(property.Name.Select((c, i) => char.IsUpper(c) && i > 0 ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString())));
    }
}
