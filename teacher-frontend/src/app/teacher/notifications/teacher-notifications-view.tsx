"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Bell, Check, CheckCheck, ChevronRight } from "lucide-react";
import { useMemo } from "react";
import { useToast } from "@/components/ToastProvider";
import { Button, Card, EmptyState, ErrorState, PageHeader, SkeletonCard } from "@/components/ui";
import { teacherApi, teacherQueryKeys, errorMessage } from "@/lib/api";
import { formatDateTime } from "@/lib/format";

export function TeacherNotificationsView() {
  const queryClient = useQueryClient();
  const { notify } = useToast();
  const query = useQuery({ queryKey: teacherQueryKeys.notifications, queryFn: teacherApi.notifications });

  const unread = useMemo(
    () => (query.data ?? []).filter((item) => !item.isRead).length,
    [query.data],
  );

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: teacherQueryKeys.notifications });
  };

  const readMutation = useMutation({
    mutationFn: (id: string) => teacherApi.markNotificationRead(id),
    onSuccess: () => invalidate(),
    onError: (error: unknown) => notify(errorMessage(error), "error"),
  });

  const readAllMutation = useMutation({
    mutationFn: () => teacherApi.markAllNotificationsRead(),
    onSuccess: () => {
      invalidate();
      notify("Все уведомления отмечены прочитанными.");
    },
    onError: (error: unknown) => notify(errorMessage(error), "error"),
  });

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }

  if (query.isPending) {
    return (
      <div className="flex flex-col gap-4">
        <SkeletonCard lines={2} />
        <SkeletonCard lines={2} />
      </div>
    );
  }

  return (
    <>
      <PageHeader
        title="Уведомления"
        subtitle={unread > 0 ? `Непрочитанных: ${unread}` : "Все уведомления прочитаны"}
        actions={
          <Button
            icon={CheckCheck}
            variant="secondary"
            disabled={unread === 0 || readAllMutation.isPending}
            onClick={() => readAllMutation.mutate()}
          >
            Прочитать все
          </Button>
        }
      />

      <Card className="p-0">
        {query.data && query.data.length === 0 ? (
          <EmptyState icon={Bell} title="Уведомлений пока нет" description="Новые события появятся здесь." />
        ) : (
          <ul className="divide-y divide-line-soft">
            {query.data?.map((item) => (
              <li
                key={item.id}
                className={`flex flex-wrap items-start gap-4 px-5 py-4 ${item.isRead ? "" : "bg-primary-soft/40"}`}
              >
                <span
                  className={`mt-1 h-2.5 w-2.5 shrink-0 rounded-full ${item.isRead ? "bg-line" : "bg-primary"}`}
                  aria-label={item.isRead ? "Прочитано" : "Не прочитано"}
                />
                <div className="min-w-0 flex-1">
                  <div className="text-[14px] font-semibold text-ink">{item.title}</div>
                  <p className="mt-1 text-[13px] text-muted">{item.message}</p>
                  <div className="mt-2 flex flex-wrap items-center gap-4 text-[12px] text-muted">
                    <span>{formatDateTime(item.createdAt)}</span>
                    {item.link && (
                      <a
                        href={item.link}
                        className="inline-flex items-center gap-1 font-semibold text-primary hover:text-primary-hover"
                      >
                        Перейти <ChevronRight size={13} />
                      </a>
                    )}
                  </div>
                </div>
                {!item.isRead && (
                  <Button
                    size="sm"
                    variant="secondary"
                    icon={Check}
                    disabled={readMutation.isPending}
                    onClick={() => readMutation.mutate(item.id)}
                  >
                    Отметить прочитанным
                  </Button>
                )}
              </li>
            ))}
          </ul>
        )}
      </Card>
    </>
  );
}
