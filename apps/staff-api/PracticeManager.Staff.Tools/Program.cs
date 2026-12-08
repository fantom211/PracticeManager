using System.Text.Json;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using PracticeManager.Staff.Infrastructure.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using PracticeManager.Staff.Infrastructure.Data;
using AppUser = PracticeManager.Staff.Domain.Entities.AppUser;
using PracticeManager.Staff.Domain.Enums;

namespace PracticeManager.Staff.Tools;

/// <summary>Console utilities that create and validate the approved DOCX templates and the XLSX import template.</summary>
public static class Program
{
    private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public static int Main(string[] args)
    {
        if (args.FirstOrDefault() == "create-admin")
        {
            var connection = Environment.GetEnvironmentVariable("STAFF_ADMIN_CONNECTION") ?? throw new InvalidOperationException("STAFF_ADMIN_CONNECTION is required");
            var email = Environment.GetEnvironmentVariable("STAFF_ADMIN_EMAIL") ?? throw new InvalidOperationException("STAFF_ADMIN_EMAIL is required");
            var password = Environment.GetEnvironmentVariable("STAFF_ADMIN_PASSWORD") ?? throw new InvalidOperationException("STAFF_ADMIN_PASSWORD is required");
            if (password.Length < 12) throw new InvalidOperationException("Password must contain at least 12 characters");
            using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options);
            if (db.Users.Any(u => u.Email == email)) { Console.WriteLine("User already exists; no changes made"); return 0; }
            var user = new AppUser { Id = Guid.NewGuid(), Email = email, DisplayName = Environment.GetEnvironmentVariable("STAFF_ADMIN_NAME") ?? "Academic office", Role = UserRole.admin, IsActive = true, CreatedAt = DateTimeOffset.UtcNow };
            user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, password);
            db.Users.Add(user);
            db.SaveChanges();
            Console.WriteLine("Created admin: " + email);
            return 0;
        }
        if (args.Length == 0)
        {
            Console.WriteLine("Команды: normalize-templates | verify | curriculum-template");
            return 1;
        }

        var root = args.Length > 1 ? args[1] : "templates";
        Directory.CreateDirectory(root);
        try
        {
            switch (args[0])
            {
                case "normalize-templates":
                    CreateContract(Path.Combine(root, "contract.docx"));
                    CreateDirection(Path.Combine(root, "direction.docx"));
                    WriteManifest(Path.Combine(root, "contract.json"), "contract", ContractTokens, ["component_rows", "premises_rows"], 3);
                    WriteManifest(Path.Combine(root, "direction.json"), "direction", DirectionTokens, [], 1);
                    Console.WriteLine("Шаблоны созданы: " + root);
                    break;
                case "verify":
                    var renderer = new DocxRenderer(new Microsoft.Extensions.Options.OptionsWrapper<TemplateOptions>(new TemplateOptions { Root = root }));
                    foreach (var (file, type) in new[] { ("contract.docx", "contract"), ("direction.docx", "direction") })
                    {
                        var issues = renderer.ValidateTemplate(Path.Combine(root, file), type);
                        if (issues.Count > 0)
                        {
                            foreach (var issue in issues) Console.WriteLine("ОШИБКА: " + issue);
                            return 2;
                        }
                        Console.WriteLine($"{file}: OK");
                    }
                    break;
                case "curriculum-template":
                    var path = args.Length > 2 ? args[2] : Path.Combine(root, "curriculum-import.xlsx");
                    var excel = new PracticeManager.Staff.Infrastructure.Spreadsheets.ExcelService();
                    File.WriteAllBytes(path, excel.CreateCurriculumTemplate());
                    Console.WriteLine("XLSX-шаблон создан: " + path);
                    break;
                default:
                    Console.WriteLine("Неизвестная команда: " + args[0]);
                    return 1;
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("ОШИБКА: " + ex.Message);
            return 2;
        }
    }

    private static readonly string[] ContractTokens =
    [
        "college_full_name", "college_legal_address", "college_actual_address", "college_phone", "college_email",
        "college_director_position", "college_director_position_genitive", "college_director_full_name",
        "college_director_name_genitive", "college_director_short_name", "college_director_authority",
        "college_director_acting_form", "contract_number", "contract_date", "contract_date_long", "contract_city",
        "contract_valid_from", "contract_valid_to", "organization_full_name", "organization_name_quoted",
        "organization_legal_form_genitive", "organization_inn", "organization_kpp", "organization_ogrn",
        "organization_okpo", "organization_okved", "organization_legal_address", "organization_postal_address",
        "organization_phone", "organization_email", "organization_contact_person", "organization_contact_person_position",
        "organization_contact_person_phone", "organization_director_position", "organization_director_position_genitive",
        "organization_director_full_name", "organization_director_name_genitive", "organization_director_short_name",
        "organization_director_authority", "organization_director_acting_form", "program_level", "program_kind",
        "program_code", "program_name", "qualification", "year"
    ];

    private static readonly string[] DirectionTokens =
    [
        "college_full_name", "college_legal_address", "college_director_position", "college_director_short_name",
        "direction_number", "direction_date", "student_dative_full_name", "student_genitive_full_name", "student_group",
        "specialty_code", "specialty_name", "student_course", "education_form", "practice_name", "practice_type",
        "professional_module", "practice_hours", "date_start", "date_end", "organization_full_name",
        "organization_legal_address", "organization_inn", "organization_supervisor_full_name",
        "organization_supervisor_position", "college_supervisor_full_name", "college_supervisor_position",
        "college_supervisor_short_name", "city", "year"
    ];

    private static void WriteManifest(string path, string code, string[] tokens, string[] blocks, int sections)
    {
        var manifest = new TemplateManifest
        {
            Code = code,
            DocumentType = code,
            Version = 1,
            Tokens = [.. tokens],
            Blocks = [.. blocks],
            Sections = sections,
            Sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.ChangeExtension(path, ".docx")))).ToLowerInvariant()
        };
        File.WriteAllText(path, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void CreateContract(string path)
    {
        using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var part = document.AddMainDocumentPart();
        part.Document = new Document(new Body());
        var body = part.Document.Body!;

        body.Append(Paragraph("ДОГОВОР О ПРАКТИЧЕСКОЙ ПОДГОТОВКЕ ОБУЧАЮЩИХСЯ", true, JustificationValues.Center));
        body.Append(Paragraph("{{college_full_name}}, именуемое в дальнейшем «Организация», в лице {{college_director_position}} {{college_director_name_genitive}}, действующего на основании {{college_director_authority}}, с одной стороны, и", false));
        body.Append(Paragraph("{{organization_legal_form_genitive}} «{{organization_name_quoted}}», именуемое в дальнейшем «Профильная организация», в лице {{organization_director_position}} {{organization_director_name_genitive}}, действующего на основании {{organization_director_authority}}, с другой стороны, заключили настоящий Договор о нижеследующем.", false));
        body.Append(Paragraph($"г. {{{{contract_city}}}}                                                                    «{{{{contract_date}}}}»", false));
        body.Append(Paragraph("1. ПРЕДМЕТ ДОГОВОРА", true));
        body.Append(Paragraph("1.1. Предметом настоящего Договора является организация практической подготовки обучающихся по образовательной программе {{program_level}} {{program_kind}} {{program_code}} {{program_name}}, квалификация {{qualification}}.", false));
        body.Append(Paragraph("1.2. Сроки практической подготовки и количество обучающихся указываются в Приложении 1 к настоящему Договору, являющемся его неотъемлемой частью.", false));
        body.Append(Paragraph("2. ОБЯЗАННОСТИ СТОРОН", true));
        body.Append(Paragraph("2.1. Организация направляет обучающихся в Профильную организацию для прохождения практической подготовки и обеспечивает сопровождение практики.", false));
        body.Append(Paragraph("2.2. Профильная организация обеспечивает доступ обучающихся к рабочим местам, предоставляет помещения, указанные в Приложении 2, и назначает руководителя практики.", false));
        body.Append(Paragraph("3. РЕКВИЗИТЫ СТОРОН", true));
        body.Append(Paragraph("Организация: {{college_full_name}}, {{college_legal_address}}, фактический адрес: {{college_actual_address}}, тел. {{college_phone}}, {{college_email}}.", false));
        body.Append(Paragraph("Профильная организация: {{organization_full_name}}, {{organization_legal_address}}, почтовый адрес: {{organization_postal_address}}, ИНН/КПП {{organization_inn}}/{{organization_kpp}}, ОГРН {{organization_ogrn}}, ОКПО {{organization_okpo}}, ОКВЭД {{organization_okved}}, тел. {{organization_phone}}, {{organization_email}}.", false));
        body.Append(Paragraph("4. СРОК ДЕЙСТВИЯ", true));
        body.Append(Paragraph("4.1. Договор действует с {{contract_valid_from}} по {{contract_valid_to}}. Дата подписания: {{contract_date_long}}.", false));
        body.Append(Paragraph("5. ПОДПИСИ СТОРОН", true));
        body.Append(Paragraph("{{organization_director_position}} ______________ / {{organization_director_short_name}}                 М.П.", false));
        body.Append(Paragraph("{{college_director_position}} ______________ / {{college_director_short_name}}                 М.П.", false));

        body.Append(SectionBreak(false));

        body.Append(Paragraph("ПРИЛОЖЕНИЕ 1 к Договору № {{contract_number}} от {{contract_date}}", true, JustificationValues.Center));
        body.Append(Paragraph("Компоненты образовательной программы и сроки практической подготовки", false));
        var componentTable = new Table();
        componentTable.Append(Row("Компонент образовательной программы", "Код, направление подготовки", "Вид и тип практики", "Курс, форма обучения", "Количество обучающихся", "Сроки практической подготовки"));
        componentTable.Append(Row("{{#component_rows}}"));
        componentTable.Append(Row("{{component_name}}", "{{component_program}}", "{{component_practice_type}}", "{{component_course_form}}", "{{component_students_count}}", "{{component_period}}"));
        componentTable.Append(Row("{{/component_rows}}"));
        body.Append(componentTable);

        body.Append(SectionBreak(true));

        body.Append(Paragraph("ПРИЛОЖЕНИЕ 2 к Договору № {{contract_number}} от {{contract_date}}", true, JustificationValues.Center));
        body.Append(Paragraph("Помещения для практической подготовки", false));
        var premiseTable = new Table();
        premiseTable.Append(Row("Наименование помещения", "Адрес"));
        premiseTable.Append(Row("{{#premises_rows}}"));
        premiseTable.Append(Row("{{premises_name}}", "{{premises_address}}"));
        premiseTable.Append(Row("{{/premises_rows}}"));
        body.Append(premiseTable);
        body.Append(Paragraph("{{organization_contact_person}}, {{organization_contact_person_position}}, тел. {{organization_contact_person_phone}}", false));
        body.Append(SectionProperties(false));
    }

    private static void CreateDirection(string path)
    {
        using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var part = document.AddMainDocumentPart();
        part.Document = new Document(new Body());
        var body = part.Document.Body!;
        body.Append(Paragraph("{{college_full_name}}", true, JustificationValues.Center));
        body.Append(Paragraph("{{college_legal_address}}", false, JustificationValues.Center));
        body.Append(Paragraph(string.Empty));
        body.Append(Paragraph("НАПРАВЛЕНИЕ НА ПРАКТИКУ", true, JustificationValues.Center));
        body.Append(Paragraph("№ {{direction_number}} от {{direction_date}}", false, JustificationValues.Center));
        body.Append(Paragraph(string.Empty));
        body.Append(Paragraph("Выдан обучающемуся(щейся) {{student_dative_full_name}},", false));
        body.Append(Paragraph("группа {{student_group}}, специальность {{specialty_code}} {{specialty_name}},", false));
        body.Append(Paragraph("курс {{student_course}}, {{education_form}} форма обучения.", false));
        body.Append(Paragraph(string.Empty));
        body.Append(Paragraph("Направляется в {{organization_full_name}}", false));
        body.Append(Paragraph("(адрес: {{organization_legal_address}}, ИНН {{organization_inn}})", false));
        body.Append(Paragraph("для прохождения практики «{{practice_name}}»", false));
        body.Append(Paragraph("(вид практики: {{practice_type}})", false));
        body.Append(Paragraph("по профессиональному модулю {{professional_module}}", false));
        body.Append(Paragraph("в период с {{date_start}} по {{date_end}} ({{practice_hours}} ч).", false));
        body.Append(Paragraph(string.Empty));
        body.Append(Paragraph("Руководитель практики от колледжа:", false));
        body.Append(Paragraph("{{college_supervisor_full_name}}, {{college_supervisor_position}}.", false));
        body.Append(Paragraph("Руководитель практики от организации:", false));
        body.Append(Paragraph("{{organization_supervisor_full_name}}, {{organization_supervisor_position}}.", false));
        body.Append(Paragraph(string.Empty));
        body.Append(Paragraph("{{college_director_position}} ______________ / {{college_director_short_name}}", false));
        body.Append(Paragraph("Руководитель практики ______________ / {{college_supervisor_short_name}}", false));
        body.Append(Paragraph(string.Empty));
        body.Append(Paragraph("М.П.", false));
        body.Append(Paragraph(string.Empty));
        body.Append(Paragraph("{{city}}, {{year}}", false));
        body.Append(SectionProperties(false));
    }

    private static Paragraph Paragraph(string text, bool bold = false, JustificationValues? justification = null)
    {
        var properties = new ParagraphProperties();
        if (justification is not null) properties.Append(new Justification { Val = justification });
        var runProperties = new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new FontSize { Val = "24" });
        if (bold) runProperties.Append(new Bold());
        return new Paragraph(properties, new Run(runProperties, new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
    }

    private static TableRow Row(params string[] cells)
    {
        var row = new TableRow();
        foreach (var value in cells)
        {
            var cell = new TableCell(new Paragraph(new Run(new Text(value) { Space = SpaceProcessingModeValues.Preserve })));
            cell.Append(new TableCellProperties(new TableCellWidth { Type = TableWidthUnitValues.Auto }));
            row.Append(cell);
        }
        return row;
    }

    private static Paragraph SectionBreak(bool landscape)
        => new(new ParagraphProperties(SectionProperties(landscape)));

    private static SectionProperties SectionProperties(bool landscape)
    {
        var properties = new SectionProperties();
        properties.Append(new PageSize
        {
            Width = landscape ? 16840U : 11906U,
            Height = landscape ? 11906U : 16838U,
            Orient = landscape ? PageOrientationValues.Landscape : PageOrientationValues.Portrait
        });
        properties.Append(new PageMargin
        {
            Left = landscape ? 720U : 1701U, Right = landscape ? 720U : 850U,
            Top = 1134, Bottom = 1134, Header = 709, Footer = 709
        });
        if (properties.Parent is null) properties.Append(new SectionType { Val = SectionMarkValues.NextPage });
        return properties;
    }
}
