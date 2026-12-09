import { mkdir, readFile, rename, writeFile } from "node:fs/promises";
import path from "node:path";
import { randomUUID } from "node:crypto";
import type { Role, Row, StaffUser, Value } from "./model";
import { ensureStagePeriods, demoPeriodDates } from "./stage-model";

export type MockFile = { id: string; name: string; type: string; data: string };
export type MockStore = {
  tables: Record<string, Row[]>;
  files: Record<string, MockFile>;
  users: (StaffUser & { password: string })[];
  sessions: Record<string, { userId: string; expires: number }>;
};
const id = (n: number) =>
  `10000000-0000-4000-8000-${String(n).padStart(12, "0")}`;
const now = () => new Date().toISOString();

export function samplePdf(title = "PRACTICE REPORT"): string {
  const safeTitle = title.replace(/[^a-zA-Z0-9 .:/-]/g, "");
  const content = `BT /F1 18 Tf 60 760 Td (${safeTitle}) Tj 0 -35 Td /F1 12 Tf (Student: Ivanov Maksim) Tj 0 -25 Td (Professional module 02) Tj 0 -25 Td (Work completed: software development and testing.) Tj 0 -45 Td (Supervisor review copy - demonstration document) Tj ET`;
  const objects = [
    "<< /Type /Catalog /Pages 2 0 R >>",
    "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
    "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
    `<< /Length ${content.length} >>\nstream\n${content}\nendstream`,
  ];
  let pdf = "%PDF-1.4\n";
  const offsets = [0];
  objects.forEach((object, i) => {
    offsets.push(Buffer.byteLength(pdf));
    pdf += `${i + 1} 0 obj\n${object}\nendobj\n`;
  });
  const xref = Buffer.byteLength(pdf);
  pdf += `xref\n0 6\n0000000000 65535 f \n${offsets
    .slice(1)
    .map((o) => `${String(o).padStart(10, "0")} 00000 n \n`)
    .join("")}trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n${xref}\n%%EOF`;
  return Buffer.from(pdf).toString("base64");
}

