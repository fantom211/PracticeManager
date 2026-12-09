"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useRef, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Check, Download, RotateCcw, Upload } from "lucide-react";
import { staffFileUrl, staffRequest } from "@/lib/staff/client";
import type { Row } from "@/lib/staff/model";
import { documentReady, text } from "@/lib/staff/model";
import { useToast } from "@/components/ToastProvider";
import { groupName, useWorkspace, type Workspace } from "./PracticeWorkspace";
import { Modal, Pill, StaffState, StaffTitle, useStaffAction } from "./StaffUI";

export function DocumentsWorkspace({
  participantId,
}: {
  participantId?: string;
}) {
  const query = useWorkspace();
  return (
    <>
      <StaffState loading={query.isPending} error={query.error} />
      {query.data && (
        <DocumentsContent data={query.data} participantId={participantId} />
      )}
    </>
  );
}

function DocumentsContent({
  data,
  participantId,
}: {
  data: Workspace;
  participantId?: string;
}) {
  const params = useSearchParams(),
    router = useRouter(),
    action = useStaffAction();
  const [category, setCategory] = useState("");
  const [group, setGroup] = useState(""),
    [practice, setPractice] = useState(""),
    [stage, setStage] = useState(params.get("stageId") ?? ""),
    [status, setStatus] = useState(params.get("status") ?? ""),
    [search, setSearch] = useState(""),
    [sort, setSort] = useState("name");
  const [selected, setSelected] = useState<string[]>([]),
    [decision, setDecision] = useState<"accept" | "return" | null>(null),
    [comment, setComment] = useState("");
  const person = data.participants.find((p) => p.id === participantId);
  const all = data.documents.filter(
    (d) => !participantId || d.participantId === participantId,
  );
  const categories = Array.from(
    new Set(all.map((d) => String(d.documentTypeId))),
  );
  const active = categories.includes(category) ? category : categories[0];
  const filtered = all.filter(
    (d) =>
      (!group || d.groupId === group) &&
      (!practice || d.practiceId === practice) &&
      (!stage || d.practiceStageId === stage) &&
      (!status || d.status === status) &&
      (!search ||
        `${d.studentName} ${d.name}`
          .toLocaleLowerCase()
          .includes(search.toLocaleLowerCase())),
  );
  const rows = (
    participantId
      ? filtered
      : filtered.filter((d) => d.documentTypeId === active)
  ).sort((a, b) =>
    String(
      sort === "dueDate"
        ? a.dueDate
        : sort === "group"
          ? groupName(data, a.groupId)
          : a.studentName,
    ).localeCompare(
      String(
        sort === "dueDate"
          ? b.dueDate
          : sort === "group"
            ? groupName(data, b.groupId)
            : b.studentName,
      ),
      "ru",
    ),
  );
  const eligible = rows.filter(
    (d) => d.status === "submitted" && d.currentVersionId,
  );
  const selection = eligible.filter((d) => selected.includes(d.id));
  const reset = () => setSelected([]);
  return (
    <>
      {participantId && (
        <Link className="staff-back" href={`/staff/practices?stageId=${stage}`}>
          К списку студентов
        </Link>
      )}
      <StaffTitle
        title={
          participantId
            ? String(person?.studentName ?? "Документы студента")
            : "Документы"
        }
        subtitle={
          participantId ? "Документы выбранного периода практики" : undefined
        }
      />
      {!participantId && (
        <details className="period-template-disclosure">
          <summary>Шаблоны для студентов</summary>
          <PracticeTemplates data={data} />
        </details>
      )}
      <div className="staff-toolbar">
        <input
          className="input period-search"
          aria-label="Поиск документов и студентов"
          placeholder="Поиск по ФИО или документу"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value);
            reset();
          }}
        />
        <select
          className="input staff-filter"
          aria-label="Группа"
          value={group}
          onChange={(e) => {
            setGroup(e.target.value);
            reset();
          }}
        >
          <option value="">Все группы</option>
          {data.groups.map((g) => (
            <option key={g.id} value={g.id}>
              {String(g.name)}
            </option>
          ))}
        </select>
        <select
          className="input staff-filter"
          aria-label="Практика"
          value={practice}
          onChange={(e) => {
            setPractice(e.target.value);
            setStage("");
            reset();
          }}
        >
          <option value="">Все практики</option>
          {data.practices.map((p) => (
            <option key={p.id} value={p.id}>
              {String(p.professionalModule)} · {String(p.name)} ·{" "}
              {groupName(data, p.groupId)}
            </option>
          ))}
        </select>
        <select
          className="input staff-filter"
          aria-label="Этап"
          value={stage}
          onChange={(e) => {
            setStage(e.target.value);
            reset();
          }}
        >
          <option value="">Все этапы</option>
          {data.stages
            .filter((s) => !practice || s.practiceId === practice)
            .map((s) => (
              <option key={s.id} value={s.id}>
                {String(s.code)} ·{" "}
                {groupName(
                  data,
                  data.practices.find((p) => p.id === s.practiceId)?.groupId,
                )}
              </option>
            ))}
        </select>
        <select
          className="input staff-filter"
          aria-label="Статус документа"
          value={status}
          onChange={(e) => {
            setStatus(e.target.value);
            reset();
          }}
        >
          <option value="">Все статусы</option>
          <option value="submitted">На проверке</option>
          <option value="accepted">Принято</option>
          <option value="returned">Возвращено</option>
          <option value="notUploaded">Не загружено</option>
        </select>
        <select
          className="input staff-filter"
          aria-label="Сортировка документов"
          value={sort}
          onChange={(e) => setSort(e.target.value)}
        >
          <option value="name">По ФИО</option>
          <option value="group">По группе</option>
          <option value="dueDate">По сроку сдачи</option>
        </select>
      </div>
      <div className={participantId ? "" : "document-category-layout"}>
        {!participantId && (
          <nav
            className="document-categories"
            aria-label="Категории документов"
          >
            {categories.map((id) => (
              <button
                key={id}
                aria-pressed={id === active}
                onClick={() => {
                  setCategory(id);
                  reset();
                }}
              >
                <span>
                  {String(all.find((d) => d.documentTypeId === id)?.name)}
                </span>
                <span>
                  {
                    filtered.filter(
                      (d) =>
                        d.documentTypeId === id && d.status === "submitted",
                    ).length
                  }
                </span>
              </button>
            ))}
          </nav>
        )}
        <div className="min-w-0">
          <div className="staff-section-heading">
            <h2>
              {participantId
                ? "Документы"
                : String(
                    all.find((d) => d.documentTypeId === active)?.name ??
                      "Документы",
                  )}{" "}
              · {rows.length}
            </h2>
            <div className="flex flex-wrap items-center gap-2">
              <span className="text-[12px] text-muted">
                Выбрано: {selection.length}
              </span>
              <button
                className="btn btn-secondary"
                disabled={!selection.length}
                onClick={() => {
                  setComment("");
                  setDecision("accept");
                }}
              >
                <Check size={15} />
                Принять
              </button>
              <button
                className="btn btn-secondary"
                disabled={!selection.length}
                onClick={() => {
                  setComment("");
                  setDecision("return");
                }}
              >
                <RotateCcw size={15} />
                Вернуть
              </button>
            </div>
          </div>
          <div className="staff-table-wrap">
            <table className="staff-table">
              <thead>
                <tr>
                  <th>
                    <input
                      type="checkbox"
                      aria-label="Выбрать все работы на проверке"
                      disabled={!eligible.length}
                      checked={
                        !!eligible.length &&
                        selection.length === eligible.length
                      }
                      onChange={(e) =>
                        setSelected(
                          e.target.checked ? eligible.map((d) => d.id) : [],
                        )
                      }
                    />
                  </th>
                  <th>{participantId ? "Документ" : "Студент"}</th>
                  <th>Группа / этап</th>
                  <th>Статус</th>
                  <th>Срок сдачи</th>
                  <th>Статус печати</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((d) => (
                  <tr
                    key={d.id}
                    className={[
                      "staff-table-row-link",
                      documentReady(d) ? "student-doc-ready" : "",
                    ]
                      .filter(Boolean)
                      .join(" ")}
                    role="link"
                    tabIndex={0}
                    onClick={(event) => {
                      const target = event.target as HTMLElement;
                      if (
                        target.closest(
                          "a,button,input,select,textarea,label,[role='button']",
                        )
                      )
                        return;
                      router.push(`/staff/documents/${d.id}`);
                    }}
                    onKeyDown={(event) => {
                      if (event.key !== "Enter" && event.key !== " ") return;
                      const target = event.target as HTMLElement;
                      if (
                        target.closest(
                          "a,button,input,select,textarea,label",
                        )
                      )
                        return;
                      event.preventDefault();
                      router.push(`/staff/documents/${d.id}`);
                    }}
                  >
                    <td>
                      <input
                        type="checkbox"
                        aria-label={`Выбрать ${d.studentName}: ${d.name} ${d.stageCode}`}
                        disabled={
                          d.status !== "submitted" || !d.currentVersionId
                        }
                        checked={selected.includes(d.id)}
                        onChange={(e) =>
                          setSelected((ids) =>
                            e.target.checked
                              ? [...ids, d.id]
                              : ids.filter((id) => id !== d.id),
                          )
                        }
                      />
                    </td>
                    <td>
                      <Link
                        className="staff-row-link"
                        href={`/staff/documents/${d.id}`}
                      >
                        {String(participantId ? d.name : d.studentName)}
                      </Link>
                    </td>
                    <td>
                      {groupName(data, d.groupId)}
                      <span className="block text-[12px] text-muted">
                        {String(d.stageCode)}
                      </span>
                    </td>
                    <td>
                      <Pill value={d.status} />
                    </td>
                    <td>
                      {text(d.dueDate)}
                      {d.dueDate &&
                        String(d.dueDate) <
                          new Date().toLocaleDateString("en-CA") &&
                        !["accepted", "submitted"].includes(
                          String(d.status),
                        ) && (
                          <span className="block text-[11px] text-danger">
                            Просрочено
                          </span>
                        )}
                    </td>
                    <td>
                      <Pill value={d.printStatus} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {!rows.length && <StaffState empty />}
        </div>
      </div>
      {decision && (
        <Modal
          title={
            decision === "accept"
              ? "Принять выбранные документы"
              : "Вернуть выбранные документы"
          }
          onClose={() => setDecision(null)}
        >
          <div className="p-5">
            <p className="mb-4 text-[14px]">Документов: {selection.length}</p>
            <label className="staff-field">
              {decision === "return"
                ? "Причина возврата (не менее 5 символов)"
                : "Комментарий"}
              <textarea
                className="input"
                rows={4}
                value={comment}
                onChange={(e) => setComment(e.target.value)}
              />
            </label>
          </div>
          <div className="staff-modal-footer">
            <button
              className="btn btn-secondary"
              disabled={action.busy}
              onClick={() => setDecision(null)}
            >
              Отмена
            </button>
            <button
              className="btn btn-primary"
              disabled={
                action.busy ||
                !selection.length ||
                (decision === "return" && comment.trim().length < 5)
              }
              onClick={async () => {
                if (
                  await action.run("document-batches", {
                    documents: selection.map((d) => ({
                      id: d.id,
                      versionId: d.currentVersionId,
                    })),
                    decision,
                    comment,
                  })
                ) {
                  reset();
                  setDecision(null);
                }
              }}
            >
              Подтвердить
            </button>
          </div>
        </Modal>
      )}
    </>
  );
}

