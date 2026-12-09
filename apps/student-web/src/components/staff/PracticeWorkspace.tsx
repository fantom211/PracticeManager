"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { Check, Plus, Send, Play, Trash2 } from "lucide-react";
import { staffRequest } from "@/lib/staff/client";
import {
  displayName,
  documentReady,
  extraFields,
  resources,
  text,
  type Row,
} from "@/lib/staff/model";
import { useStaffUser } from "./StaffShell";
import {
  Pill,
  RecordForm,
  StaffState,
  StaffTitle,
  useStaffAction,
} from "./StaffUI";

export type Workspace = {
  practices: Row[];
  stages: Row[];
  participants: Row[];
  documents: Row[];
  groups: Row[];
  teachers: Row[];
  practiceTypes: Row[];
  documentTypes: Row[];
  requirements: Row[];
};
export const useWorkspace = () =>
  useQuery({
    queryKey: ["staff", "workspace"],
    queryFn: () => staffRequest<Workspace>("workspace"),
  });
export const groupName = (data: Workspace, id: unknown) =>
  String(data.groups.find((g) => g.id === id)?.name ?? "—");

export function PracticeWorkspace({ practiceId }: { practiceId?: string }) {
  const query = useWorkspace();
  return (
    <>
      <StaffState loading={query.isPending} error={query.error} />
      {query.data && (
        <PracticeContent data={query.data} practiceId={practiceId} />
      )}
    </>
  );
}

function PracticeContent({
  data,
  practiceId,
}: {
  data: Workspace;
  practiceId?: string;
}) {
  const user = useStaffUser(),
    router = useRouter(),
    params = useSearchParams();
  const [editor, setEditor] = useState<
    "practice" | "stage" | "participant" | null
  >(null);
  const selectedId = params.get("stageId");
  const selectedStage = data.stages.find((s) => s.id === selectedId);
  const initialPractice =
    data.practices.find((p) => p.id === selectedStage?.practiceId) ??
    data.practices.find((p) => p.id === practiceId) ??
    data.practices.find((p) =>
      data.stages.some(
        (s) => s.practiceId === p.id && s.status === "inProgress",
      ),
    ) ??
    data.practices[0];
  const moduleCode =
    params.get("module") ??
    String(
      (selectedStage
        ? data.practices.find((p) => p.id === selectedStage.practiceId)
        : initialPractice
      )?.professionalModule ?? "",
    );
  const modulePractices = data.practices.filter(
    (p) => p.professionalModule === moduleCode,
  );
  const practiceKind = (p: Row | undefined) =>
    String(
      data.practiceTypes.find((t) => t.id === p?.practiceTypeId)?.name,
    ).startsWith("Учебная")
      ? "УП"
      : "ПП";
  const types = Array.from(new Set(modulePractices.map(practiceKind)));
  const kind = params.get("kind") ?? practiceKind(initialPractice);
  const practices = modulePractices.filter((p) => practiceKind(p) === kind);
  const stages = data.stages
    .filter((s) => practices.some((p) => p.id === s.practiceId))
    .sort((a, b) => Number(a.order) - Number(b.order));
  const stage =
    stages.find((s) => s.id === selectedId) ??
    stages.find((s) => s.status === "inProgress") ??
    stages[0];
  const practice =
    data.practices.find((p) => p.id === stage?.practiceId) ?? practices[0];
  function navigate(values: Record<string, string>) {
    const search = new URLSearchParams(params.toString());
    for (const [key, value] of Object.entries(values)) {
      if (value) search.set(key, value);
      else search.delete(key);
    }
    router.replace(`/staff/practices?${search}`, { scroll: false });
  }
  const modules = Array.from(
    new Set(data.practices.map((p) => String(p.professionalModule ?? "ПМ"))),
  );
  return (
    <>
      <StaffTitle
        title="Практики"
        actions={
          user.role === "admin" && (
            <button
              className="btn btn-primary"
              onClick={() => setEditor("practice")}
            >
              <Plus size={16} />
              Добавить практику
            </button>
          )
        }
      />
      <div className="period-navigation">
        <div role="tablist" aria-label="Профессиональный модуль">
          {modules.map((pm) => (
            <button
              role="tab"
              aria-selected={moduleCode === pm}
              key={pm}
              onClick={() => {
                const p = data.practices.find(
                  (p) => p.professionalModule === pm,
                );
                navigate({ module: pm, kind: practiceKind(p), stageId: "" });
              }}
            >
              {pm}
              {data.stages.some(
                (s) =>
                  s.status === "inProgress" &&
                  data.practices.some(
                    (p) => p.id === s.practiceId && p.professionalModule === pm,
                  ),
              ) && (
                <span
                  className="period-current"
                  title="Есть текущая практика"
                  aria-label="Текущая практика"
                />
              )}
            </button>
          ))}
        </div>
        <div role="tablist" aria-label="Вид практики">
          {types.map((type) => (
            <button
              role="tab"
              aria-selected={kind === type}
              key={type}
              onClick={() => navigate({ kind: type, stageId: "" })}
            >
              {type}
            </button>
          ))}
        </div>
        <div role="tablist" aria-label="Этап практики">
          {stages.map((s) => (
            <button
              role="tab"
              aria-selected={stage?.id === s.id}
              key={s.id}
              onClick={() => navigate({ stageId: s.id })}
            >
              {String(s.code)}
              {s.status === "inProgress" && (
                <span className="period-current" aria-label="Текущий этап" />
              )}
              {s.status === "completed" && <Check size={14} />}
            </button>
          ))}
        </div>
      </div>
      {!data.practices.length && <StaffState empty />}
      {practice && !stage && user.role === "admin" && (
        <button
          className="btn btn-secondary"
          onClick={() => setEditor("stage")}
        >
          <Plus size={16} />
          Добавить первый этап
        </button>
      )}
      {practice && stage && (
        <>
          <PeriodInfo data={data} practice={practice} stage={stage} />
          <PeriodActions stage={stage} />
          {user.role === "admin" && (
            <div className="flex flex-wrap gap-2">
              <button
                className="btn btn-secondary"
                onClick={() => setEditor("stage")}
              >
                <Plus size={16} />
                Добавить этап
              </button>
              <button
                className="btn btn-secondary"
                onClick={() => setEditor("participant")}
              >
                <Plus size={16} />
                Назначить студента
              </button>
              <Link
                className="btn btn-secondary"
                href={`/staff/practices/${practice.id}?manage=1&tab=stages`}
              >
                Управление этапами
              </Link>
            </div>
          )}
          <Students data={data} practice={practice} stage={stage} />
          <Requirements data={data} stage={stage} />
        </>
      )}
      {editor && (
        <RecordForm
          title={
            editor === "practice"
              ? "Новая практика"
              : editor === "stage"
                ? "Новый период практики"
                : "Назначить студента"
          }
          fields={
            editor === "practice"
              ? resources.practices.fields
              : editor === "stage"
                ? extraFields.stages
                : extraFields.participants
          }
          path={
            editor === "practice"
              ? "practices"
              : `practices/${practice?.id}/${editor === "stage" ? "stages" : "participants"}`
          }
          onClose={() => setEditor(null)}
        />
      )}
    </>
  );
}

