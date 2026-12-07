"use client";

import Link from "next/link";
import { useParams, useSearchParams } from "next/navigation";
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import {
  ArrowUpRight,
  BookOpen,
  BriefcaseBusiness,
  Download,
  FileCheck2,
  GraduationCap,
  Pencil,
  Save,
  ShieldCheck,
} from "lucide-react";
import { resources, statusLabels, text, type Row } from "@/lib/staff/model";
import { staffFileUrl, staffRequest, toPage } from "@/lib/staff/client";
import { useStaffUser } from "./StaffShell";
import {
  Cell,
  RecordForm,
  ResourceList,
  StaffState,
  StaffTable,
  StaffTitle,
  useLookups,
} from "./StaffUI";
import { StaffDetail } from "./StaffDetail";
import { PracticeWorkspace } from "./PracticeWorkspace";
import { DocumentsWorkspace } from "./DocumentsWorkspace";

export function StaffScreen() {
  const params = useParams<{ section: string; segments?: string[] }>();
  const search = useSearchParams();
  const section = params.section,
    id = params.segments?.[0];
  const user = useStaffUser();
  if (section === "practices" && search.get("manage") !== "1")
    return <PracticeWorkspace practiceId={id} />;
  if (section === "documents" && !id)
    return <DocumentsWorkspace key={search.toString()} />;
  if (section === "participants" && id && search.get("tab") === "documents")
    return (
      <DocumentsWorkspace
        key={`${id}:${search.toString()}`}
        participantId={id}
      />
    );
  if (section === "dashboard") return <Dashboard />;
  if (section === "catalogs") return <Catalogs />;
  if (section === "reports") return <Reports />;
  if (section === "settings")
    return user.role === "admin" ? (
      <Settings />
    ) : (
      <StaffState error={new Error("Недостаточно прав.")} />
    );
  if (section === "profile") return <Profile />;
  if (id)
    return <StaffDetail key={`${section}:${id}`} resource={section} id={id} />;
  return (
    <ResourceList key={`${section}:${search.toString()}`} resource={section} />
  );
}

