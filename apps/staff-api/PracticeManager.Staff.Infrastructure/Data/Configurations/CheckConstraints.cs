using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Domain.Entities;

namespace PracticeManager.Staff.Infrastructure.Data.Configurations;

internal static class CheckConstraints
{
    private static string In(params string[] values) => string.Join(", ", values.Select(v => $"'{v}'"));

    public static void Configure(ModelBuilder m)
    {
        m.Entity<AppUser>().ToTable(t => t.HasCheckConstraint("ck_users_role", $"\"role\" IN ({In("admin", "teacher")})"));
        m.Entity<Practice>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_practices_status", $"\"status\" IN ({In("draft", "planned", "active", "completed", "cancelled")})");
            t.HasCheckConstraint("ck_practices_dates", "\"start_date\" <= \"end_date\"");
        });
        m.Entity<PracticeParticipant>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_participants_status", $"\"status\" IN ({In("assigned", "notStarted", "inProgress", "completed", "failed")})");
            t.HasCheckConstraint("ck_participants_progress", "\"progress_percent\" BETWEEN 0 AND 100");
            t.HasCheckConstraint("ck_participants_place_type", $"\"place_type\" IS NULL OR \"place_type\" IN ({In("organization", "college")})");
        });
        m.Entity<ParticipantStage>().ToTable(t => t.HasCheckConstraint("ck_participant_stages_status", $"\"status\" IN ({In("notStarted", "inProgress", "completed")})"));
        m.Entity<PracticeTask>().ToTable(t => t.HasCheckConstraint("ck_tasks_status", $"\"status\" IN ({In("assigned", "inProgress", "submitted", "accepted", "returned")})"));
        m.Entity<Document>().ToTable(t => t.HasCheckConstraint("ck_documents_status", $"\"status\" IN ({In("notUploaded", "draft", "submitted", "returned", "accepted")})"));
        m.Entity<DocumentVersion>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_document_versions_source", $"\"source\" IN ({In("generated", "uploaded", "seed")})");
            t.HasCheckConstraint("ck_document_versions_number", "\"version_number\" >= 1");
        });
        m.Entity<Assessment>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_assessments_result", $"\"result\" IN ({In("notAssessed", "passed", "failed")})");
            t.HasCheckConstraint("ck_assessments_grade", $"\"grade\" IS NULL OR \"grade\" IN ('5', '4', '3', '2', 'зачтено', 'не зачтено')");
        });
        m.Entity<CurriculumPlan>().ToTable(t => t.HasCheckConstraint("ck_curriculum_plans_status", $"\"status\" IN ({In("draft", "active", "archived")})"));
        m.Entity<ContractEntity>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_contracts_status", $"\"status\" IN ({In("draft", "onApproval", "active", "expired", "terminated")})");
            t.HasCheckConstraint("ck_contracts_dates", "\"valid_from\" <= \"valid_to\"");
        });
        m.Entity<ContractFile>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_contract_files_kind", $"\"kind\" IN ({In("generated", "signedScan")})");
            t.HasCheckConstraint("ck_contract_files_version", "\"version\" >= 1");
        });
        m.Entity<DocumentReview>().ToTable(t => t.HasCheckConstraint("ck_document_reviews_decision", $"\"decision\" IN ({In("accept", "return")})"));
    }
}

internal static class IndexConfigurations
{
    public static void Configure(ModelBuilder m)
    {
        m.Entity<Document>().HasIndex(x => x.DocumentTypeId);
        m.Entity<PracticeParticipant>().HasIndex(x => new { x.PracticeId, x.OrganizationId });
        m.Entity<PracticeCatalogItem>().HasIndex(x => x.SpecialtyId);
        m.Entity<CurriculumPractice>().HasIndex(x => x.CurriculumPlanId);
        m.Entity<DocumentReview>().HasIndex(x => new { x.DocumentId, x.CreatedAt });
    }
}
