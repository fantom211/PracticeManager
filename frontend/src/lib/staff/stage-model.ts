import { randomUUID } from "node:crypto";
import type { MockStore } from "./mock-store";
import type { Row } from "./model";

export function demoPeriodDates(practice: Row, order: number) {
  const shift = (value: unknown) => {
    const date = new Date(String(value));
    if (!Number.isFinite(date.getTime())) return null;
    date.setUTCMonth(date.getUTCMonth() + (order - 2) * 6);
    return date.toISOString().slice(0, 10);
  };
  return {
    plannedStart: shift(practice.startDate),
    plannedEnd: shift(practice.endDate),
  };
}

export function practiceCode(practice: Row, store: MockStore): string {
  const type = store.tables["practice-types"].find(
    (row) => row.id === practice.practiceTypeId,
  );
  const prefix = String(type?.name).startsWith("Учебная") ? "УП" : "ПП";
  const number =
    String(practice.professionalModule ?? practice.name).match(/\d+/)?.[0] ??
    "01";
  return `${prefix}${number.padStart(2, "0")}`;
}

// Upgrade the demo projection without copying uploaded files into another period.
export function ensureStagePeriods(store: MockStore) {
  store.tables["stage-requirements"] ??= [];
  for (const practice of store.tables.practices) {
    const stages = store.tables.stages
      .filter((s) => s.practiceId === practice.id)
      .sort((a, b) => Number(a.order) - Number(b.order));
    for (const stage of stages) {
      stage.code = `${practiceCode(practice, store)}.${String(stage.order).padStart(2, "0")}`;
      if (stage.periodModel === true) continue;
      if (
        stage.id.startsWith("10000000-") &&
        [
          "Подготовка",
          "Практическая работа",
          "Оформление результатов",
          "Защита",
        ].includes(String(stage.name))
      ) {
        Object.assign(stage, demoPeriodDates(practice, Number(stage.order)), {
          plannedHours: practice.hours,
        });
      }
      stage.name = `Этап ${stage.order}`;
      stage.status =
        practice.status === "completed"
          ? "completed"
          : practice.status === "active" && Number(stage.order) === 2
            ? "inProgress"
            : "notStarted";
      stage.periodModel = true;
      const requirements = store.tables["document-types"].map((type) => ({
        id: randomUUID(),
        stageId: stage.id,
        documentTypeId: type.id,
        name: type.name,
        isRequired: true,
        dueDate: stage.plannedEnd ?? null,
      }));
      store.tables["stage-requirements"].push(...requirements);
    }
    for (const participant of store.tables.participants.filter(
      (p) => p.practiceId === practice.id,
    )) {
      const fallback =
        stages.find((s) => s.id === participant.currentStageId) ?? stages[0];
      for (const doc of store.tables.documents.filter(
        (d) => d.participantId === participant.id && !d.practiceStageId,
      )) {
        if (fallback) doc.practiceStageId = fallback.id;
      }
      for (const stage of stages)
        materializeDocuments(store, participant, stage);
    }
  }
}

export function materializeDocuments(
  store: MockStore,
  participant: Row,
  stage: Row,
) {
  for (const requirement of store.tables["stage-requirements"].filter(
    (r) => r.stageId === stage.id,
  )) {
    if (
      store.tables.documents.some(
        (d) =>
          d.participantId === participant.id &&
          d.practiceStageId === stage.id &&
          d.documentTypeId === requirement.documentTypeId,
      )
    )
      continue;
    store.tables.documents.push({
      id: randomUUID(),
      participantId: participant.id,
      practiceStageId: stage.id,
      documentTypeId: requirement.documentTypeId,
      name: requirement.name,
      status: "notUploaded",
      printStatus: "notSubmitted",
      dueDate: requirement.dueDate ?? stage.plannedEnd ?? null,
      isRequired: requirement.isRequired,
      currentVersionId: null,
      updatedAt: new Date().toISOString(),
    });
  }
}
