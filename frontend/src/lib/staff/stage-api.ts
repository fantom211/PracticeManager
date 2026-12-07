import { randomUUID } from "node:crypto";
import { audit, type MockStore } from "./mock-store";
import { displayName, type Row, type StaffUser, type Value } from "./model";
import { materializeDocuments } from "./stage-model";

export function workspaceRows(store: MockStore, user: StaffUser) {
  const practices = store.tables.practices.filter(
    (p) => user.role === "admin" || p.teacherId === user.teacherId,
  );
  const ids = new Set(practices.map((p) => p.id));
  const participants: Row[] = store.tables.participants
    .filter((p) => ids.has(String(p.practiceId)))
    .map((p) => {
      const student = store.tables.students.find((s) => s.id === p.studentId);
      return {
        ...p,
        studentName: student ? displayName(student) : "Студент",
        groupId: student?.groupId ?? null,
      };
    });
  const people = new Map(participants.map((p) => [p.id, p]));
  const stages = store.tables.stages.filter((s) =>
    ids.has(String(s.practiceId)),
  );
  const documents: Row[] = store.tables.documents
    .filter((d) => people.has(String(d.participantId)))
    .map((d) => {
      const p = people.get(String(d.participantId))!;
      const stage = stages.find((s) => s.id === d.practiceStageId);
      const practice = practices.find((r) => r.id === p.practiceId)!;
      return {
        ...d,
        studentName: p.studentName,
        groupId: p.groupId,
        practiceId: practice.id,
        professionalModule: practice.professionalModule ?? "ПМ",
        stageCode: stage?.code ?? "",
        stageStatus: stage?.status ?? "notStarted",
      };
    });
  return {
    practices,
    participants,
    stages,
    documents,
    groups: store.tables.groups,
    teachers: store.tables.teachers,
    practiceTypes: store.tables["practice-types"],
    documentTypes: store.tables["document-types"],
    requirements: store.tables["stage-requirements"].filter((r) =>
      stages.some((s) => s.id === r.stageId),
    ),
  };
}

