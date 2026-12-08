"use client";

import { useQuery } from "@tanstack/react-query";
import { AlertTriangle, ArrowRight, Bell, CalendarDays, ChevronDown, Clock3, FileWarning, GraduationCap } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, type ReactNode } from "react";
import { api, errorMessage, queryKeys } from "@/lib/api";
import { formatDate, formatDateTime, relativeDays } from "@/lib/format";
import { participantTone, stageTone } from "@/lib/statuses";
import type { DashboardInternshipDto, DeadlineDto, NotificationItem, ProblemStageDto } from "@/lib/types";
import {
  Card,
  EmptyState,
  ErrorState,
  PageHeader,
  SkeletonCard,
  SkeletonTable,
  StatusPill,
} from "@/components/ui";

export function DashboardView() {
  const query = useQuery({ queryKey: queryKeys.dashboard, queryFn: api.dashboard });
  const router = useRouter();

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }
  if (query.isPending || !query.data) {
    return (
      <div className="flex flex-col gap-5">
        <div className="skeleton h-9 w-64" />
        <div className="grid gap-4 md:grid-cols-4">
          <SkeletonCard lines={2} />
          <SkeletonCard lines={2} />
          <SkeletonCard lines={2} />
          <SkeletonCard lines={2} />
        </div>
        <SkeletonCard lines={4} />
        <SkeletonTable rows={4} />
      </div>
    );
  }

  const d = query.data;
  const current = d.active.find((item) => item.status === "inProgress") ?? null;
  const upcoming = d.active.filter((item) => item.participantId !== current?.participantId && item.status !== "inProgress");

  return (
    <>
      <PageHeader
        title="Личный кабинет"
        subtitle="Сводка по практикам, срокам и требованиям"
      />

      <div className="grid gap-4 sm:grid-cols-2">
        <SummaryCard label="Документы отправлены" value={`${current?.documentsSubmitted ?? 0}/${current?.documentsTotal ?? 0}`} />
        <SummaryCard label="Документы приняты" value={`${current?.documentsAccepted ?? 0}/${current?.documentsTotal ?? 0}`} />
      </div>

      {d.problemStages.length > 0 && (
        <div className="flex flex-col gap-3">
          {d.problemStages.map((ps) => (
            <ProblemRow key={`${ps.participantId}-${ps.stageId}`} problem={ps} />
          ))}
        </div>
      )}

      {current ? (
        <Card className="min-w-0">
          <div className="card-header">
            <div>
              <h2 className="section-title">Текущая практика</h2>
              <p className="section-subtitle">Основная информация и документы</p>
            </div>
          </div>
          <ActiveInternshipCard item={current} prominent />
        </Card>
      ) : (
        <Card>
          <EmptyState
            icon={GraduationCap}
            title="Текущая практика не назначена"
            description="Преподаватель ещё не начал практику. Предстоящие практики по учебному плану показаны ниже."
          />
        </Card>
      )}

      {upcoming.length > 0 && <Card className="min-w-0">
        <div className="card-header">
          <h2 className="section-title">Предстоящие практики</h2>
        </div>
        <div className="flex flex-col gap-3">{upcoming.map((item) => <ActiveInternshipCard key={item.participantId} item={item} upcoming />)}</div>
      </Card>}

      <div className="flex flex-col gap-5">
        <CollapsibleCard
          title="Ближайшие сроки"
          subtitle="Сроки сдачи документов, установленные руководителем"
        >
          <DeadlineList deadlines={d.upcomingDeadlines} />
        </CollapsibleCard>

        <CollapsibleCard
          title="Уведомления"
          subtitle="Новые события по вашим практикам"
          action={
            <Link
              href="/notifications"
              className="inline-flex items-center gap-1 text-[13px] font-semibold text-primary hover:text-primary-hover"
            >
              Все <ArrowRight size={14} />
            </Link>
          }
        >
          {d.notifications.length === 0 ? (
            <EmptyState icon={Bell} title="Новых уведомлений нет" />
          ) : (
            <NotificationList notifications={d.notifications} />
          )}
        </CollapsibleCard>
      </div>

      {d.history.length > 0 && (
        <Card>
          <div className="card-header">
            <div>
              <h2 className="section-title">История практик</h2>
              <p className="section-subtitle">Завершённые практики с сохранёнными результатами</p>
            </div>
          </div>
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Практика</th>
                  <th>Период</th>
                  <th>Организация</th>
                  <th>Результат</th>
                  <th className="actions">Оценка</th>
                </tr>
              </thead>
              <tbody>
                {d.history.map((item) => (
                  <tr
                    key={item.participantId}
                    onClick={() => router.push(`/internships?participantId=${item.participantId}`)}
                    onKeyDown={(event) => {
                      if (event.key === "Enter" || event.key === " ") {
                        event.preventDefault();
                        router.push(`/internships?participantId=${item.participantId}`);
                      }
                    }}
                    tabIndex={0}
                    className="cursor-pointer hover:bg-neutral-soft focus:outline-none focus-visible:bg-neutral-soft"
                  >
                    <td>
                      <div className="font-medium">
                        <div>{item.moduleCode}</div>
                        <div className="text-[12px] text-muted">{item.practiceName}</div>
                      </div>
                    </td>
                    <td className="whitespace-nowrap text-[13px] text-muted">
                      {formatDate(item.dateStart)} — {formatDate(item.dateEnd)}
                    </td>
                    <td className="text-[13px]">{item.organization}</td>
                    <td>
                      <StatusPill
                        label={item.statusLabel}
                        tone={item.status === "completed" ? "success" : participantTone(item.status)}
                      />
                    </td>
                    <td className="actions font-semibold">{item.grade ?? "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      )}
    </>
  );
}

function CollapsibleCard({
  title,
  subtitle,
  action,
  children,
}: {
  title: string;
  subtitle?: string;
  action?: ReactNode;
  children: ReactNode;
}) {
  const [open, setOpen] = useState(true);
  return (
    <Card className="min-w-0">
      <div className="card-header" style={{ marginBottom: 0 }}>
        <button
          type="button"
          onClick={() => setOpen((value) => !value)}
          aria-expanded={open}
          className="flex min-w-0 items-start gap-2 text-left"
        >
          <ChevronDown
            size={18}
            className={`mt-1 shrink-0 text-muted transition-transform ${open ? "" : "-rotate-90"}`}
            aria-hidden="true"
          />
          <span className="min-w-0">
            <span className="section-title block">{title}</span>
            {subtitle && <span className="section-subtitle block">{subtitle}</span>}
          </span>
        </button>
        {action}
      </div>
      {open && <div className="mt-5">{children}</div>}
    </Card>
  );
}

function SummaryCard({
  icon: Icon,
  label,
  value,
  hint,
  tone = "neutral",
  href,
}: {
  icon?: typeof Clock3;
  label: string;
  value: string | number;
  hint?: string;
  tone?: "neutral" | "warning";
  href?: string;
}) {
  const content = (
    <div className="flex items-start gap-3">
      {Icon && <div className={`flex h-10 w-10 shrink-0 items-center justify-center rounded-xl ${tone === "warning" ? "bg-warning-soft text-warning" : "bg-primary-soft text-primary"}`}><Icon size={20} /></div>}
      <div className="min-w-0">
        <div className="text-[24px] font-bold leading-none text-ink">{value}</div>
        <div className="mt-1 text-[12px] text-muted">{label}</div>
        {hint && <div className="mt-0.5 text-[11px] text-muted">{hint}</div>}
      </div>
    </div>
  );
  if (href) {
    return (
      <Link href={href} className="card card-interactive block">
        {content}
      </Link>
    );
  }
  return <Card className="p-4">{content}</Card>;
}

function ActiveInternshipCard({ item, prominent = false, upcoming = false }: { item: DashboardInternshipDto; prominent?: boolean; upcoming?: boolean }) {
  return (
    <Link
      href={`/internships?participantId=${item.participantId}`}
      className={`block rounded-xl border border-line transition-colors hover:border-primary/40 hover:bg-[#FAFCFF] ${prominent ? "p-5" : "p-4"}`}
    >
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <div className="flex flex-wrap items-center gap-2">
            <span className={`${prominent ? "text-[18px]" : "text-[14px]"} font-semibold text-ink`}>{item.practiceName}</span>
            <StatusPill label={item.statusLabel} tone={participantTone(item.status)} />
          </div>
          <div className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-[13px] text-ink">
            <span>{item.organization}</span>
            <span>{item.plannedHours} ч.</span>
            {!upcoming && <span>Документы {item.documentsAccepted} из {item.documentsTotal}</span>}
            <span>{item.currentStage ?? "Этап не указан"}</span>
          </div>
          <div className="mt-1 text-[12px] text-muted">{formatDate(item.dateStart)} — {formatDate(item.dateEnd)}</div>
        </div>
        <div className="text-right">
          <div className="text-[13px] font-semibold text-ink">
            {item.moduleCode}
          </div>
          <div className="mt-0.5 text-[11px] text-muted">
            {item.completedHours}/{item.plannedHours} ч.
          </div>
        </div>
      </div>
      <div className="mt-3 flex flex-wrap items-center gap-x-4 gap-y-1 text-[12px] text-muted">
        {item.currentStage && (
          <span className="inline-flex items-center gap-1">
            <Clock3 size={13} /> {item.currentStage}
          </span>
        )}
        {item.nextDeadline && (
          <span className={`inline-flex items-center gap-1 ${item.nextDeadline.daysLeft < 0 ? "text-danger" : ""}`}>
            <CalendarDays size={13} /> {formatDate(item.nextDeadline.date)} ·{" "}
            {relativeDays(item.nextDeadline.daysLeft)}
          </span>
        )}
        {item.outstandingCount > 0 && (
          <span className="inline-flex items-center gap-1 text-warning">
            <FileWarning size={13} /> Требований: {item.outstandingCount}
          </span>
        )}
      </div>
    </Link>
  );
}

function ShowAllButton({
  expanded,
  total,
  onClick,
}: {
  expanded: boolean;
  total: number;
  onClick: () => void;
}) {
  if (total <= 3) return null;
  return (
    <button
      type="button"
      onClick={onClick}
      className="mt-3 inline-flex w-fit items-center gap-1 text-[12px] font-semibold text-primary hover:text-primary-hover"
    >
      {expanded ? "Свернуть" : `Показать все (${total})`}
      <ChevronDown size={14} className={expanded ? "rotate-180" : ""} aria-hidden="true" />
    </button>
  );
}

function DeadlineList({ deadlines }: { deadlines: DeadlineDto[] }) {
  const [expanded, setExpanded] = useState(false);
  if (deadlines.length === 0) {
    return <EmptyState icon={CalendarDays} title="Ближайших сроков нет" />;
  }
  const visible = expanded ? deadlines : deadlines.slice(0, 3);
  return (
    <div>
      <div className="flex flex-col divide-y divide-line-soft">
        {visible.map((deadline, index) => (
          <DeadlineRow
            key={`${deadline.participantId}-${deadline.date}-${deadline.title}-${index}`}
            deadline={deadline}
          />
        ))}
      </div>
      <ShowAllButton
        expanded={expanded}
        total={deadlines.length}
        onClick={() => setExpanded((value) => !value)}
      />
    </div>
  );
}

function NotificationList({ notifications }: { notifications: NotificationItem[] }) {
  const [expanded, setExpanded] = useState(false);
  const sorted = [...notifications].sort(
    (a, b) => Number(a.isRead) - Number(b.isRead) || Date.parse(b.createdAt) - Date.parse(a.createdAt),
  );
  const visible = expanded ? sorted : sorted.slice(0, 3);
  return (
    <div>
      <div className="flex flex-col divide-y divide-line-soft">
        {visible.map((notification) => (
          <Link
            key={notification.id}
            href={notification.link ?? "/notifications"}
            className={`flex gap-3 py-3 first:pt-0 last:pb-0 ${notification.isRead ? "opacity-70" : ""}`}
          >
            <span
              className={`mt-1 flex h-8 w-8 shrink-0 items-center justify-center rounded-lg ${
                notification.isRead ? "bg-neutral-soft text-muted" : "bg-primary-soft text-primary"
              }`}
            >
              <Bell size={15} />
            </span>
            <span className="min-w-0 flex-1">
              <span className="flex items-center gap-2">
                <span className="truncate text-[13px] font-semibold text-ink">{notification.title}</span>
                {!notification.isRead && (
                  <span className="h-1.5 w-1.5 shrink-0 rounded-full bg-primary" aria-label="Новое" />
                )}
              </span>
              <span className="mt-0.5 block truncate text-[12px] text-muted">{notification.message}</span>
              <span className="mt-1 block text-[11px] text-muted">
                {formatDateTime(notification.createdAt)}
              </span>
            </span>
          </Link>
        ))}
      </div>
      <ShowAllButton
        expanded={expanded}
        total={sorted.length}
        onClick={() => setExpanded((value) => !value)}
      />
    </div>
  );
}

function DeadlineRow({ deadline }: { deadline: DeadlineDto }) {
  const overdue = deadline.daysLeft < 0;
  const urgent = deadline.daysLeft >= 0 && deadline.daysLeft <= 3;
  const soon = deadline.daysLeft > 3 && deadline.daysLeft <= 7;
  const tone = overdue || urgent ? "danger" : soon ? "warning" : "primary";
  const iconClass =
    tone === "danger"
      ? "bg-danger-soft text-danger"
      : tone === "warning"
        ? "bg-warning-soft text-warning"
        : "bg-primary-soft text-primary";
  return (
    <Link
      href={`/internships?participantId=${deadline.participantId}`}
      className="flex items-start gap-3 py-3 first:pt-0 last:pb-0"
    >
      <span className={`mt-1 flex h-8 w-8 shrink-0 items-center justify-center rounded-lg ${iconClass}`}>
        <CalendarDays size={15} />
      </span>
      <span className="min-w-0 flex-1">
        <span className="block text-[13px] font-medium text-ink">{deadline.title}</span>
        <span className="block text-[12px] text-muted">{deadline.practiceName}</span>
        <span
          className={`mt-0.5 block text-[11px] font-semibold ${
            tone === "danger" ? "text-danger" : tone === "warning" ? "text-warning" : "text-muted"
          }`}
        >
          {formatDate(deadline.date)} · {relativeDays(deadline.daysLeft)}
          {urgent ? " · срочно" : ""}
        </span>
      </span>
    </Link>
  );
}

function ProblemRow({ problem }: { problem: ProblemStageDto }) {
  return (
    <Link
      href={`/documents/${problem.stageId}?participantId=${problem.participantId}`}
      className="flex items-start gap-3 rounded-lg border border-danger/20 bg-danger-soft/30 px-3 py-2.5"
    >
      <AlertTriangle size={16} className="mt-0.5 shrink-0 text-danger" />
      <div className="min-w-0 flex-1">
        <div className="text-[13px] font-medium text-ink">
          {problem.practiceName} · {problem.stageName}
        </div>
        <div className="text-[12px] text-muted">
          {problem.reason} · документ: {problem.documentName}
          {problem.plannedEnd ? ` · до ${formatDate(problem.plannedEnd)}` : ""}
        </div>
      </div>
      <StatusPill label="Проблема" tone={stageTone("problem")} dot={false} />
    </Link>
  );
}