function seed(): MockStore {
  const tables: Record<string, Row[]> = {
    specialties: [
      {
        id: id(1),
        code: "09.02.07",
        name: "Информационные системы и программирование",
        qualification: "Разработчик программного обеспечения",
      },
    ],
    groups: [
      {
        id: id(10),
        name: "ИС-21",
        specialtyId: id(1),
        admissionYear: 2024,
        graduationYear: 2028,
      },
      {
        id: id(11),
        name: "ИС-22",
        specialtyId: id(1),
        admissionYear: 2025,
        graduationYear: 2029,
      },
    ],
    teachers: [
      {
        id: id(20),
        lastName: "Иванов",
        firstName: "Пётр",
        middleName: "Петрович",
        position: "Преподаватель",
        email: "teacher@example.com",
        phone: "+7 (900) 100-10-10",
        telegram: "@ivanov_pp",
        whatsapp: "+7 (900) 100-10-10",
        vk: "vk.com/ivanov.pp",
      },
      {
        id: id(21),
        lastName: "Смирнова",
        firstName: "Анна",
        middleName: "Викторовна",
        position: "Руководитель практики",
        email: "smirnova@example.com",
        phone: "+7 (900) 200-20-20",
        telegram: "@smirnova_av",
        whatsapp: "",
        vk: "",
      },
    ],
    students: [
      "Иванов Максим Сергеевич",
      "Петрова Анна Дмитриевна",
      "Смирнов Илья Андреевич",
      "Кузнецова Мария Алексеевна",
      "Соколов Дмитрий Игоревич",
      "Волкова Екатерина Павловна",
    ].map((full, i) => {
      const [lastName, firstName, middleName] = full.split(" ");
      return {
        id: id(30 + i),
        lastName,
        firstName,
        middleName,
        groupId: id(i < 4 ? 10 : 11),
        studentNumber: `ИС-2024-${i + 1}`,
        email: `student${i + 1}@example.com`,
        phone: "",
        fullNameDative: "",
        fullNameGenitive: "",
      };
    }),
    organizations: [
      {
        id: id(40),
        name: "ООО «Альфа»",
        fullName: "Общество с ограниченной ответственностью «Альфа»",
        shortName: "ООО «Альфа»",
        legalForm: "Общество с ограниченной ответственностью",
        legalFormGenitive: "Общества с ограниченной ответственностью",
        inn: "3906123456",
        kpp: "390601001",
        ogrn: "1023900000001",
        ogrnip: "",
        okpo: "12345678",
        okved: "62.01",
        website: "https://alfa.example",
        legalAddress: "г. Калининград, ул. Советская, д. 1",
        actualAddress: "г. Калининград, ул. Советская, д. 1",
        postalAddress: "236000, г. Калининград, ул. Советская, д. 1",
        contactPerson: "Сидоров Алексей Николаевич",
        contactPersonPosition: "Менеджер по работе с учебными заведениями",
        contactPersonPhone: "+7 (4012) 55-10-11",
        phone: "+7 (4012) 55-10-10",
        email: "practice@alfa.example",
        directorFullName: "Сидоров Алексей Николаевич",
        directorShortName: "Сидоров А. Н.",
        directorPosition: "Директор",
        directorPositionGenitive: "Директора",
        directorNameGenitive: "Сидорова Алексея Николаевича",
        directorAuthority: "Устава",
        directorActingForm: "действующий на основании",
        practiceSupervisorFullName: "Сидоров Алексей Николаевич",
        practiceSupervisorPosition: "Руководитель отдела разработки",
        practiceSupervisorPhone: "+7 (900) 000-00-00",
        practiceSupervisorEmail: "supervisor@alfa.example",
      },
      {
        id: id(41),
        name: "АО «Бета Софт»",
        fullName: "Акционерное общество «Бета Софт»",
        shortName: "АО «Бета Софт»",
        legalForm: "Акционерное общество",
        legalFormGenitive: "Акционерного общества",
        inn: "3906123457",
        kpp: "390601002",
        ogrn: "1023900000002",
        okved: "62.02",
        website: "https://beta.example",
        actualAddress: "г. Калининград, ул. Ленина, д. 12",
        postalAddress: "236000, г. Калининград, ул. Ленина, д. 12",
        contactPerson: "Орлова Ирина Викторовна",
        contactPersonPosition: "Офис-менеджер",
        contactPersonPhone: "+7 (4012) 55-20-21",
        phone: "+7 (4012) 55-20-20",
        email: "office@beta.example",
        directorFullName: "Орлов Сергей Петрович",
        directorShortName: "Орлов С. П.",
        directorPosition: "Генеральный директор",
        directorPositionGenitive: "Генерального директора",
        directorNameGenitive: "Орлова Сергея Петровича",
        directorAuthority: "Устава",
        directorActingForm: "действующий на основании",
        practiceSupervisorFullName: "Орлова Ирина Викторовна",
        practiceSupervisorPosition: "Руководитель практики",
        practiceSupervisorPhone: "+7 (900) 200-30-30",
        practiceSupervisorEmail: "practice@beta.example",
      },
    ],
    "professional-modules": [
      {
        id: id(50),
        code: "ПМ.01",
        name: "Разработка программных модулей",
        specialtyId: id(1),
      },
      {
        id: id(51),
        code: "ПМ.02",
        name: "Осуществление интеграции программных модулей",
        specialtyId: id(1),
      },
    ],
    "practice-types": [
      { id: id(60), name: "Учебная практика", description: "" },
      { id: id(61), name: "Производственная практика", description: "" },
    ],
    "document-types": [
      { id: id(70), code: "report", name: "Отчёт по практике" },
      { id: id(71), code: "diary", name: "Дневник практики" },
      { id: id(72), code: "characteristic", name: "Характеристика" },
    ],
    "curriculum-plans": [
      {
        id: id(80),
        academicYear: "2026/2027",
        specialtyId: id(1),
        admissionYear: 2024,
        status: "active",
        notes: "План практической подготовки",
        createdAt: now(),
      },
    ],
    "curriculum-practices": [
      {
        id: id(81),
        curriculumPlanId: id(80),
        professionalModuleId: id(50),
        practiceTypeId: id(60),
        name: "УП01",
        course: 2,
        semester: 4,
        hours: 72,
        plannedStart: "2026-11-02",
        plannedEnd: "2026-11-15",
        sortOrder: 1,
      },
      {
        id: id(82),
        curriculumPlanId: id(80),
        professionalModuleId: id(51),
        practiceTypeId: id(61),
        name: "ПП02",
        course: 3,
        semester: 6,
        hours: 144,
        plannedStart: "2026-12-01",
        plannedEnd: "2026-12-28",
        sortOrder: 2,
      },
    ],
    practices: [
      {
        id: id(90),
        name: "ПП02 · Интеграция программных модулей",
        groupId: id(10),
        teacherId: id(20),
        practiceTypeId: id(61),
        curriculumPracticeId: id(82),
        professionalModule: "ПМ.02",
        course: 3,
        hours: 144,
        startDate: "2026-12-01",
        endDate: "2026-12-28",
        status: "active",
      },
      {
        id: id(91),
        name: "УП01 · Разработка программных модулей",
        groupId: id(10),
        teacherId: id(20),
        practiceTypeId: id(60),
        curriculumPracticeId: id(81),
        professionalModule: "ПМ.01",
        course: 2,
        hours: 72,
        startDate: "2026-11-02",
        endDate: "2026-11-15",
        status: "completed",
      },
      {
        id: id(92),
        name: "ПП02 · Производственная практика",
        groupId: id(11),
        teacherId: id(21),
        practiceTypeId: id(61),
        professionalModule: "ПМ.02",
        course: 2,
        hours: 144,
        startDate: "2027-02-01",
        endDate: "2027-02-28",
        status: "planned",
      },
    ],
    stages: [],
    participants: [],
    "participant-stages": [],
    documents: [],
    versions: [],
    reviews: [],
    tasks: [],
    diary: [],
    assessments: [],
    assignments: [],
    files: [],
    contracts: [
      {
        id: id(200),
        number: "010926",
        organizationId: id(40),
        startDate: "2026-09-01",
        endDate: "2027-08-31",
        status: "active",
        notes: "Практическая подготовка студентов",
        practiceIds: [id(90)],
      },
      {
        id: id(201),
        number: "010127",
        organizationId: id(41),
        startDate: "2027-01-01",
        endDate: "2027-12-31",
        status: "draft",
        notes: "",
        practiceIds: [],
      },
    ],
    "document-templates": [],
    notifications: [
      {
        id: id(300),
        title: "Документы ожидают проверки",
        message: "ИС-21 · новые работы студентов по ПП02",
        isRead: false,
        createdAt: now(),
        userId: id(500),
        link: "/staff/documents",
      },
    ],
    "audit-logs": [],
    settings: [
      {
        id: id(400),
        fullName: "Янтарный технический колледж",
        shortName: "ЯТК",
        collegeType: "Колледж",
        city: "Калининград",
        legalAddress: "ул. Советская, д. 1",
        actualAddress: "ул. Советская, д. 1",
        phone: "+7 (4012) 00-00-00",
        email: "info@example.com",
        directorFullName: "Козлов Виктор Иванович",
        directorPosition: "Директор",
        programLevel: "СПО",
        programKind: "Основная образовательная программа",
        colleges: [
          {
            id: id(401),
            fullName: "Калининградский техникум информационных технологий",
            shortName: "КТИТ",
            collegeType: "Техникум",
            city: "Калининград",
            legalAddress: "ул. Лесная, д. 7",
            phone: "+7 (4012) 00-00-01",
            email: "info@ktit.example",
          },
        ],
      },
    ],
  };
  const files: Record<string, MockFile> = {};
  tables.practices.forEach((practice, p) => {
    const count = p === 1 ? 2 : 4;
    for (let s = 0; s < count; s++)
      tables.stages.push({
        id: id(1000 + p * 10 + s),
        practiceId: practice.id,
        order: s + 1,
        name: `Этап ${s + 1}`,
        ...demoPeriodDates(practice, s + 1),
        plannedHours: Number(practice.hours),
        description: "",
      });
    tables.students
      .filter((student) => student.groupId === practice.groupId)
      .forEach((student, i) => {
        const participant = id(2000 + p * 100 + i);
        tables.participants.push({
          id: participant,
          practiceId: practice.id,
          studentId: student.id,
          organizationId: i === 3 ? null : id(i % 2 ? 41 : 40),
          externalSupervisorName: "Сидоров Алексей Николаевич",
          externalSupervisorPosition: "Руководитель отдела",
          externalSupervisorPhone: "+7 (900) 000-00-00",
          status:
            practice.status === "completed"
              ? "completed"
              : practice.status === "active"
                ? "inProgress"
                : "assigned",
          currentStageId: id(1000 + p * 10 + (p === 0 ? 1 : 0)),
        });
        tables.stages
          .filter((s) => s.practiceId === practice.id)
          .forEach((stage, s) =>
            tables["participant-stages"].push({
              id: randomUUID(),
              participantId: participant,
              stageId: stage.id,
              status:
                p === 1
                  ? "completed"
                  : p === 0 && s === 0
                    ? "completed"
                    : p === 0 && s === 1
                      ? "inProgress"
                      : "notStarted",
              completedHours:
                p === 1
                  ? stage.plannedHours
                  : p === 0 && s === 0
                    ? stage.plannedHours
                    : 0,
            }),
          );
        tables.tasks.push({
          id: randomUUID(),
          participantId: participant,
          practiceId: practice.id,
          title: "Разработать и протестировать программный модуль",
          description:
            "Реализовать модуль, подготовить тесты и описать результаты.",
          deadline: "2026-12-15",
          status: p === 1 ? "accepted" : i === 0 ? "submitted" : "inProgress",
          teacherComment: "",
          isGroup: false,
          createdAt: now(),
        });
        tables.diary.push({
          id: randomUUID(),
          participantId: participant,
          date: "2026-12-04",
          workDescription:
            "Настройка среды разработки, изучение проекта и подготовка тестовых данных.",
          supervisorMark: "",
          sortOrder: 1,
        });
        tables.assignments.push({
          id: randomUUID(),
          participantId: participant,
          title: "Индивидуальное задание на практику",
          instructorContent:
            "Разработка, интеграция и тестирование программного модуля.",
          requirements: "Рабочий модуль, результаты тестирования, отчёт.",
          completedTasks:
            "Реализован интерфейс модуля и проведено тестирование.",
          acquiredSkills: "Разработка API, интеграционные тесты.",
          didacticUnits: "Интеграция программных модулей.",
          status: i === 0 ? "submitted" : "inProgress",
          reportSubmittedAt: i === 0 ? now() : null,
        });
        tables["document-types"].forEach((type, d) => {
          const doc = id(3000 + p * 100 + i * 10 + d);
          const status =
            p === 1
              ? "accepted"
              : i === 0 && d === 0
                ? "submitted"
                : i === 1 && d === 0
                  ? "returned"
                  : d === 2
                    ? "notUploaded"
                    : "accepted";
          const version = randomUUID();
          if (status !== "notUploaded") {
            files[version] = {
              id: version,
              name: `${type.code}-${student.studentNumber}.pdf`,
              type: "application/pdf",
              data: samplePdf(),
            };
            tables.versions.push({
              id: version,
              documentId: doc,
              versionNumber: 1,
              fileName: files[version].name,
              contentType: "application/pdf",
              sizeBytes: Buffer.from(files[version].data, "base64").length,
              createdAt: now(),
              fileId: version,
              source: "uploaded",
            });
          }
          tables.documents.push({
            id: doc,
            participantId: participant,
            documentTypeId: type.id,
            name: type.name,
            status,
            printStatus:
              status === "submitted"
                ? "submitted"
                : status === "accepted"
                  ? "accepted"
                  : "notSubmitted",
            dueDate: "2026-12-20",
            currentVersionId: status === "notUploaded" ? null : version,
            isRequired: true,
            updatedAt: now(),
          });
          if (status === "returned")
            tables.reviews.push({
              id: randomUUID(),
              documentId: doc,
              documentVersionId: version,
              decision: "return",
              comment: "Добавьте результаты тестирования и выводы.",
              authorName: "Иванов П. П.",
              createdAt: now(),
            });
        });
      });
  });
  const seededContract = tables.contracts.find(
    (contract) => contract.id === id(200),
  );
  if (seededContract)
    seededContract.participantIds = tables.participants
      .filter((participant) => participant.practiceId === id(90))
      .slice(0, 2)
      .map((participant) => participant.id);
  return {
    tables,
    files,
    users: [
      {
        id: id(500),
        email: "teacher@example.com",
        displayName: "Иванов Пётр Петрович",
        role: "teacher" as Role,
        teacherId: id(20),
        password: "Teacher123!",
      },
      {
        id: id(501),
        email: "admin@example.com",
        displayName: "Учебная часть",
        role: "admin" as Role,
        teacherId: null,
        password: "Admin123!",
      },
    ],
    sessions: {},
  };
}