function Dashboard() {
  const user = useStaffUser();
  const q = useQuery({
    queryKey: ["staff", "dashboard"],
    queryFn: () =>
      staffRequest<{
        practices: Row[];
        participants: number;
        reviewQueue: Row[];
        returned: number;
        missingPlacements: Row[];
        deadlines: Row[];
      }>("dashboard"),
  });
  const lookups = useLookups();
  return (
    <>
      <StaffTitle
        title={
          user.role === "admin" ? "Учебная часть" : "Кабинет преподавателя"
        }
        subtitle={new Date().toLocaleDateString("ru-RU", {
          day: "numeric",
          month: "long",
          year: "numeric",
        })}
      />
      <StaffState loading={q.isPending} error={q.error} />
      {q.data && (
        <>
          <div className="staff-stat-grid">
            {[
              {
                label: "Текущие практики",
                value: q.data.practices.filter((p) => p.status === "inProgress")
                  .length,
                icon: BriefcaseBusiness,
                href: "practices?status=active",
                tone: "blue",
              },
              {
                label: "Студенты на практике",
                value: q.data.participants,
                icon: GraduationCap,
                href: "practices",
                tone: "green",
              },
              {
                label: "Ожидают проверки",
                value: q.data.reviewQueue.length,
                icon: FileCheck2,
                href: "documents?status=submitted",
                tone: "amber",
              },
              {
                label:
                  user.role === "admin"
                    ? "Без места практики"
                    : "Возвращено на доработку",
                value:
                  user.role === "admin"
                    ? q.data.missingPlacements.length
                    : q.data.returned,
                icon: ShieldCheck,
                href:
                  user.role === "admin"
                    ? "practices"
                    : "documents?status=returned",
                tone: "red",
              },
            ]
              .filter((_, index) => user.role === "admin" || index < 2)
              .map(({ label, value, icon: Icon, href, tone }) => (
                <Link
                  key={label}
                  href={`/staff/${href}`}
                  className="staff-stat"
                >
                  <span className={`staff-stat-icon ${tone}`}>
                    <Icon size={20} />
                  </span>
                  <span>
                    <strong>{value}</strong>
                    <span>{label}</span>
                  </span>
                  <ArrowUpRight size={15} className="ml-auto text-muted" />
                </Link>
              ))}
          </div>
          <section className="staff-section">
            <div className="staff-section-heading">
              <h2>Текущие практики</h2>
              <Link className="staff-inline-link" href="/staff/practices">
                Все практики
                <ArrowUpRight size={14} />
              </Link>
            </div>
            <StaffTable
              rows={q.data.practices.filter((p) => p.status === "inProgress")}
              columns={["name", "groupId", "startDate", "endDate", "status"]}
              href={(p) => `/staff/practices/${p.practiceId}?stageId=${p.id}`}
            />
          </section>
          <div className="staff-dashboard-columns">
            <section className="staff-section">
              <div className="staff-section-heading">
                <h2>Требуют проверки</h2>
                <Link
                  href="/staff/documents?status=submitted"
                  className="staff-inline-link"
                >
                  Все документы
                  <ArrowUpRight size={14} />
                </Link>
              </div>
              {q.data.reviewQueue.length ? (
                q.data.reviewQueue.map((doc) => (
                  <Link
                    key={doc.id}
                    href={`/staff/documents/${doc.id}`}
                    className="staff-queue-row"
                  >
                    <span className="staff-file-icon">
                      <FileCheck2 size={19} />
                    </span>
                    <span className="min-w-0 flex-1">
                      <strong>{String(doc.name)}</strong>
                      <span className="block text-[12px] text-muted">
                        <Cell
                          field="participantId"
                          value={doc.participantId}
                          lookups={lookups.data}
                        />
                      </span>
                    </span>
                    <ArrowUpRight size={16} />
                  </Link>
                ))
              ) : (
                <StaffState empty />
              )}
            </section>
            <section className="staff-section">
              <div className="staff-section-heading">
                <h2>Ближайшие сроки</h2>
                <Link className="staff-inline-link" href="/staff/documents">
                  Все документы
                  <ArrowUpRight size={14} />
                </Link>
              </div>
              {q.data.deadlines.map((task) => (
                <Link
                  key={task.id}
                  href={`/staff/documents/${task.id}`}
                  className="staff-deadline-row"
                >
                  <span className="staff-deadline-date">
                    {text(task.dueDate)}
                    {String(task.dueDate) <
                      new Date().toLocaleDateString("en-CA") && (
                      <span className="block text-danger">Просрочено</span>
                    )}
                  </span>
                  <span className="min-w-0">
                    <strong>{String(task.name)}</strong>
                    <span className="block text-[12px] text-muted">
                      <Cell
                        field="participantId"
                        value={task.participantId}
                        lookups={lookups.data}
                      />
                    </span>
                  </span>
                </Link>
              ))}
            </section>
          </div>
        </>
      )}
    </>
  );
}

function Catalogs() {
  const user = useStaffUser();
  if (user.role !== "admin")
    return <StaffState error={new Error("Раздел доступен учебной части.")} />;
  return (
    <>
      <StaffTitle title="Справочники" />
      <div className="staff-catalog-grid">
        {[
          "specialties",
          "professional-modules",
          "practice-types",
          "document-types",
          "practice-catalog",
          "document-requirements",
        ].map((resource) => (
          <Link
            key={resource}
            href={`/staff/${resource}`}
            className="staff-catalog-item"
          >
            <BookOpen size={21} className="text-primary" />
            <span>{resources[resource].title}</span>
            <ArrowUpRight size={17} />
          </Link>
        ))}
      </div>
    </>
  );
}