function PeriodInfo({
  data,
  practice,
  stage,
}: {
  data: Workspace;
  practice: Row;
  stage: Row;
}) {
  const participants = data.participants.filter(
    (p) => p.practiceId === practice.id,
  );
  const groups = Array.from(
    new Set(
      [
        practice.groupId,
        ...(Array.isArray(practice.groupIds) ? practice.groupIds : []),
        ...participants.map((p) => p.groupId),
      ].map((id) => groupName(data, id)),
    ),
  );
  const teacher = data.teachers.find((t) => t.id === practice.teacherId);
  const external = Array.from(
    new Set(participants.map((p) => p.externalSupervisorName).filter(Boolean)),
  ).join(", ");
  return (
    <div className="period-information">
      <section className="period-info-block"><h2>О практике</h2>
      <dl className="period-facts">
        {[
          ["Проф. модуль", practice.professionalModule],
          ["Практика", `${stage.code} · ${practice.name}`],
          ["Часы", stage.plannedHours],
          ["Начало", stage.plannedStart],
          ["Окончание", stage.plannedEnd],
        ].map(([label, value]) => (
          <div key={String(label)}>
            <dt>{String(label)}</dt>
            <dd>{text(value)}</dd>
          </div>
        ))}
      </dl>
      </section><section className="period-info-block"><h2>Участники и руководители</h2>
      <dl className="period-facts period-audience">
        {[
          ["Курс", practice.course],
          ["Группы", groups.join(", ") || groupName(data, practice.groupId)],
          [
            "Руководитель от колледжа",
            teacher ? displayName(teacher) : "Не назначен",
          ],
          [
            "Руководитель от предприятия",
            String(stage.code).startsWith("УП")
              ? teacher
                ? displayName(teacher)
                : external
              : external || "Не назначен",
          ],
        ].map(([label, value]) => (
          <div key={String(label)}>
            <dt>{String(label)}</dt>
            <dd>{text(value)}</dd>
          </div>
        ))}
      </dl>
      </section>
    </div>
  );
}