export async function stageRequest(
  store: MockStore,
  user: StaffUser,
  segments: string[],
  method: string,
  body: Record<string, Value>,
  upload: File | null,
): Promise<Response | undefined> {
  const [resource, id, child] = segments;
  const reject = (status: number, detail: string) =>
    Response.json({ detail }, { status });
  const rows = workspaceRows(store, user);
  if(resource==="task-assignments"&&method==="POST") {
    const title=String(body.title??"").trim();
    if(!title||title.length>250)return reject(400,"Укажите название задания (до 250 символов).");
    if(!/^\d{4}-\d{2}-\d{2}$/.test(String(body.deadline))||!Number.isFinite(Date.parse(String(body.deadline))))return reject(400,"Укажите срок сдачи.");
    if(!["groups","students","practice"].includes(String(body.mode)))return reject(400,"Выберите получателей.");
    const stage=body.stageId?rows.stages.find(s=>s.id===body.stageId):undefined;
    if(body.stageId&&!stage)return reject(403,"Практика недоступна.");
    if(stage&&(stage.status==="completed"||stage.isArchived))return reject(409,"Практика завершена или в архиве.");
    const candidates=rows.participants.filter(p=>!stage||p.practiceId===stage.practiceId);
    let recipients:Row[]=[];
    if(body.mode==="practice") {
      if(!stage)return reject(400,"Выберите практику.");
      recipients=candidates;
    }else if(body.mode==="groups") {
      if(!Array.isArray(body.groupIds)||!body.groupIds.length)return reject(400,"Выберите группы.");
      if(body.groupIds.some(id=>!candidates.some(p=>p.groupId===id)))return reject(403,"Одна из групп недоступна преподавателю.");
      recipients=candidates.filter(p=>(body.groupIds as Value[]).includes(p.groupId));
    }else {
      if(!Array.isArray(body.participantIds)||!body.participantIds.length)return reject(400,"Выберите студентов.");
      if(body.participantIds.some(id=>!candidates.some(p=>p.id===id)))return reject(403,"Один из студентов недоступен преподавателю.");
      recipients=candidates.filter(p=>(body.participantIds as Value[]).includes(p.id));
    }
    if(!recipients.length)return reject(409,"В выбранной практике нет студентов.");
    const assignmentId=randomUUID();
    for(const participant of recipients)store.tables.tasks.push({id:randomUUID(),assignmentId,title,description:String(body.description??""),deadline:body.deadline,participantId:participant.id,practiceId:participant.practiceId,practiceStageId:stage?.id??participant.currentStageId??null,status:"assigned",teacherComment:"",createdAt:new Date().toISOString(),isGroup:body.mode!=="students"});
    audit(store,user,"createAssignment","tasks",assignmentId);return Response.json({created:recipients.length,assignmentId},{status:201});
  }
  if (resource === "workspace" && method === "GET") return Response.json(rows);
  if (resource === "stage-periods") {
    const stage = rows.stages.find((s) => s.id === id);
    if (!stage) return reject(403, "Этап недоступен.");
    if (child === "lifecycle" && method === "POST") {
      if (body.action === "start") {
        if (user.role !== "teacher")
          return reject(403, "Начало этапа отмечает преподаватель.");
        if (stage.status !== "notStarted")
          return reject(409, "Этап уже начат.");
        stage.status = "inProgress";
      } else if (body.action === "requestCompletion") {
        if (user.role !== "teacher")
          return reject(403, "Запрос отправляет преподаватель.");
        if (stage.status !== "inProgress" || stage.completionRequestedAt)
          return reject(409, "Запрос уже отправлен или этап не идёт.");
        stage.completionRequestedAt = new Date().toISOString();
        stage.completionRequestedBy = user.id;
        for (const admin of store.users.filter((u) => u.role === "admin"))
          store.tables.notifications.unshift({
            id: randomUUID(),
            userId: admin.id,
            title: `Можно завершать ${stage.code}`,
            message: `${user.displayName} отправил запрос на завершение этапа.`,
            isRead: false,
            createdAt: stage.completionRequestedAt,
            link: `/staff/practices/${stage.practiceId}?stageId=${id}`,
          });
      } else if (body.action === "complete" || body.action === "decline") {
        if (user.role !== "admin")
          return reject(403, "Решение принимает учебная часть.");
        if (!stage.completionRequestedAt || stage.status !== "inProgress")
          return reject(409, "Нет запроса на завершение.");
        if (body.action === "complete") stage.status = "completed";
        else {
          stage.completionRequestedAt = null;
          stage.completionRequestedBy = null;
        }
      } else return reject(400, "Неизвестное действие.");
      const parent=store.tables.practices.find(p=>p.id===stage.practiceId);
      if(parent) {
        const periods=store.tables.stages.filter(s=>s.practiceId===parent.id);
        if(periods.every(s=>s.status==="completed"))parent.status="completed";
        else if(periods.some(s=>s.status==="inProgress"))parent.status="active";
      }
      // workspaceRows returns stage references; the state is persisted by withStore.
      audit(store, user, String(body.action), "stage-periods", id);
      return Response.json(stage);
    }
    if (child === "requirements" && method === "POST") {
      if (stage.status === "completed")
        return reject(409, "Завершённый этап доступен только для чтения.");
      const type = store.tables["document-types"].find(
        (t) => t.id === body.documentTypeId,
      );
      if (!type) return reject(400, "Выберите вид документа.");
      if (
        body.dueDate &&
        (!/^\d{4}-\d{2}-\d{2}$/.test(String(body.dueDate)) ||
          !Number.isFinite(Date.parse(String(body.dueDate))))
      )
        return reject(400, "Некорректный срок сдачи.");
      if (
        store.tables["stage-requirements"].some(
          (r) => r.stageId === id && r.documentTypeId === type.id,
        )
      )
        return reject(409, "Документ уже включён в комплект.");
      const requirement = {
        id: randomUUID(),
        stageId: id,
        documentTypeId: type.id,
        name: type.name,
        dueDate: body.dueDate ?? stage.plannedEnd ?? null,
        isRequired: body.isRequired !== false,
      };
      store.tables["stage-requirements"].push(requirement);
      rows.participants
        .filter((p) => p.practiceId === stage.practiceId)
        .forEach((p) => materializeDocuments(store, p, stage));
      audit(store, user, "addRequirement", "stage-periods", id);
      return Response.json(requirement, { status: 201 });
    }
    if (child === "requirements" && method === "DELETE") {
      const requirement = store.tables["stage-requirements"].find(
        (r) => r.id === segments[3] && r.stageId === id,
      );
      if (!requirement) return reject(404, "Требование не найдено.");
      const docs = rows.documents.filter(
        (d) =>
          d.practiceStageId === id &&
          d.documentTypeId === requirement.documentTypeId,
      );
      if (stage.status === "completed" || docs.some((d) => d.currentVersionId))
        return reject(
          409,
          "Нельзя исключить документ: этап завершён или уже есть загрузки.",
        );
      const docIds = new Set(docs.map((d) => d.id));
      store.tables.documents = store.tables.documents.filter(
        (d) => !docIds.has(d.id),
      );
      store.tables["stage-requirements"] = store.tables[
        "stage-requirements"
      ].filter((r) => r.id !== requirement.id);
      audit(store, user, "removeRequirement", "stage-periods", id);
      return new Response(null, { status: 204 });
    }
  }
  if (resource === "document-batches" && method === "POST") {
    if (!Array.isArray(body.documents) || !body.documents.length)
      return reject(400, "Выберите документы.");
    if (!["accept", "return"].includes(String(body.decision)))
      return reject(400, "Некорректное решение.");
    if (
      body.decision === "return" &&
      String(body.comment ?? "").trim().length < 5
    )
      return reject(400, "Укажите причину возврата, минимум 5 символов.");
    const selected: Row[] = [];
    for (const value of body.documents) {
      if (!value || typeof value !== "object" || Array.isArray(value))
        return reject(400, "Некорректный список.");
      const doc = store.tables.documents.find(
        (d) => d.id === value.id && rows.documents.some((r) => r.id === d.id),
      );
      if (!doc) return reject(403, "Нет доступа к документу.");
      if (
        doc.status !== "submitted" ||
        !doc.currentVersionId ||
        doc.currentVersionId !== value.versionId
      )
        return reject(
          409,
          "Документы изменились. Обновите список; проверять можно только актуальные работы на проверке.",
        );
      selected.push(doc);
    }
    for (const doc of new Map(selected.map((d) => [d.id, d])).values()) {
      doc.status = body.decision === "accept" ? "accepted" : "returned";
      store.tables.reviews.push({
        id: randomUUID(),
        documentId: doc.id,
        documentVersionId: doc.currentVersionId,
        decision: body.decision,
        comment: body.comment ?? "",
        authorName: user.displayName,
        createdAt: new Date().toISOString(),
      });
      audit(store, user, String(body.decision), "documents", doc.id);
    }
    return Response.json({ updated: selected.length });
  }
  if (resource === "practice-templates") {
    if (method === "GET")
      return Response.json(
        store.tables["document-templates"].filter(
          (t) => t.isActive && rows.stages.some((s) => s.id === t.stageId),
        ),
      );
    if (method === "POST") {
      const stage = rows.stages.find((s) => s.id === body.stageId);
      if (!stage) return reject(403, "Выберите доступный этап.");
      if (!upload || !upload.size || upload.size > 10 * 1024 * 1024)
        return reject(400, "Выберите DOCX или PDF до 10 МБ.");
      const data = Buffer.from(await upload.arrayBuffer());
      const pdf = data.subarray(0, 5).toString() === "%PDF-";
      const docx =
        upload.name.toLowerCase().endsWith(".docx") &&
        data[0] === 0x50 &&
        data[1] === 0x4b;
      if (!pdf && !docx) return reject(415, "Поддерживаются PDF и DOCX.");
      const fileId = randomUUID();
      store.files[fileId] = {
        id: fileId,
        name: upload.name,
        type: pdf
          ? "application/pdf"
          : "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        data: data.toString("base64"),
      };
      const template = {
        id: randomUUID(),
        name: upload.name.replace(/\.[^.]+$/, ""),
        fileName: upload.name,
        fileId,
        stageId: stage.id,
        stageCode: stage.code,
        professionalModule:
          rows.practices.find((p) => p.id === stage.practiceId)
            ?.professionalModule ?? "",
        isActive: true,
        uploadedBy: user.id,
      };
      store.tables["document-templates"].push(template);
      audit(store, user, "uploadTemplate", "stage-periods", stage.id);
      return Response.json(template, { status: 201 });
    }
  }
  return undefined;
}
