"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { BookOpen, ChevronDown, ChevronUp, Save, Send } from "lucide-react";
import { useState } from "react";
import { useToast } from "@/components/ToastProvider";
import { api, errorMessage, queryKeys } from "@/lib/api";
import { formatDate, formatDateTime } from "@/lib/format";
import type { AssignmentListItem } from "@/lib/types";
import {
  Alert,
  Button,
  Card,
  EmptyState,
  ErrorState,
  PageHeader,
  SkeletonCard,
  StatusPill,
} from "@/components/ui";

export function AssignmentsView() {
  const query = useQuery({ queryKey: queryKeys.assignments, queryFn: api.assignments });

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }
  if (query.isPending || !query.data) {
    return (
      <div className="flex flex-col gap-5">
        <div className="skeleton h-9 w-64" />
        <SkeletonCard lines={4} />
        <SkeletonCard lines={4} />
      </div>
    );
  }

  const items = query.data.items;

  return (
    <>
      <PageHeader
        title="Задания"
        subtitle="Задания от руководителя и отчёт студента по каждой практике"
      />

      {items.length === 0 ? (
        <Card>
          <EmptyState
            icon={BookOpen}
            title="Заданий пока нет"
            description="Когда преподаватель назначит задание по практике, оно появится здесь."
          />
        </Card>
      ) : (
        <div className="flex flex-col gap-4">
          {items.map((item) => (
            <AssignmentCard key={item.assignmentId} item={item} />
          ))}
        </div>
      )}
    </>
  );
}

function AssignmentCard({ item }: { item: AssignmentListItem }) {
  const [open, setOpen] = useState(false);
  return (
    <Card className="p-0 overflow-hidden">
      <button
        type="button"
        className="flex w-full items-start justify-between gap-4 p-5 text-left hover:bg-[#FAFCFF]"
        onClick={() => setOpen((v) => !v)}
        aria-expanded={open}
      >
        <div className="min-w-0">
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-[13px] font-semibold text-primary">{item.moduleCode}</span>
            <StatusPill
              label={item.statusLabel}
              tone={item.status === "submitted" ? "success" : "neutral"}
            />
            <span className="text-[12px] text-muted">v{item.templateVersion}</span>
          </div>
          <h2 className="mt-1 text-[16px] font-semibold text-ink">{item.title}</h2>
          <p className="mt-0.5 text-[13px] text-muted">
            {item.practiceName} · {item.organization}
          </p>
          <p className="mt-1 text-[12px] text-muted">
            {formatDate(item.dateStart)} — {formatDate(item.dateEnd)}
            {item.reportSubmittedAt
              ? ` · Отчёт отправлен ${formatDateTime(item.reportSubmittedAt)}`
              : item.reportUpdatedAt
                ? ` · Черновик ${formatDateTime(item.reportUpdatedAt)}`
                : " · Отчёт не заполнен"}
          </p>
        </div>
        <span className="mt-1 shrink-0 text-muted">
          {open ? <ChevronUp size={18} /> : <ChevronDown size={18} />}
        </span>
      </button>
      {open && <AssignmentEditor participantId={item.participantId} canEdit={item.canEditReport} />}
    </Card>
  );
}