function PeriodActions({ stage }: { stage: Row }) {
  const user = useStaffUser(),
    action = useStaffAction();
  const run = (command: string) =>
    void action.run(`stage-periods/${stage.id}/lifecycle`, { action: command });
  return (
    <section className="period-section"><h2>Состояние этапа</h2><div className="flex flex-wrap items-center gap-3">
      <Pill value={stage.status} />
      {user.role === "teacher" && stage.status === "notStarted" && (
        <button
          className="btn btn-primary"
          disabled={action.busy}
          onClick={() => run("start")}
        >
          <Play size={16} />
          Начать этап
        </button>
      )}
      {user.role === "teacher" &&
        stage.status === "inProgress" &&
        !stage.completionRequestedAt && (
          <button
            className="btn btn-secondary"
            disabled={action.busy}
            onClick={() => run("requestCompletion")}
          >
            <Send size={16} />
            Сообщить о готовности к завершению
          </button>
        )}
      {stage.completionRequestedAt && stage.status !== "completed" && (
        <>
          <span className="text-[13px] text-muted">
            Запрос на завершение отправлен {text(stage.completionRequestedAt)}
          </span>
          {user.role === "admin" && (
            <>
              <button
                className="btn btn-primary"
                disabled={action.busy}
                onClick={() => run("complete")}
              >
                <Check size={16} />
                Завершить этап
              </button>
              <button
                className="btn btn-secondary"
                disabled={action.busy}
                onClick={() => run("decline")}
              >
                Вернуть к ведению
              </button>
            </>
          )}
        </>
      )}
    </div></section>
  );
}

function Students({
  data,
  practice,
  stage,
}: {
  data: Workspace;
  practice: Row;
  stage: Row;
}) {
  const router = useRouter();
  const [group, setGroup] = useState(""),
    [status, setStatus] = useState(""),
    [sort, setSort] = useState("name"),
    [search, setSearch] = useState("");
  const docs = (p: Row) =>
    data.documents.filter(
      (d) => d.participantId === p.id && d.practiceStageId === stage.id,
    );
  const complete = (p: Row) => {
    const required = docs(p).filter((d) => d.isRequired);
    return (
      required.length > 0 && required.every((d) => d.status === "accepted")
    );
  };
  const all = data.participants.filter((p) => p.practiceId === practice.id);
  const groups = Array.from(new Set(all.map((p) => String(p.groupId))));
  const people = all
    .filter(
      (p) =>
        (!group || p.groupId === group) &&
        (!search ||
          String(p.studentName)
            .toLocaleLowerCase()
            .includes(search.toLocaleLowerCase())) &&
        (!status || (status === "completed" ? complete(p) : !complete(p))),
    )
    .sort((a, b) =>
      String(
        sort === "group" ? groupName(data, a.groupId) : a.studentName,
      ).localeCompare(
        String(sort === "group" ? groupName(data, b.groupId) : b.studentName),
        "ru",
      ),
    );
  return (
    <section className="period-section">
      <div className="staff-section-heading">
        <h2>Студенты · {people.length}</h2>
      </div>
      <div className="staff-toolbar">
        <input
          className="input period-search"
          placeholder="ФИО студента"
          aria-label="ФИО студента"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <select
          className="input staff-filter"
          aria-label="Группа студентов"
          value={group}
          onChange={(e) => setGroup(e.target.value)}
        >
          <option value="">Все группы</option>
          {groups.map((id) => (
            <option key={id} value={id}>
              {groupName(data, id)}
            </option>
          ))}
        </select>
        <select
          className="input staff-filter"
          aria-label="Выполнение работ"
          value={status}
          onChange={(e) => setStatus(e.target.value)}
        >
          <option value="">Все работы</option>
          <option value="inProgress">В процессе</option>
          <option value="completed">Всё сдано</option>
        </select>
        <select
          className="input staff-filter"
          aria-label="Сортировка студентов"
          value={sort}
          onChange={(e) => setSort(e.target.value)}
        >
          <option value="name">По ФИО</option>
          <option value="group">По группе</option>
        </select>
      </div>
      <div className="period-students">
        {people.map((p) => (
          <div
            key={p.id}
            className="period-student-row period-student-row-link"
            role="link"
            tabIndex={0}
            onClick={() => router.push(`/staff/participants/${p.id}`)}
            onKeyDown={(event) => {
              if (event.key !== "Enter" && event.key !== " ") return;
              event.preventDefault();
              router.push(`/staff/participants/${p.id}`);
            }}
          >
            <StudentPopover participant={p} documents={docs(p)} />
            <span>{groupName(data, p.groupId)}</span>
            <Pill value={complete(p) ? "completed" : "inProgress"} />
            <span className="text-[12px] text-muted">
              {docs(p).filter((d) => d.status === "accepted").length} /{" "}
              {docs(p).length}
            </span>
          </div>
        ))}
      </div>
      {!people.length && <StaffState empty />}
    </section>
  );
}