function Reports() {
  const [report, setReport] = useState("practice-summary");
  const q = useQuery({
    queryKey: ["staff", "reports", report],
    queryFn: async () => toPage(await staffRequest(`reports/${report}`)),
  });
  return (
    <>
      <StaffTitle
        title="Отчёты"
        actions={
          <a
            className="btn btn-secondary"
            href={staffFileUrl(`reports/${report}/export`)}
            download
          >
            <Download size={16} />
            Выгрузить CSV
          </a>
        }
      />
      <div className="staff-toolbar">
        <select
          className="input staff-report-select"
          aria-label="Тип отчёта"
          value={report}
          onChange={(e) => setReport(e.target.value)}
        >
          {[
            ["practice-summary", "Сводка по практикам"],
            ["missing-documents", "Невыполненные требования"],
            ["placements", "Распределение студентов"],
            ["assessments", "Ведомость оценок"],
          ].map(([value, label]) => (
            <option key={value} value={value}>
              {label}
            </option>
          ))}
        </select>
      </div>
      <StaffState
        loading={q.isPending}
        error={q.error}
        empty={q.data?.items.length === 0}
      />
      {q.data && (
        <StaffTable
          rows={q.data.items}
          columns={
            report === "missing-documents"
              ? ["name", "participantId", "status"]
              : report === "placements"
                ? ["studentId", "practiceId", "organizationId", "status"]
                : report === "assessments"
                  ? ["participantId", "grade", "result", "assessedAt"]
                  : [
                      "name",
                      "groupId",
                      "students",
                      "accepted",
                      "submitted",
                      "outstanding",
                      "status",
                    ]
          }
          href={
            report === "practice-summary"
              ? (r) => `/staff/practices/${r.id}`
              : undefined
          }
        />
      )}
    </>
  );
}

function Settings() {
  const q = useQuery({
    queryKey: ["staff", "settings"],
    queryFn: () => staffRequest<Row>("settings/college"),
  });
  const [edit, setEdit] = useState(false);
  return (
    <>
      <StaffTitle
        title="Настройки колледжа"
        actions={
          <button
            className="btn btn-primary"
            onClick={() => setEdit(true)}
            disabled={!q.data}
          >
            <Pencil size={16} />
            Изменить
          </button>
        }
      />
      <StaffState loading={q.isPending} error={q.error} />
      {q.data && (
        <section className="staff-section">
          <dl className="staff-facts staff-facts-grid">
            {[
              ["fullName", "Полное название"],
              ["shortName", "Краткое название"],
              ["city", "Город"],
              ["legalAddress", "Адрес"],
              ["directorFullName", "Руководитель"],
              ["phone", "Телефон"],
              ["email", "Email"],
            ].map(([key, label]) => (
              <div key={key}>
                <dt>{label}</dt>
                <dd>{text(q.data?.[key])}</dd>
              </div>
            ))}
          </dl>
        </section>
      )}
      {edit && q.data && (
        <RecordForm
          title="Настройки колледжа"
          path="settings/college"
          method="PATCH"
          initial={q.data}
          fields={[
            ["fullName", "Полное название"],
            ["shortName", "Краткое название"],
            ["city", "Город"],
            ["legalAddress", "Адрес"],
            ["directorFullName", "Руководитель"],
            ["phone", "Телефон"],
            ["email", "Email"],
          ].map(([key, label]) => ({
            key,
            label,
            required: key === "fullName",
          }))}
          onClose={() => setEdit(false)}
        />
      )}
    </>
  );
}

function Profile() {
  const user = useStaffUser();
  const [edit, setEdit] = useState(false);
  return (
    <>
      <StaffTitle title="Профиль" />
      <section className="staff-section">
        <div className="flex items-center gap-4">
          <span className="avatar h-14 w-14 text-[18px]">
            {user.displayName
              .split(" ")
              .slice(0, 2)
              .map((p) => p[0])
              .join("")}
          </span>
          <div>
            <h2 className="text-[20px] font-semibold">{user.displayName}</h2>
            <span className="text-muted">{statusLabels[user.role]}</span>
          </div>
        </div>
        <dl className="staff-facts mt-6">
          <div>
            <dt>Email</dt>
            <dd>{user.email}</dd>
          </div>
        </dl>
        <button
          className="btn btn-secondary mt-5"
          onClick={() => setEdit(true)}
        >
          <Save size={16} />
          Изменить пароль
        </button>
      </section>
      {edit && (
        <RecordForm
          title="Изменение пароля"
          path="auth/change-password"
          fields={[
            {
              key: "currentPassword",
              label: "Текущий пароль",
              type: "password",
              required: true,
            },
            {
              key: "newPassword",
              label: "Новый пароль",
              type: "password",
              required: true,
            },
          ]}
          onClose={() => setEdit(false)}
        />
      )}
    </>
  );
}