function AssignmentEditor({ participantId, canEdit }: { participantId: string; canEdit: boolean }) {
  const queryClient = useQueryClient();
  const { notify } = useToast();
  const detailQuery = useQuery({
    queryKey: queryKeys.internshipDetail(participantId),
    queryFn: () => api.internshipDetail(participantId),
  });

  const assignment = detailQuery.data?.assignment ?? null;
  const [draft, setDraft] = useState<{ completedTasks: string; acquiredSkills: string; didacticUnits: string } | null>(null);
  const [serverError, setServerError] = useState<string | null>(null);

  const current = draft ?? {
    completedTasks: assignment?.completedTasks ?? "",
    acquiredSkills: assignment?.acquiredSkills ?? "",
    didacticUnits: assignment?.didacticUnits ?? "",
  };

  const invalidate = async () => {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: queryKeys.assignments }),
      queryClient.invalidateQueries({ queryKey: queryKeys.internshipDetail(participantId) }),
      queryClient.invalidateQueries({ queryKey: queryKeys.dashboard }),
    ]);
  };

  const saveMutation = useMutation({
    mutationFn: () =>
      api.updateAssignmentReport(participantId, {
        completedTasks: current.completedTasks,
        acquiredSkills: current.acquiredSkills,
        didacticUnits: current.didacticUnits,
      }),
    onSuccess: async () => {
      setServerError(null);
      setDraft(null);
      await invalidate();
      notify("Отчёт сохранён.");
    },
    onError: (err: unknown) => {
      const msg = errorMessage(err);
      setServerError(msg);
      notify(msg, "error");
    },
  });

  const submitMutation = useMutation({
    mutationFn: async () => {
      await api.updateAssignmentReport(participantId, {
        completedTasks: current.completedTasks,
        acquiredSkills: current.acquiredSkills,
        didacticUnits: current.didacticUnits,
      });
      return api.submitAssignmentReport(participantId);
    },
    onSuccess: async () => {
      setServerError(null);
      setDraft(null);
      await invalidate();
      notify("Отчёт по заданию отправлен.");
    },
    onError: (err: unknown) => {
      const msg = errorMessage(err);
      setServerError(msg);
      notify(msg, "error");
    },
  });

  if (detailQuery.isError) {
    return (
      <div className="border-t border-line p-5">
        <ErrorState message={errorMessage(detailQuery.error)} onRetry={() => void detailQuery.refetch()} />
      </div>
    );
  }
  if (detailQuery.isPending || !assignment) {
    return (
      <div className="border-t border-line p-5">
        <div className="skeleton h-24" />
      </div>
    );
  }

  const editable = canEdit && !assignment.reportSubmittedAt;
  const busy = saveMutation.isPending || submitMutation.isPending;

  return (
    <div className="border-t border-line p-5">
      <div className="grid grid-cols-1 gap-5 xl:grid-cols-2">
        <div className="flex flex-col gap-4">
          <div>
            <div className="text-[12px] font-medium text-muted">Содержание задания (от преподавателя)</div>
            <div className="mt-1 whitespace-pre-line rounded-lg bg-neutral-soft p-3 text-[13px] text-ink">
              {assignment.instructorContent || "—"}
            </div>
          </div>
          <div>
            <div className="text-[12px] font-medium text-muted">Требования</div>
            <div className="mt-1 whitespace-pre-line rounded-lg bg-neutral-soft p-3 text-[13px] text-ink">
              {assignment.requirements || "—"}
            </div>
          </div>
          <div className="text-[12px] text-muted">
            Назначено: {formatDateTime(assignment.assignedAt)} · Версия шаблона: v{assignment.templateVersion}
          </div>
        </div>

        <div className="flex flex-col gap-4">
          <div>
            <label className="label" htmlFor={`completed-${participantId}`}>Выполненные задачи</label>
            <textarea
              id={`completed-${participantId}`}
              className="textarea min-h-[96px]"
              value={current.completedTasks}
              disabled={!editable || busy}
              onChange={(e) => setDraft({ ...current, completedTasks: e.target.value })}
              placeholder="Опишите выполненные задачи"
            />
          </div>
          <div>
            <label className="label" htmlFor={`skills-${participantId}`}>Приобретённые навыки</label>
            <textarea
              id={`skills-${participantId}`}
              className="textarea min-h-[96px]"
              value={current.acquiredSkills}
              disabled={!editable || busy}
              onChange={(e) => setDraft({ ...current, acquiredSkills: e.target.value })}
              placeholder="Опишите приобретённые навыки"
            />
          </div>
          <div>
            <label className="label" htmlFor={`didactic-${participantId}`}>Дидактические единицы / выводы</label>
            <textarea
              id={`didactic-${participantId}`}
              className="textarea min-h-[96px]"
              value={current.didacticUnits}
              disabled={!editable || busy}
              onChange={(e) => setDraft({ ...current, didacticUnits: e.target.value })}
              placeholder="Укажите дидактические единицы и выводы"
            />
          </div>

          {!editable && (
            <Alert tone="info">
              {assignment.reportSubmittedAt
                ? "Отчёт отправлен. Редактирование недоступно."
                : "Редактирование отчёта недоступно."}
            </Alert>
          )}
          {serverError && <Alert tone="error">{serverError}</Alert>}

          {editable && (
            <div className="flex flex-wrap items-center gap-3">
              <Button
                variant="secondary"
                icon={Save}
                disabled={busy}
                onClick={() => saveMutation.mutate()}
              >
                Сохранить черновик
              </Button>
              <Button
                variant="primary"
                icon={Send}
                disabled={busy}
                onClick={() => {
                  if (window.confirm("Отправить отчёт по заданию? После отправки редактирование будет недоступно.")) {
                    submitMutation.mutate();
                  }
                }}
              >
                Отправить отчёт
              </Button>
              <span className="text-[12px] text-muted">
                {assignment.reportUpdatedAt ? `Сохранено: ${formatDateTime(assignment.reportUpdatedAt)}` : "Черновик ещё не сохранён"}
              </span>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