function PracticeTemplates({ data }: { data: Workspace }) {
  const input = useRef<HTMLInputElement>(null),
    cache = useQueryClient(),
    { notify } = useToast();
  const [stage, setStage] = useState(""),
    [busy, setBusy] = useState(false);
  const q = useQuery({
    queryKey: ["staff", "practice-templates"],
    queryFn: () => staffRequest<Row[]>("practice-templates"),
  });
  return (
    <section className="staff-section">
      <div className="staff-section-heading">
        <h2>Шаблоны для студентов</h2>
        <div className="flex flex-wrap gap-2">
          <select
            className="input staff-filter"
            aria-label="Этап для шаблона"
            value={stage}
            onChange={(e) => setStage(e.target.value)}
          >
            <option value="">Выберите этап</option>
            {data.stages.map((s) => (
              <option key={s.id} value={s.id}>
                {String(s.code)} ·{" "}
                {groupName(
                  data,
                  data.practices.find((p) => p.id === s.practiceId)?.groupId,
                )}
              </option>
            ))}
          </select>
          <button
            className="btn btn-secondary"
            disabled={!stage || busy}
            onClick={() => input.current?.click()}
          >
            <Upload size={16} />
            {busy ? "Загрузка…" : "Загрузить шаблон"}
          </button>
          <input
            type="file"
            className="hidden"
            accept=".pdf,.docx"
            ref={input}
            onChange={async (e) => {
              const file = e.target.files?.[0];
              e.target.value = "";
              if (!file) return;
              setBusy(true);
              try {
                const form = new FormData();
                form.set("file", file);
                form.set("stageId", stage);
                await staffRequest("practice-templates", {
                  method: "POST",
                  body: form,
                });
                await cache.invalidateQueries({ queryKey: ["staff"] });
                notify("Шаблон доступен студентам.", "success");
              } catch (error) {
                notify((error as Error).message, "error");
              } finally {
                setBusy(false);
              }
            }}
          />
        </div>
      </div>
      <StaffState loading={q.isPending} error={q.error} />
      {q.data?.map((t) => (
        <div className="period-template-row" key={t.id}>
          <span>
            {String(t.name)}{" "}
            <span className="text-[12px] text-muted">
              · {String(t.stageCode)}
            </span>
          </span>
          <a
            className="icon-btn"
            title="Скачать шаблон"
            aria-label={`Скачать ${t.name}`}
            href={staffFileUrl(`shared-templates/${t.id}`)}
            download
          >
            <Download size={16} />
          </a>
        </div>
      ))}
    </section>
  );
}
