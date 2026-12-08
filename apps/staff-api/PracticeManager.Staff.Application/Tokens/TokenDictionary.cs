namespace PracticeManager.Staff.Application.Tokens;

/// <summary>Allowed template tokens (Appendix A of the build specification).</summary>
public static class TokenDictionary
{
    public static readonly string[] All =
    [
        "college_full_name", "college_short_name", "college_legal_address", "college_actual_address",
        "college_phone", "college_email", "college_director_position", "college_director_position_genitive",
        "college_director_full_name", "college_director_name_genitive", "college_director_short_name",
        "college_director_authority", "college_director_acting_form",
        "contract_number", "contract_date", "contract_date_long", "contract_city", "contract_valid_from", "contract_valid_to",
        "organization_full_name", "organization_name_quoted", "organization_legal_form_genitive", "organization_inn",
        "organization_kpp", "organization_ogrn", "organization_okpo", "organization_okved", "organization_legal_address",
        "organization_postal_address", "organization_phone", "organization_email", "organization_contact_person",
        "organization_contact_person_position", "organization_contact_person_phone", "organization_director_position",
        "organization_director_position_genitive", "organization_director_full_name", "organization_director_name_genitive",
        "organization_director_short_name", "organization_director_authority", "organization_director_acting_form",
        "program_level", "program_kind", "program_code", "program_name", "qualification",
        "component_name", "component_program", "component_practice_type", "component_course_form",
        "component_students_count", "component_period",
        "premises_name", "premises_address",
        "direction_number", "direction_date", "student_dative_full_name", "student_genitive_full_name", "student_group",
        "specialty_code", "specialty_name", "student_course", "education_form", "practice_name", "practice_type",
        "professional_module", "practice_hours", "date_start", "date_end", "organization_supervisor_full_name",
        "organization_supervisor_position", "college_supervisor_full_name", "college_supervisor_position",
        "college_supervisor_short_name", "city", "year"
    ];

    public static readonly string[] Blocks = ["component_rows", "premises_rows"];

    public static readonly string[] ComponentTokens =
    [
        "component_name", "component_program", "component_practice_type", "component_course_form",
        "component_students_count", "component_period"
    ];

    public static readonly string[] PremiseTokens = ["premises_name", "premises_address"];
}
