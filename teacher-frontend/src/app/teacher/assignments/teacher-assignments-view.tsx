"use client";

import { useState } from "react";
import { Plus, Send } from "lucide-react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Modal } from "@/components/Modal";
import { useToast } from "@/components/ToastProvider";
import { Button, Card, EmptyState, ErrorState, PageHeader, SkeletonTable, StatusPill } from "@/components/ui";
import { teacherApi, teacherQueryKeys, errorMessage } from "@/lib/api";
import { formatDate, formatDateTime } from "@/lib/format";
import { taskTone } from "@/lib/statuses";
import type { TeacherAssignmentItem } from "@/lib/types";

export function TeacherAssignmentsView() {
  const query = useQuery({ queryKey: teacherQueryKeys.assignments, queryFn: teacherApi.assignments });
  const [createOpen, setCreateOpen] = useState(false);

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }

  if (query.isPending) {
    return (
      <div className="flex flex-col gap-5">
        <div className="skeleton h-9 w-64" />
        <SkeletonTable rows={3} />
      </div>
    );
  }

  const assignments = query.data ?? [];

  return (
    <>
      <PageHeader
        title="Задания"
        subtitle="Задания преподавателя по практикам и отчёты студентов"
        actions={
          <Button icon={Plus} variant="primary" onClick={() => setCreateOpen(true)}>
            Назначить задание
          </Button>
        }
      />

      {assignments.length === 0 ? (
        <Card>
          <EmptyState
            icon={Send}
            title="Задания не найдены"
            description="Назначьте первое задание студенту или группе."
          />
        </Card>
      ) : (
        <div className="flex flex-col gap-4">
          {assignments.map((assignment) => (
            <AssignmentCard key={assignment.assignmentId} assignment={assignment} />
          ))}
        </div>
      )}

      <CreateAssignmentModal open={createOpen} onClose={() => setCreateOpen(false)} />
    </>
  );
}

function AssignmentCard({ assignment }: { assignment: TeacherAssignmentItem }) {
  const queryClient = useQueryClient();
  const { notify } = useToast();
  const [comment, setComment] = useState("");

  const statusMutation = useMutation({
    mutationFn: (status: string) => teacherApi.setTaskStatus(assignment.assignmentId, status),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: teacherQueryKeys.assignments });
      notify("Статус задания обновлён.");
    },
    onError: (error: unknown) => notify(errorMessage(error), "error"),
  });

  const commentMutation = useMutation({
    mutationFn: (summary: string) => teacherApi.commentTask(assignment.assignmentId, summary),
    onSuccess: () => {
      setComment("");
      notify("Комментарий к заданию сохранён.");
    },
    onError: (error: unknown) => notify(errorMessage(error), "error"),
  });

  return (
    <Card>
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0">
          <div className="flex flex-wrap items-center gap-2">
            <StatusPill label={assignment.statusLabel} tone={taskTone(assignment.status)} />
            <span className="text-[12px] text-muted">{assignment.moduleCode}</span>
          </div>
          <h2 className="mt-2 text-[18px] font-semibold text-ink">{assignment.title}</h2>
          <p className="mt-1 text-[13px] text-ink">{assignment.practiceName}</p>
          <p className="mt-0.5 text-[12px] text-muted">
            {assignment.organization} · {formatDate(assignment.dateStart)} — {formatDate(assignment.dateEnd)}
          </p>
        </div>
        <div className="text-right text-[12px] text-muted">
          <div>Назначено: {formatDateTime(assignment.assignedAt)}</div>
          <div className="mt-1">
            Отчёт: {assignment.reportSubmittedAt ? `отправлен ${formatDateTime(assignment.reportSubmittedAt)}` : assignment.reportUpdatedAt ? `черновик от ${formatDateTime(assignment.reportUpdatedAt)}` : "не заполнен"}
          </div>
        </div>
      </div>

      <div className="mt-4 grid grid-cols-1 gap-4 border-t border-line pt-4 sm:grid-cols-2">
        <div className="rounded-xl bg-[#FAFCFF] p-4">
          <div className="text-[12px] font-medium uppercase tracking-wide text-muted">Отчёт студента</div>
          <p className="mt-2 text-[13px] text-ink">
            {assignment.hasReport ? "Отчёт подготовлен." : "Отчёт пока не подготовлен."}
          </p>
        </div>
        <div className="rounded-xl bg-[#FAFCFF] p-4">
          <div className="text-[12px] font-medium uppercase tracking-wide text-muted">Комментарий преподавателя</div>
          <input
            className="input mt-2"
            value={comment}
            onChange={(event) => setComment(event.target.value)}
            placeholder="Комментарий для студента"
            aria-label="Комментарий для студента"
          />
          <div className="mt-2">
            <Button
              variant="secondary"
              size="sm"
              icon={Send}
              disabled={commentMutation.isPending || !comment.trim()}
              onClick={() => commentMutation.mutate(comment.trim())}
            >
              Отправить
            </Button>
          </div>
        </div>
      </div>

      {assignment.canChangeStatus && (
        <div className="mt-4 flex flex-wrap items-center gap-2">
          <select
            className="input max-w-[180px]"
            value={assignment.status}
            aria-label="Статус задания"
            onChange={(event) => statusMutation.mutate(event.target.value)}
          >
            <option value="assigned">Назначено</option>
            <option value="inProgress">В процессе</option>
            <option value="submitted">На проверке</option>
            <option value="accepted">Принято</option>
            <option value="returned">Возвращено</option>
          </select>
        </div>
      )}
    </Card>
  );
}

function CreateAssignmentModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const createMutation = useMutation({
    mutationFn: () =>
      teacherApi.createAssignment({
        participantId: "11111111-1111-1111-1111-111111111101",
        title: "Новое задание",
        description: "Описание задания.",
        requirements: "Требования к заданию.",
        deadline: new Date().toISOString().slice(0, 10),
      }),
    onSuccess: () => onClose(),
    onError: () => undefined,
  });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Новое задание"
      footer={
        <div className="flex items-center gap-2">
          <Button variant="secondary" onClick={onClose}>
            Отмена
          </Button>
          <Button variant="primary" disabled={createMutation.isPending} onClick={() => createMutation.mutate()}>
            Создать
          </Button>
        </div>
      }
    >
      <p className="text-[13px] text-muted">Форма назначения задания будет доступна после реализации teacher backend.</p>
    </Modal>
  );
}
