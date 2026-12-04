"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowRight, BriefcaseBusiness, CalendarDays, Clock3 } from "lucide-react";
import Link from "next/link";
import { teacherApi, teacherQueryKeys, errorMessage } from "@/lib/api";
import { formatDate } from "@/lib/format";
import type { TeacherPracticeSummary } from "@/lib/types";
import { Card, EmptyState, ErrorState, PageHeader, SkeletonCard, StatusPill } from "@/components/ui";

export function TeacherPracticesView() {
  const query = useQuery({ queryKey: teacherQueryKeys.practices, queryFn: teacherApi.practices });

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

  const practices = query.data.items;

  return (
    <>
      <PageHeader
        title="Мои практики"
        subtitle="Практики, группы и студенты, закреплённые за преподавателем"
      />

      {practices.length === 0 ? (
        <Card>
          <EmptyState
            icon={BriefcaseBusiness}
            title="Практики не назначены"
            description="Когда учебная часть закрепит вас на практику, она появится здесь."
          />
        </Card>
      ) : (
        <div className="flex flex-col gap-4">
          {practices.map((item) => (
            <TeacherPracticeCard key={item.teacherPracticeId} item={item} />
          ))}
        </div>
      )}
    </>
  );
}

function TeacherPracticeCard({ item }: { item: TeacherPracticeSummary }) {
  return (
    <Link href={`/teacher/practices/${item.teacherPracticeId}`} className="card card-interactive block">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-2">
            <StatusPill label={item.statusLabel} tone={item.status === "completed" ? "success" : "info"} />
            <span className="text-[12px] text-muted">{item.practiceType}</span>
          </div>
          <h2 className="mt-2 text-[18px] font-semibold text-ink">{item.moduleCode}</h2>
          <p className="mt-0.5 text-[13px] text-ink">{item.practiceName}</p>
          <p className="mt-0.5 text-[13px] text-muted">{item.organization}</p>
          <div className="mt-3 flex flex-wrap gap-x-5 gap-y-2 text-[12px] text-muted">
            <span className="inline-flex items-center gap-1.5">
              <CalendarDays size={14} className="text-primary" />
              {formatDate(item.dateStart)} — {formatDate(item.dateEnd)}
            </span>
            <span className="inline-flex items-center gap-1.5">
              <Clock3 size={14} className="text-primary" />
              Этапы: {item.stagesCompleted}/{item.stagesTotal}
            </span>
          </div>
        </div>
        <div className="flex shrink-0 flex-col items-end gap-2">
          <div className="text-[12px] text-muted">Студентов: {item.studentsTotal}</div>
          <div className="text-[12px] text-muted">В процессе: {item.studentsInProgress}</div>
          <div className="text-[12px] text-muted">Документов на проверке: {item.documentsAwaitingReview}</div>
          <div className="text-[13px] font-semibold text-ink">Прогресс: {item.progressPercent}%</div>
          <span className="mt-1 inline-flex items-center gap-1 text-[13px] font-semibold text-primary">
            Открыть <ArrowRight size={14} />
          </span>
        </div>
      </div>
    </Link>
  );
}