type Runtime = { queue: Promise<unknown>; data?: MockStore };
const root = globalThis as typeof globalThis & { staffMockRuntime?: Runtime };
const runtime = (root.staffMockRuntime ??= { queue: Promise.resolve() });
const storePath = () =>
  process.env.STAFF_MOCK_STORE ??
  path.join(process.cwd(), ".next", "cache", "staff-demo.json");
export async function withStore<T>(
  write: boolean,
  action: (store: MockStore) => Promise<T> | T,
): Promise<T> {
  const operation = runtime.queue.then(async () => {
    if (!runtime.data) {
      try {
        runtime.data = JSON.parse(
          await readFile(/* turbopackIgnore: true */ storePath(), "utf8"),
        ) as MockStore;
      } catch (error) {
        if ((error as NodeJS.ErrnoException).code !== "ENOENT") throw error;
        runtime.data = seed();
      }
    }
    runtime.data.tables["practice-catalog"] ??= runtime.data.tables[
      "curriculum-practices"
    ].map((row) => ({
      ...row,
      id: randomUUID(),
      specialtyId: runtime.data!.tables.specialties[0].id,
    }));
    runtime.data.tables["document-requirements"] ??= runtime.data.tables[
      "practice-types"
    ].flatMap((type) =>
      runtime.data!.tables["document-types"].map((document) => ({
        id: randomUUID(),
        practiceTypeId: type.id,
        documentTypeId: document.id,
        isRequired: true,
        stageOrder: 1,
      })),
    );
    ensureStagePeriods(runtime.data);
    for (const teacher of runtime.data.tables.teachers ?? []) {
      teacher.telegram ??= "";
      teacher.whatsapp ??= "";
      teacher.vk ??= "";
    }
    for (const organization of runtime.data.tables.organizations ?? []) {
      for (const key of [
        "fullName",
        "shortName",
        "legalForm",
        "legalFormGenitive",
        "kpp",
        "ogrnip",
        "okpo",
        "okved",
        "website",
        "postalAddress",
        "contactPersonPosition",
        "contactPersonPhone",
        "directorShortName",
        "directorPositionGenitive",
        "directorNameGenitive",
        "directorAuthority",
        "directorActingForm",
        "practiceSupervisorFullName",
        "practiceSupervisorPosition",
        "practiceSupervisorPhone",
        "practiceSupervisorEmail",
      ])
        organization[key] ??= "";
    }
    for (const settings of runtime.data.tables.settings ?? []) {
      settings.collegeType ??= "Колледж";
      settings.colleges ??= [];
    }
    const working = write ? structuredClone(runtime.data) : runtime.data;
    const result = await action(working);
    if (write) {
      await mkdir(path.dirname(storePath()), { recursive: true });
      const temporary = `${storePath()}.${randomUUID()}.tmp`;
      await writeFile(temporary, JSON.stringify(working), "utf8");
      await rename(temporary, storePath());
      runtime.data = working;
    }
    return result;
  });
  runtime.queue = operation.catch(() => undefined);
  return operation;
}
export function audit(
  store: MockStore,
  user: StaffUser,
  action: string,
  entity: string,
  entityId: string,
) {
  store.tables["audit-logs"].unshift({
    id: randomUUID(),
    createdAt: now(),
    actor: user.displayName,
    action,
    entity,
    entityId,
  });
}
export const publicUser = (user: StaffUser): StaffUser => ({
  id: user.id,
  email: user.email,
  displayName: user.displayName,
  role: user.role,
  teacherId: user.teacherId,
  mode: "mock",
});
export const rowObject = (value: Value | undefined): Record<string, Value> =>
  value && typeof value === "object" && !Array.isArray(value) ? value : {};
