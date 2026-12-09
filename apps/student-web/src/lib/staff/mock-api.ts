import { randomUUID } from "node:crypto";
import { stageRequest, workspaceRows } from "./stage-api";
import { materializeDocuments } from "./stage-model";
import {
  resources,
  extraFields,
  displayName,
  type Row,
  type StaffUser,
  type Value,
} from "./model";
import {
  audit,
  publicUser,
  samplePdf,
  withStore,
  type MockStore,
} from "./mock-store";

class ApiFailure extends Error {
  constructor(
    public status: number,
    message: string,
  ) {
    super(message);
  }
}
function fail(status: number, message: string): never {
  throw new ApiFailure(status, message);
}
const json = (value: unknown, status = 200) =>
  Response.json(value, {
    status,
    headers: { "X-Staff-Mode": "mock", "Cache-Control": "no-store" },
  });
const one = (store: MockStore, table: string, id: string) =>
  store.tables[table]?.find((r) => r.id === id) ??
  fail(404, "Запись не найдена.");
function contractParticipants(store: MockStore, contract: Row): Row[] {
  const practiceIds = Array.isArray(contract.practiceIds)
    ? contract.practiceIds.map(String)
    : [];
  const explicit = Array.isArray(contract.participantIds)
    ? contract.participantIds.map(String)
    : null;
  const participants = store.tables.participants.filter((participant) =>
    explicit
      ? explicit.includes(participant.id)
      : practiceIds.includes(String(participant.practiceId)),
  );
  return participants.map((participant) => {
    const student = store.tables.students.find(
      (item) => item.id === participant.studentId,
    );
    const practice = store.tables.practices.find(
      (item) => item.id === participant.practiceId,
    );
    return {
      id: participant.id,
      practiceId: participant.practiceId,
      practiceName: practice?.name ?? "Практика",
      studentId: participant.studentId,
      fullName: student ? displayName(student) : "Студент",
      studentName: student ? displayName(student) : "Студент",
      status: participant.status,
      progressPercent: participant.progressPercent ?? 0,
    };
  });
}
const table = (store: MockStore, name: string) =>
  store.tables[name] ?? fail(404, "Раздел не найден.");
function practiceFor(
  store: MockStore,
  row: Row,
  resource: string,
): Row | undefined {
  if (resource === "practices") return row;
  if (row.practiceId)
    return store.tables.practices.find((p) => p.id === row.practiceId);
  if (row.participantId) {
    const participant = store.tables.participants.find(
      (p) => p.id === row.participantId,
    );
    return participant
      ? store.tables.practices.find((p) => p.id === participant.practiceId)
      : undefined;
  }
  return undefined;
}
function visible(
  store: MockStore,
  user: StaffUser,
  resource: string,
  row: Row,
): boolean {
  if (user.role === "admin") return true;
  if (resource === "notifications") return row.userId === user.id;
  if (
    [
      "practices",
      "participants",
      "documents",
      "tasks",
      "stages",
      "diary",
      "assignments",
      "assessments",
      "participant-stages",
    ].includes(resource)
  )
    return practiceFor(store, row, resource)?.teacherId === user.teacherId;
  if (resource === "organizations")
    return store.tables.participants.some(
      (p) =>
        p.organizationId === row.id &&
        practiceFor(store, p, "participants")?.teacherId === user.teacherId,
    );
  return false;
}
function requireAccess(
  store: MockStore,
  user: StaffUser,
  resource: string,
  row: Row,
) {
  if (!visible(store, user, resource, row))
    fail(403, "Нет доступа к этой записи.");
}
function validate(
  store: MockStore,
  resource: string,
  data: Record<string, Value>,
) {
  const fields = resources[resource]?.fields ?? extraFields[resource] ?? [];
  for (const field of fields) {
    const value = data[field.key];
    if (field.type === "multiselect") {
      if (
        value &&
        (!Array.isArray(value) ||
          value.some(
            (id) =>
              !store.tables[field.reference ?? ""]?.some(
                (row) => row.id === id,
              ),
          ))
      )
        fail(400, `Выберите существующие значения «${field.label}».`);
      continue;
    }
    if (
      field.required &&
      (value === null || value === undefined || value === "")
    )
      fail(400, `Заполните поле «${field.label}».`);
    if (
      field.type === "number" &&
      value !== null &&
      value !== undefined &&
      value !== "" &&
      (!Number.isFinite(Number(value)) || Number(value) < 0)
    )
      fail(400, `Поле «${field.label}» должно быть неотрицательным числом.`);
    if (
      field.reference &&
      value &&
      !store.tables[field.reference]?.some((row) => row.id === value)
    )
      fail(400, `Выберите существующее значение «${field.label}».`);
  }
  const start = data.startDate ?? data.plannedStart;
  const end = data.endDate ?? data.plannedEnd;
  if (start && end && String(start) > String(end))
    fail(400, "Дата окончания не может быть раньше даты начала.");
}
function list(
  store: MockStore,
  user: StaffUser,
  resource: string,
  url: URL,
  rows?: Row[],
) {
  let items = (rows ?? table(store, resource)).filter((row) =>
    visible(store, user, resource, row),
  );
  const search = (url.searchParams.get("search") ?? "").toLocaleLowerCase();
  const filters = [
    "status",
    "groupId",
    "teacherId",
    "practiceId",
    "participantId",
    "organizationId",
    "specialtyId",
  ];
  for (const key of filters) {
    const value = url.searchParams.get(key);
    if (value) items = items.filter((row) => row[key] === value);
  }
  if (search && resource !== "contracts")
    items = items.filter((row) =>
      Object.values(row).some(
        (value) =>
          typeof value === "string" &&
          value.toLocaleLowerCase().includes(search),
      ),
    );
  if (resource === "contracts") {
    const organizationName = (
      url.searchParams.get("organizationName") ?? ""
    ).toLocaleLowerCase();
    const inn = (url.searchParams.get("inn") ?? "").toLocaleLowerCase();
    items = items.filter((row) => {
      const organization = store.tables.organizations.find(
        (item) => item.id === row.organizationId,
      );
      if (inn && !String(organization?.inn ?? "").includes(inn)) return false;
      if (
        organizationName &&
        !`${organization?.name ?? ""} ${organization?.fullName ?? ""}`
          .toLocaleLowerCase()
          .includes(organizationName)
      )
        return false;
      if (!search) return true;
      return (
        String(row.number ?? "")
          .toLocaleLowerCase()
          .includes(search) ||
        `${organization?.name ?? ""} ${organization?.fullName ?? ""} ${organization?.inn ?? ""}`
          .toLocaleLowerCase()
          .includes(search)
      );
    });
  }
  const page = Math.max(1, Number(url.searchParams.get("page")) || 1),
    pageSize = Math.min(
      200,
      Math.max(1, Number(url.searchParams.get("pageSize")) || 25),
    );
  return {
    items: items.slice((page - 1) * pageSize, page * pageSize),
    page,
    pageSize,
    total: items.length,
  };
}
function fileResponse(store: MockStore, fileId: string) {
  const file = store.files[fileId] ?? fail(404, "Файл не найден.");
  return new Response(new Uint8Array(Buffer.from(file.data, "base64")), {
    headers: {
      "Content-Type": file.type,
      "Content-Disposition": `inline; filename*=UTF-8''${encodeURIComponent(file.name)}`,
      "Cache-Control": "no-store",
    },
  });
}
const safeCsv = (value: Value | undefined) => {
  let s = String(value ?? "");
  if (/^[=+@-]/.test(s)) s = `'${s}`;
  return `"${s.replaceAll('"', '""')}"`;
};