function StudentPopover({
  participant,
  documents,
}: {
  participant: Row;
  documents: Row[];
}) {
  const [position, setPosition] = useState<{ left: number; top: number }>();
  const follow = (event: React.MouseEvent) => {
    const width = 570;
    setPosition({
      left: Math.max(8, Math.min(event.clientX + 16, window.innerWidth - width)),
      top: Math.max(8, event.clientY + 12),
    });
  };
  return (
    <div
      className="student-popover-anchor"
      onMouseEnter={follow}
      onMouseMove={follow}
      onMouseLeave={() => setPosition(undefined)}
    >
      <span className="staff-row-link">{String(participant.studentName)}</span>
      <div
        className="student-status-popover"
        role="tooltip"
        style={position}
      >
        <strong>{String(participant.studentName)}</strong>
        <div className="staff-table-wrap">
          <table className="staff-table student-document-table">
            <thead>
              <tr>
                <th>Документ</th>
                <th>Статус</th>
                <th>Печать</th>
              </tr>
            </thead>
            <tbody>
              {documents.map((d) => {
                const ready = documentReady(d);
                return (
                  <tr
                    key={d.id}
                    className={ready ? "student-doc-ready" : undefined}
                  >
                    <td>{String(d.name)}</td>
                    <td>
                      <Pill value={d.status} />
                    </td>
                    <td>
                      <Pill value={d.printStatus} />
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}

function Requirements({ data, stage }: { data: Workspace; stage: Row }) {
  const [edit, setEdit] = useState(false),
    action = useStaffAction();
  return (
    <section className="period-section">
      <div className="staff-section-heading">
        <h2>Комплект документов · {String(stage.code)}</h2>
        <button
          className="btn btn-secondary"
          disabled={stage.status === "completed"}
          onClick={() => setEdit(true)}
        >
          <Plus size={16} />
          Добавить документ
        </button>
      </div>
      <div className="period-requirements">
        {data.requirements
          .filter((r) => r.stageId === stage.id)
          .map((r) => (
            <div key={r.id}>
              <span>{String(r.name)}</span>
              <span className="text-[12px] text-muted">
                {r.isRequired ? "Обязательный" : "Необязательный"} ·{" "}
                {text(r.dueDate)}
              </span>
              <button
                className="icon-btn text-danger"
                aria-label={`Исключить ${r.name}`}
                title="Исключить из комплекта"
                disabled={action.busy || stage.status === "completed"}
                onClick={() =>
                  void action.run(
                    `stage-periods/${stage.id}/requirements/${r.id}`,
                    {},
                    "DELETE",
                  )
                }
              >
                <Trash2 size={15} />
              </button>
            </div>
          ))}
      </div>
      {edit && (
        <RecordForm
          title="Добавить документ в этап"
          path={`stage-periods/${stage.id}/requirements`}
          fields={[
            {
              key: "documentTypeId",
              label: "Вид документа",
              reference: "document-types",
              required: true,
            },
            { key: "dueDate", label: "Срок сдачи", type: "date" },
            { key: "isRequired", label: "Обязательный", type: "checkbox" },
          ]}
          initial={{ dueDate: stage.plannedEnd, isRequired: true }}
          onClose={() => setEdit(false)}
        />
      )}
    </section>
  );
}