export async function mockStaffRequest(
  request: Request,
  segments: string[],
  token: string | undefined,
): Promise<Response> {
  const method = request.method,
    url = new URL(request.url),
    write = !["GET", "HEAD"].includes(method);
  let body: Record<string, Value> = {};
  let upload: File | null = null;
  try {
    if (
      write &&
      request.headers.get("content-type")?.includes("multipart/form-data")
    ) {
      const form = await request.formData();
      const value = form.get("file");
      upload = value instanceof File ? value : null;
      const meta = form.get("metadata");
      if (typeof meta === "string")
        body = JSON.parse(meta) as Record<string, Value>;
      for (const [key, value] of form.entries())
        if (typeof value === "string" && key !== "metadata") body[key] = value;
    } else if (
      write &&
      request.headers.get("content-type")?.includes("application/json")
    )
      body = (await request.json()) as Record<string, Value>;
    if (!body || typeof body !== "object" || Array.isArray(body))
      fail(400, "Ожидается JSON-объект.");
    return await withStore(write, async (store) => {
      const [resource, id, child, childId, action] = segments;
      if (resource === "auth" && id === "login" && method === "POST") {
        const account =
          store.users.find(
            (u) =>
              u.email.toLowerCase() === String(body.email).toLowerCase() &&
              u.password === body.password,
          ) ?? fail(401, "Неверный email или пароль.");
        const accessToken = randomUUID();
        store.sessions[accessToken] = {
          userId: account.id,
          expires: Date.now() + 8 * 3600000,
        };
        return json({ accessToken, user: publicUser(account) });
      }
      if (resource === "shared-templates" && method === "GET") {
        const templates = store.tables["document-templates"].filter(
          (t) => t.isActive && t.fileId && t.stageId,
        );
        if (id) {
          const template =
            templates.find((t) => t.id === id) ??
            fail(404, "Шаблон не опубликован.");
          return fileResponse(store, String(template.fileId));
        }
        return json(
          templates.map((t) => ({
            id: t.id,
            name: t.name,
            code: t.stageCode,
            professionalModule: t.professionalModule,
            isActive: true,
            downloadUrl: `/api/staff/shared-templates/${t.id}`,
          })),
        );
      }
      const session = token ? store.sessions[token] : undefined;
      if (!session || session.expires < Date.now())
        fail(401, "Войдите в кабинет сотрудника.");
      const user =
        store.users.find((u) => u.id === session.userId) ??
        fail(401, "Сессия завершена.");
      const admin = () => {
        if (user.role !== "admin")
          fail(403, "Операция доступна только учебной части.");
      };
      const changed = (entity: string, entityId: string) =>
        audit(store, user, method, entity, entityId);
      const stageResponse = await stageRequest(
        store,
        user,
        segments,
        method,
        body,
        upload,
      );
      if (stageResponse) return stageResponse;
      if (resource === "auth") {
        if (id === "logout") {
          delete store.sessions[token!];
          return new Response(null, { status: 204 });
        }
        if (id === "me" && method === "GET") return json(publicUser(user));
        if (id === "change-password" && method === "POST") {
          if (body.currentPassword !== user.password)
            fail(400, "Текущий пароль неверен.");
          if (String(body.newPassword).length < 8)
            fail(400, "Пароль должен содержать минимум 8 символов.");
          user.password = String(body.newPassword);
          return json({ ok: true });
        }
      }
      if (resource === "lookups" && method === "GET") {
        const result: Record<string, Row[]> = {};
        for (const name of [
          "groups",
          "students",
          "teachers",
          "specialties",
          "practice-types",
          "document-types",
          "professional-modules",
          "organizations",
          "curriculum-practices",
          "practices",
          "participants",
        ]) {
          let rows = table(store, name);
          if (user.role !== "admin") {
            if (["practices", "participants", "organizations"].includes(name))
              rows = rows.filter((row) => visible(store, user, name, row));
            if (name === "students") {
              const ids = new Set(
                store.tables.participants
                  .filter((p) => visible(store, user, "participants", p))
                  .map((p) => p.studentId),
              );
              rows = rows.filter((row) => ids.has(row.id));
            }
          }
          result[name] = rows.map((row) => ({
            ...row,
            name:
              name === "participants"
                ? `${displayName(one(store, "students", String(row.studentId)))} · ${displayName(one(store, "practices", String(row.practiceId)))}`
                : displayName(row),
          }));
        }
        return json(result);
      }
      if (resource === "dashboard" && method === "GET") {
        const workspace = workspaceRows(store, user);
        const practices = workspace.stages
          .filter((s) => s.status === "inProgress")
          .map((stage) => ({
            ...workspace.practices.find((p) => p.id === stage.practiceId)!,
            id: stage.id,
            practiceId: stage.practiceId,
            name: `${stage.code} · ${workspace.practices.find((p) => p.id === stage.practiceId)?.name}`,
            startDate: stage.plannedStart,
            endDate: stage.plannedEnd,
            status: "inProgress",
          }));
        const participants = store.tables.participants.filter((r) =>
          visible(store, user, "participants", r),
        );
        const documents = store.tables.documents.filter((r) =>
          visible(store, user, "documents", r),
        );
        return json({
          practices,
          participants: new Set(participants.map((p) => p.studentId)).size,
          reviewQueue: workspaceRows(store, user).documents.filter(
            (d) => d.status === "submitted",
          ),
          returned: documents.filter((d) => d.status === "returned").length,
          missingPlacements: participants.filter((p) => !p.organizationId),
          deadlines: workspaceRows(store, user)
            .documents.filter(
              (t) =>
                t.dueDate &&
                !["accepted", "submitted"].includes(String(t.status)) &&
                t.stageStatus !== "completed",
            )
            .sort((a, b) => String(a.dueDate).localeCompare(String(b.dueDate))),
        });
      }
      if (
        method === "GET" &&
        id &&
        resource === "organizations" &&
        child === "contracts"
      ) {
        const organization = one(store, "organizations", id);
        requireAccess(store, user, "organizations", organization);
        return json({
          organization,
          contracts: store.tables.contracts.filter(
            (contract) => contract.organizationId === id,
          ),
        });
      }
      if (
        method === "GET" &&
        id &&
        child === "practices" &&
        resource === "teachers"
      ) {
        if (user.role !== "admin" && user.teacherId !== id)
          fail(403, "Нет доступа к практикам преподавателя.");
        const teacher = one(store, "teachers", id);
        const practices = store.tables.practices
          .filter((practice) => practice.teacherId === id)
          .map((practice) => ({
            ...practice,
            groupName:
              store.tables.groups.find((group) => group.id === practice.groupId)
                ?.name ?? "",
          }));
        return json({ teacher, practices });
      }
      if (
        method === "GET" &&
        id &&
        child === "practices" &&
        resource === "students"
      ) {
        const student = one(store, "students", id);
        const participations = store.tables.participants
          .filter((participant) => participant.studentId === id)
          .map((participant) => {
            const practice: Row | undefined = store.tables.practices.find(
              (item) => item.id === participant.practiceId,
            );
            const organization = store.tables.organizations.find(
              (item) => item.id === participant.organizationId,
            );
            return {
              participantId: participant.id,
              practiceId: participant.practiceId,
              practiceName: practice?.name ?? "Практика",
              professionalModule: practice?.professionalModule ?? "",
              groupId: practice?.groupId ?? student.groupId,
              startDate: practice?.startDate ?? null,
              endDate: practice?.endDate ?? null,
              status: participant.status,
              progressPercent: participant.progressPercent ?? 0,
              organizationId: participant.organizationId ?? null,
              organizationName: organization?.name ?? null,
            };
          });
        if (
          user.role !== "admin" &&
          !participations.some((participation) =>
            visible(
              store,
              user,
              "participants",
              one(store, "participants", String(participation.participantId)),
            ),
          )
        )
          fail(403, "Нет доступа к практикам студента.");
        return json({ student, participations });
      }
      if (resource === "settings" && id === "college") {
        admin();
        const settings = store.tables.settings[0];
        if (method === "PATCH") {
          Object.assign(settings, body, { id: settings.id });
          changed("settings", settings.id);
        }
        return json(settings);
      }
      if (
        resource === "curriculum-plans" &&
        id === "import-template" &&
        method === "GET"
      ) {
        admin();
        return (await import("./workbook")).curriculumTemplate(store);
      }
      if (
        resource === "curriculum-plans" &&
        id === "import" &&
        child === "preview" &&
        method === "POST"
      ) {
        admin();
        if (!upload) fail(400, "Выберите XLSX-файл.");
        let preview: { rows: Row[]; errors: string[] };
        try {
          preview = await (
            await import("./workbook")
          ).previewCurriculum(upload, store);
        } catch (error) {
          return fail(400, (error as Error).message);
        }
        const previewToken = randomUUID();
        store.tables["import-previews"] ??= [];
        store.tables["import-previews"].push({
          id: previewToken,
          userId: user.id,
          expires: Date.now() + 1800000,
          rows: preview.rows,
          errors: preview.errors,
        });
        return json({ ...preview, token: previewToken });
      }
      if (
        resource === "curriculum-plans" &&
        child === "import" &&
        childId === "confirm" &&
        method === "POST"
      ) {
        admin();
        one(store, "curriculum-plans", id);
        const preview = one(store, "import-previews", String(body.token));
        if (preview.userId !== user.id || Number(preview.expires) < Date.now())
          fail(409, "Предпросмотр импорта истёк. Проверьте файл повторно.");
        if (!Array.isArray(preview.errors) || preview.errors.length)
          fail(400, "Исправьте ошибки импорта.");
        const rows = preview.rows as Row[];
        rows.forEach((row) => validate(store, "curriculum-practices", row));
        store.tables["curriculum-practices"].push(
          ...rows.map((row) => ({ ...row, curriculumPlanId: id })),
        );
        store.tables["import-previews"] = store.tables[
          "import-previews"
        ].filter((row) => row.id !== preview.id);
        changed("curriculum-plans", id);
        return json({ imported: rows.length });
      }
      if (resource === "reports") {
        const practices = store.tables.practices.filter((p) =>
          visible(store, user, "practices", p),
        );
        const summary = practices.map((p) => {
          const people = store.tables.participants.filter(
            (part) => part.practiceId === p.id,
          );
          const ids = new Set(people.map((part) => part.id));
          const docs = store.tables.documents.filter((d) =>
            ids.has(String(d.participantId)),
          );
          return {
            id: p.id,
            name: p.name,
            groupId: p.groupId,
            students: people.length,
            accepted: docs.filter((d) => d.status === "accepted").length,
            submitted: docs.filter((d) => d.status === "submitted").length,
            outstanding: docs.filter((d) => d.status !== "accepted").length,
            status: p.status,
          };
        });
        const reportTables: Record<string, string> = {
          "missing-documents": "documents",
          placements: "participants",
          assessments: "assessments",
        };
        const reportResource = reportTables[id];
        const rows: Row[] = reportResource
          ? table(store, reportResource).filter(
              (row) =>
                visible(store, user, reportResource, row) &&
                (id !== "missing-documents" || row.status !== "accepted"),
            )
          : summary;
        if (child === "export") {
          const keys =
            id === "missing-documents"
              ? ["name", "participantId", "status"]
              : id === "placements"
                ? ["studentId", "practiceId", "organizationId", "status"]
                : id === "assessments"
                  ? ["participantId", "grade", "result", "assessedAt"]
                  : [
                      "name",
                      "groupId",
                      "students",
                      "accepted",
                      "submitted",
                      "outstanding",
                      "status",
                    ];
          return new Response(
            "\ufeff" +
              [
                keys.join(";"),
                ...rows.map((row) =>
                  keys.map((key) => safeCsv(row[key])).join(";"),
                ),
              ].join("\r\n"),
            {
              headers: {
                "Content-Type": "text/csv; charset=utf-8",
                "Content-Disposition":
                  "attachment; filename=practice-report.csv",
              },
            },
          );
        }
        return json({
          items: rows,
          page: 1,
          pageSize: rows.length,
          total: rows.length,
        });
      }
      if (resource === "notifications" && method === "POST") {
        const rows =
          id === "read-all"
            ? store.tables.notifications.filter((n) => n.userId === user.id)
            : [one(store, "notifications", id)];
        rows.forEach((row) => {
          requireAccess(store, user, "notifications", row);
          row.isRead = true;
        });
        return json({ ok: true });
      }
      if (resource === "tasks" && id === "group" && method === "POST") {
        const practice = one(store, "practices", String(body.practiceId));
        requireAccess(store, user, "practices", practice);
        if (!String(body.title ?? "").trim() || !body.deadline)
          fail(400, "Укажите задание и срок сдачи.");
        const participants = store.tables.participants.filter(
          (p) => p.practiceId === practice.id,
        );
        if (!participants.length) fail(409, "В практике нет студентов.");
        const groupTaskId = randomUUID();
        for (const participant of participants)
          store.tables.tasks.push({
            ...body,
            id: randomUUID(),
            participantId: participant.id,
            practiceId: practice.id,
            status: "assigned",
            isGroup: true,
            groupTaskId,
            createdAt: new Date().toISOString(),
          });
        changed("tasks", groupTaskId);
        return json({ created: participants.length }, 201);
      }
      if (
        resource === "contracts" &&
        id &&
        child === "generate" &&
        method === "POST"
      ) {
        admin();
        const contract = one(store, "contracts", id);
        const fileId = randomUUID();
        const name = `contract-${String(contract.number).replaceAll("/", "-")}.pdf`;
        store.files[fileId] = {
          id: fileId,
          name,
          type: "application/pdf",
          data: samplePdf(`PRACTICE AGREEMENT ${String(contract.number)}`),
        };
        store.tables.files.push({
          id: fileId,
          contractId: id,
          fileId,
          fileName: name,
          createdAt: new Date().toISOString(),
        });
        changed("contracts", id);
        return json({ fileId }, 201);
      }

      if (resource === "practices" && id && child) {
        const practice = one(store, "practices", id);
        requireAccess(store, user, "practices", practice);
        if (child === "status" && method === "POST") {
          if (user.role !== "admin")
            fail(
              403,
              "Преподаватель отправляет запрос на завершение выбранного этапа.",
            );
          if(body.status==="completed")fail(409,"Завершайте отдельный этап по запросу преподавателя.");
          if (body.status === "active")
            fail(403, "Начало отмечает преподаватель для выбранного этапа.");
          const transitions: Record<string, string[]> = {
            draft: ["planned", "cancelled"],
            planned: ["active", "cancelled"],
            active: ["completed", "cancelled"],
            completed: [],
            cancelled: [],
          };
          if (
            !transitions[String(practice.status)]?.includes(String(body.status))
          )
            fail(409, "Такой переход статуса недоступен.");
          if (
            body.status === "active" &&
            (!practice.teacherId ||
              !store.tables.stages.some((s) => s.practiceId === id))
          )
            fail(409, "Назначьте руководителя и добавьте этапы.");
          practice.status = body.status;
          changed(resource, id);
          return json(practice);
        }
        if (child === "stages") {
          if (method === "GET")
            return json(
              table(store, "stages")
                .filter((s) => s.practiceId === id)
                .sort((a, b) => Number(a.order) - Number(b.order)),
            );
          admin();
          if (method === "DELETE") {
            const stage = one(store, "stages", childId);
            if (stage.practiceId !== id) fail(404, "Этап не найден.");
            if (
              store.tables.documents.some(
                (d) => d.practiceStageId === childId && d.currentVersionId,
              )
            )
              fail(409, "В этапе есть загруженные документы.");
            if (
              store.tables["participant-stages"].some(
                (s) => s.stageId === childId && s.status !== "notStarted",
              )
            )
              fail(409, "У этапа уже есть фактический прогресс.");
            store.tables.stages = store.tables.stages.filter(
              (s) => s.id !== childId,
            );
            store.tables["participant-stages"] = store.tables[
              "participant-stages"
            ].filter((s) => s.stageId !== childId);
            store.tables.documents = store.tables.documents.filter(
              (d) => d.practiceStageId !== childId,
            );
            store.tables["stage-requirements"] = store.tables[
              "stage-requirements"
            ].filter((r) => r.stageId !== childId);
            changed("stages", childId);
            return new Response(null, { status: 204 });
          }
          const old = childId ? one(store, "stages", childId) : undefined;
          if (old && old.practiceId !== id) fail(404, "Этап не найден.");
          const data: Record<string, Value> = {
            ...old,
            ...body,
            practiceId: id,
          };
          validate(store, "stages", data);
          if (
            !Number.isInteger(Number(data.order)) ||
            Number(data.order) < 1 ||
            store.tables.stages.some(
              (s) =>
                s.practiceId === id &&
                s.order === data.order &&
                s.id !== childId,
            )
          )
            fail(409, "Порядок этапа должен быть положительным и уникальным.");
          const row: Row = {
            ...data,
            id: old?.id ?? randomUUID(),
            name: `Этап ${data.order}`,
            periodModel: true,
            status: old?.status ?? "notStarted",
          };
          if (old) Object.assign(old, row);
          else {
            store.tables.stages.push(row);
            store.tables.participants
              .filter((p) => p.practiceId === id)
              .forEach((p) =>
                store.tables["participant-stages"].push({
                  id: randomUUID(),
                  participantId: p.id,
                  stageId: row.id,
                  status: "notStarted",
                  completedHours: 0,
                }),
              );
          }
          changed("stages", row.id);
          return json(row, old ? 200 : 201);
        }
        if (child === "participants") {
          if (method === "GET")
            return json(
              list(
                store,
                user,
                "participants",
                url,
                store.tables.participants.filter((p) => p.practiceId === id),
              ),
            );
          admin();
          if (method === "DELETE") {
            const row = one(store, "participants", childId);
            if (row.practiceId !== id) fail(404, "Участник не найден.");
            if (
              store.tables.documents.some(
                (d) =>
                  d.participantId === childId && d.status !== "notUploaded",
              )
            )
              fail(409, "У студента уже есть документы.");
            for (const key of [
              "participants",
              "participant-stages",
              "documents",
              "tasks",
              "diary",
              "assignments",
              "assessments",
            ])
              store.tables[key] = store.tables[key].filter(
                (r) => r.id !== childId && r.participantId !== childId,
              );
            changed("participants", childId);
            return new Response(null, { status: 204 });
          }
          const studentIds = Array.isArray(body.studentIds)
            ? body.studentIds
            : [body.studentId];
          for (const studentId of studentIds) {
            const student = one(store, "students", String(studentId));
            if (
              student.groupId !== practice.groupId &&
              !(
                Array.isArray(practice.groupIds) &&
                practice.groupIds.includes(student.groupId)
              )
            )
              fail(400, "Студент должен принадлежать группе практики.");
            if (
              store.tables.participants.some(
                (p) => p.practiceId === id && p.studentId === studentId,
              )
            )
              fail(409, "Студент уже назначен на эту практику.");
            const row = {
              ...body,
              id: randomUUID(),
              practiceId: id,
              studentId: student.id,
              status: "assigned",
              currentStageId: null,
            };
            delete (row as Record<string, Value>).studentIds;
            store.tables.participants.push(row);
            store.tables.stages
              .filter((s) => s.practiceId === id)
              .forEach((s) =>
                store.tables["participant-stages"].push({
                  id: randomUUID(),
                  participantId: row.id,
                  stageId: s.id,
                  status: "notStarted",
                  completedHours: 0,
                }),
              );
            store.tables.stages
              .filter((stage) => stage.practiceId === id)
              .forEach((stage) => materializeDocuments(store, row, stage));
            changed("participants", row.id);
          }
          return json({ ok: true }, 201);
        }
        if (child === "readiness")
          return json({
            missing: store.tables.participants.filter(
              (p) => p.practiceId === id && !p.organizationId,
            ),
            stages: store.tables.stages.filter((s) => s.practiceId === id),
          });
      }
      if (resource === "participants" && id) {
        const participant = one(store, "participants", id);
        requireAccess(store, user, "participants", participant);
        if (method === "PATCH" && !child) {
          admin();
          validate(store, "participants", { ...participant, ...body });
          Object.assign(participant, body, {
            id,
            practiceId: participant.practiceId,
            studentId: participant.studentId,
          });
          changed(resource, id);
          return json(participant);
        }
        if (child === "stages" && method === "PATCH") {
          const row =
            store.tables["participant-stages"].find(
              (s) => s.participantId === id && s.stageId === childId,
            ) ?? fail(404, "Этап не найден.");
          const stage = one(store, "stages", childId);
          const hours = Number(body.completedHours ?? row.completedHours);
          if (
            !["notStarted", "inProgress", "completed"].includes(
              String(body.status),
            ) ||
            hours < 0 ||
            hours > Number(stage.plannedHours)
          )
            fail(400, "Проверьте статус и фактические часы этапа.");
          Object.assign(row, { status: body.status, completedHours: hours });
          if (body.status === "inProgress")
            participant.currentStageId = childId;
          changed("participant-stages", row.id);
          return json(row);
        }
        if (child === "assessment") {
          const old = store.tables.assessments.find(
            (a) => a.participantId === id,
          );
          if (method === "GET") return json(old ?? null);
          if (method === "DELETE") {
            store.tables.assessments = store.tables.assessments.filter(
              (a) => a.participantId !== id,
            );
            return new Response(null, { status: 204 });
          }
          validate(store, "assessments", body);
          const row = {
            ...body,
            id: old?.id ?? randomUUID(),
            participantId: id,
            teacherId: user.teacherId,
          };
          if (old) Object.assign(old, row);
          else store.tables.assessments.push(row);
          changed("assessments", row.id);
          return json(row);
        }
        if (child === "assignment") {
          const assignment = store.tables.assignments.find(
            (a) => a.participantId === id,
          );
          if (method === "GET") return json(assignment ?? null);
          if (action === "review" || childId === "review") {
            if (!assignment) fail(404, "Задание не найдено.");
            assignment.status =
              body.decision === "accept" ? "accepted" : "returned";
            assignment.teacherComment = body.comment ?? "";
            changed("assignments", assignment.id);
            return json(assignment);
          }
          const row = {
            ...body,
            id: assignment?.id ?? randomUUID(),
            participantId: id,
            status: assignment?.status ?? "assigned",
          };
          if (assignment) Object.assign(assignment, row);
          else store.tables.assignments.push(row);
          changed("assignments", row.id);
          return json(row);
        }
        if (child && ["tasks", "documents", "diary"].includes(child))
          return json(
            list(
              store,
              user,
              child,
              url,
              table(store, child).filter((r) => r.participantId === id),
            ),
          );
        if (method === "GET")
          return json({
            participant,
            practice: one(store, "practices", String(participant.practiceId)),
            stages: store.tables["participant-stages"]
              .filter((s) => s.participantId === id)
              .map((s) => ({
                ...one(store, "stages", String(s.stageId)),
                ...s,
              })),
            assessment:
              store.tables.assessments.find((a) => a.participantId === id) ??
              null,
          });
      }
      if (resource === "documents" && id && child) {
        const document = one(store, "documents", id);
        requireAccess(store, user, "documents", document);
        if (child === "review" && method === "POST") {
          if (!document.currentVersionId || document.status === "notUploaded")
            fail(409, "Сначала должен быть загружен файл.");
          if (body.versionId && body.versionId !== document.currentVersionId)
            fail(409, "Версия изменилась. Обновите документ.");
          if (!["accept", "return"].includes(String(body.decision)))
            fail(400, "Некорректное решение проверки.");
          if (
            body.decision === "return" &&
            String(body.comment ?? "").trim().length < 5
          )
            fail(400, "Укажите причину возврата, минимум 5 символов.");
          document.status =
            body.decision === "accept" ? "accepted" : "returned";
          document.updatedAt = new Date().toISOString();
          store.tables.reviews.push({
            id: randomUUID(),
            documentId: id,
            documentVersionId: document.currentVersionId,
            decision: body.decision,
            comment: body.comment ?? "",
            createdAt: document.updatedAt,
            authorName: user.displayName,
          });
          changed(resource, id);
          return json(document);
        }
        if (child === "print-status" && method === "PATCH") {
          if (
            !["notSubmitted", "submitted", "accepted", "returned"].includes(
              String(body.printStatus),
            )
          )
            fail(400, "Некорректный статус печати.");
          document.printStatus = body.printStatus;
          changed(resource, id);
          return json(document);
        }
        if (child === "deadline" && method === "PATCH") {
          document.dueDate = body.dueDate ?? null;
          changed(resource, id);
          return json(document);
        }
        if (child === "comments" && method === "POST") {
          if (!String(body.summary ?? "").trim())
            fail(400, "Введите комментарий.");
          const row = {
            id: randomUUID(),
            documentId: id,
            summary: body.summary,
            comment: body.fullText ?? body.summary,
            authorName: user.displayName,
            createdAt: new Date().toISOString(),
            kind: "clarification",
          };
          store.tables.reviews.push(row);
          changed(resource, id);
          return json(row, 201);
        }
        if (child === "versions" && childId && action === "download") {
          const version = one(store, "versions", childId);
          if (version.documentId !== id) fail(404, "Версия не найдена.");
          return fileResponse(store, String(version.fileId));
        }
      }
      if (
        resource === "tasks" &&
        id &&
        child &&
        ["review", "status"].includes(child) &&
        write
      ) {
        const task = one(store, "tasks", id);
        requireAccess(store, user, "tasks", task);
        if (
          child === "review" &&
          body.decision === "return" &&
          String(body.comment ?? "").trim().length < 5
        )
          fail(400, "Укажите причину возврата.");
        task.status =
          child === "review"
            ? body.decision === "accept"
              ? "accepted"
              : "returned"
            : body.status;
        task.teacherComment = body.comment ?? task.teacherComment;
        changed(resource, id);
        return json(task);
      }
      if (resource === "diary" && id && method === "PATCH") {
        const entry = one(store, "diary", id);
        requireAccess(store, user, "diary", entry);
        entry.supervisorMark = body.supervisorMark ?? "";
        changed(resource, id);
        return json(entry);
      }
      if (resource === "curriculum-plans" && id && child === "practices") {
        admin();
        one(store, resource, id);
        if (method === "GET")
          return json({
            items: store.tables["curriculum-practices"].filter(
              (r) => r.curriculumPlanId === id,
            ),
            page: 1,
            pageSize: 200,
            total: store.tables["curriculum-practices"].filter(
              (r) => r.curriculumPlanId === id,
            ).length,
          });
        if (method === "DELETE") {
          if (
            store.tables.practices.some(
              (p) => p.curriculumPracticeId === childId,
            )
          )
            fail(409, "По этой строке уже создана практика.");
          store.tables["curriculum-practices"] = store.tables[
            "curriculum-practices"
          ].filter((r) => r.id !== childId);
          changed("curriculum-practices", childId);
          return new Response(null, { status: 204 });
        }
        const old = childId
          ? one(store, "curriculum-practices", childId)
          : undefined;
        const data = { ...old, ...body, curriculumPlanId: id };
        validate(store, "curriculum-practices", data);
        const row = { ...data, id: old?.id ?? randomUUID() };
        if (old) Object.assign(old, row);
        else store.tables["curriculum-practices"].push(row);
        changed("curriculum-practices", row.id);
        return json(row, old ? 200 : 201);
      }
      if (resource === "contracts" && id && child === "status" && write) {
        admin();
        const row = one(store, resource, id);
        const allowed: Record<string, string[]> = {
          draft: ["onApproval"],
          onApproval: ["active", "draft"],
          active: ["terminated", "expired"],
          expired: [],
          terminated: [],
        };
        if (!allowed[String(row.status)]?.includes(String(body.status)))
          fail(409, "Переход статуса договора недоступен.");
        row.status = body.status;
        changed(resource, id);
        return json(row);
      }
      if (resource === "contracts" && id && child === "participants") {
        admin();
        const contract = one(store, resource, id);
        if (method === "GET")
          return json(contractParticipants(store, contract));
        if (!["PUT", "POST", "PATCH"].includes(method))
          fail(405, "Операция не поддерживается.");
        if (!Array.isArray(body.participantIds))
          fail(400, "Передайте список студентов.");
        if (!["draft", "onApproval"].includes(String(contract.status)))
          fail(409, "Состав студентов можно менять только до активации договора.");
        const practiceIds = Array.isArray(contract.practiceIds)
          ? contract.practiceIds.map(String)
          : [];
        if (!practiceIds.length) fail(409, "Сначала свяжите договор с практикой.");
        const ids = body.participantIds.map(String);
        for (const participantId of ids) {
          const participant = one(store, "participants", participantId);
          if (!practiceIds.includes(String(participant.practiceId)))
            fail(400, "Студенты должны быть участниками практик договора.");
        }
        contract.participantIds = [...new Set(ids)];
        changed(resource, id);
        return json(contract);
      }
      if (resource === "contracts" && id && child === "practices") {
        admin();
        const row = one(store, resource, id);
        const ids = Array.isArray(row.practiceIds) ? row.practiceIds : [];
        if (method === "GET")
          return json(store.tables.practices.filter((p) => ids.includes(p.id)));
        if (method === "DELETE")
          row.practiceIds = ids.filter((v) => v !== childId);
        else {
          one(store, "practices", String(body.practiceId));
          row.practiceIds = [...new Set([...ids, body.practiceId])];
        }
        changed(resource, id);
        return json(row);
      }
      if (
        ["contracts", "document-templates", "documents"].includes(resource) &&
        id &&
        ["files", "versions", "download", "activate", "validate"].includes(
          child,
        )
      ) {
        const record = one(store, resource, id);
        if (resource === "documents")
          requireAccess(store, user, resource, record);
        else admin();
        const relation =
          resource === "documents"
            ? "documentId"
            : resource === "contracts"
              ? "contractId"
              : "templateId";
        const fileTable = resource === "documents" ? "versions" : "files";
        if (
          (child === "files" || child === "versions") &&
          method === "GET" &&
          !childId
        )
          return json(
            table(store, fileTable).filter((f) => f[relation] === id),
          );
        if (
          (action === "download" || child === "download") &&
          method === "GET"
        ) {
          const row = childId
            ? one(store, fileTable, childId)
            : store.tables.files.find((f) => f.templateId === id);
          if (!row || row[relation] !== id) fail(404, "Файл не найден.");
          return fileResponse(store, String(row.fileId));
        }
        if (child === "validate")
          return json({
            valid: store.tables.files.some((f) => f.templateId === id),
            issues: store.tables.files.some((f) => f.templateId === id)
              ? []
              : ["Загрузите DOCX-файл шаблона."],
          });
        if (child === "activate") {
          if (!store.tables.files.some((f) => f.templateId === id))
            fail(409, "Для активации загрузите файл.");
          record.isActive = !record.isActive;
          changed(resource, id);
          return json(record);
        }
        if (method === "DELETE") {
          const file = one(store, fileTable, childId);
          if (file[relation] !== id) fail(404, "Файл не найден.");
          delete store.files[String(file.fileId)];
          store.tables[fileTable] = store.tables[fileTable].filter(
            (f) => f.id !== childId,
          );
          return new Response(null, { status: 204 });
        }
        if (method === "POST" && upload) {
          if (upload.size === 0 || upload.size > 10 * 1024 * 1024)
            fail(413, "Файл должен быть не пустым и не больше 10 МБ.");
          const bytes = Buffer.from(await upload.arrayBuffer());
          if (
            !(
              bytes.subarray(0, 5).toString() === "%PDF-" ||
              (bytes[0] === 0x50 && bytes[1] === 0x4b)
            )
          )
            fail(415, "Поддерживаются DOCX и PDF.");
          if (
            resource === "document-templates" &&
            !upload.name.toLowerCase().endsWith(".docx")
          )
            fail(415, "Шаблон должен быть DOCX.");
          const fileId = randomUUID();
          store.files[fileId] = {
            id: fileId,
            name: upload.name,
            type: upload.type || "application/octet-stream",
            data: bytes.toString("base64"),
          };
          const row = {
            id: fileId,
            [relation]: id,
            fileId,
            fileName: upload.name,
            sizeBytes: upload.size,
            contentType: upload.type,
            createdAt: new Date().toISOString(),
            versionNumber:
              table(store, fileTable).filter((f) => f[relation] === id).length +
              1,
          };
          store.tables[fileTable].push(row);
          if (resource === "documents") {
            record.currentVersionId = fileId;
            record.status = "draft";
          }
          changed(resource, id);
          return json(row, 201);
        }
      }
      if (resources[resource]) {
        const config = resources[resource];
        if(resource==="practices"&&method==="PATCH"&&body.status!==undefined)fail(400,"Статусы этапов изменяются отдельной операцией.");
        if (config.admin) admin();
        if (method === "GET") {
          if (!id) return json(list(store, user, resource, url));
          const row = one(store, resource, id);
          requireAccess(store, user, resource, row);
          if (resource === "practices")
            return json({
              practice: row,
              stages: store.tables.stages.filter((s) => s.practiceId === id),
            });
          if (resource === "documents")
            return json({
              document:
                workspaceRows(store, user).documents.find((d) => d.id === id) ??
                row,
              versions: store.tables.versions.filter(
                (v) => v.documentId === id,
              ),
              reviews: store.tables.reviews.filter((r) => r.documentId === id),
            });
          if (resource === "contracts")
            return json({
              contract: row,
              practices: store.tables.practices.filter((practice) =>
                (Array.isArray(row.practiceIds)
                  ? row.practiceIds.map(String)
                  : []
                ).includes(practice.id),
              ),
              participants: contractParticipants(store, row),
            });
          return json(row);
        }
        if (config.readonly)
          fail(405, "Создание и удаление в этом разделе недоступно.");
        if (resource !== "tasks") admin();
        if (id && method === "DELETE") {
          const row = one(store, resource, id);
          requireAccess(store, user, resource, row);
          if (
            resource === "practices" &&
            store.tables.participants.some((p) => p.practiceId === id)
          )
            fail(409, "Нельзя удалить практику с участниками.");
          const keys: Record<string, string> = {
            groups: "groupId",
            students: "studentId",
            teachers: "teacherId",
            organizations: "organizationId",
            specialties: "specialtyId",
            "professional-modules": "professionalModuleId",
            "practice-types": "practiceTypeId",
            "document-types": "documentTypeId",
            "curriculum-plans": "curriculumPlanId",
          };
          if (
            keys[resource] &&
            Object.entries(store.tables).some(
              ([name, rows]) =>
                name !== "audit-logs" &&
                rows.some((r) => r[keys[resource]] === id),
            )
          )
            fail(409, "Запись используется в других разделах.");
          store.tables[resource] = table(store, resource).filter(
            (r) => r.id !== id,
          );
          changed(resource, id);
          return new Response(null, { status: 204 });
        }
        const old = id ? one(store, resource, id) : undefined;
        if (old) requireAccess(store, user, resource, old);
        const data = { ...old, ...body };
        validate(store, resource, data);
        if (resource === "contracts" && !old) {
          const practiceIds = Array.isArray(body.practiceIds)
            ? [...new Set(body.practiceIds.map(String))]
            : [];
          if (!practiceIds.length) fail(400, "Выберите практику договора.");
          for (const practiceId of practiceIds)
            one(store, "practices", practiceId);
          const participantIds = Array.isArray(body.participantIds)
            ? [...new Set(body.participantIds.map(String))]
            : [];
          for (const participantId of participantIds) {
            const participant = one(store, "participants", participantId);
            if (!practiceIds.includes(String(participant.practiceId)))
              fail(400, "Студенты должны быть участниками выбранной практики.");
          }
          if (
            store.tables.contracts.some(
              (contract) =>
                contract.organizationId === data.organizationId &&
                contract.number === data.number,
            )
          )
            fail(409, "Договор с таким номером уже существует для организации.");
          data.practiceIds = practiceIds;
          data.participantIds = participantIds;
        }
        if (resource === "tasks") {
          const participant = one(
            store,
            "participants",
            String(data.participantId),
          );
          requireAccess(store, user, "participants", participant);
          data.practiceId = participant.practiceId;
        }
        const row: Row = { ...data, id: old?.id ?? randomUUID() };
        if (!old) {
          row.createdAt = new Date().toISOString();
          if (["practices", "contracts", "curriculum-plans"].includes(resource))
            row.status = "draft";
          if (resource === "tasks") row.status = "assigned";
          if (resource === "document-templates") {
            row.version = 1;
            row.isActive = false;
          }
        }
        if (old) Object.assign(old, row);
        else table(store, resource).push(row);
        changed(resource, row.id);
        return json(row, old ? 200 : 201);
      }
      return fail(404, "API не найден.");
    });
  } catch (error) {
    if (error instanceof ApiFailure)
      return json(
        { status: error.status, detail: error.message },
        error.status,
      );
    if (error instanceof SyntaxError)
      return json({ detail: "Некорректный JSON." }, 400);
    console.error("Staff mock request failed", error);
    return json({ detail: "Не удалось выполнить операцию mock API." }, 500);
  }
}
