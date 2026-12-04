"use client";

import { useQuery } from "@tanstack/react-query";
import { Award, BriefcaseBusiness, GraduationCap } from "lucide-react";
import { teacherApi, teacherQueryKeys, errorMessage } from "@/lib/api";
import { formatDate } from "@/lib/format";
import type { TeacherPracticeSummary } from "@/lib/types";
import { Card, ErrorState, PageHeader } from "@/components/ui";

export function TeacherProgressView() {
  const query = useQuery({ queryKey: teacherQueryKeys.practices, queryFn: teacherApi.practices });

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }

  if (query.isPending) {
    return (
      <div className="flex flex-col gap-5">
        <div className="skeleton h-9 w-64" />
        <div className="h-40 w-full rounded-2xl border border-line bg-white" />
        <div className="h-40 w-full rounded-2xl border border-line bg-white" />
      </div>
    );
  }

  const practices = query.data?.items ?? [];

  const averageProgress = practices.length
    ? Math.round(practices.reduce((sum, practice) => sum + practice.progressPercent, 0) / practices.length)
    : 0;

  const inProgressStudents = practices.reduce((sum, practice) => sum + practice.studentsInProgress, 0);

  return (
    <>
      <PageHeader
        title="Академический прогресс"
        subtitle="Прогресс по практикам, этапам и результатам аттестаций"
      />

      <div className="grid grid-cols-2 gap-4 xl:grid-cols-4">
        <ProgressStat icon={BriefcaseBusiness} label="Практики" value={practices.length} />
        <ProgressStat icon={GraduationCap} label="Студентов в процессе" value={inProgressStudents} />
        <ProgressStat icon={Award} label="Средний прогресс" value={`${averageProgress}%`} />
        <ProgressStat icon={Award} label="Аттестации" value="1" />
      </div>

      <Card className="min-w-0">
        <div className="card-header">
          <div>
            <h2 className="section-title">Прогресс по практикам</h2>
            <p className="section-subtitle">Динамика прохождения этапов практики</p>
          </div>
        </div>
        {practices.length === 0 ? (
          <p className="text-[13px] text-muted">Практики не найдены.</p>
        ) : (
          <div className="flex flex-col gap-5">
            {practices.map((practice) => (
              <ProgressRow key={practice.teacherPracticeId} practice={practice} />
            ))}
          </div>
        )}
      </Card>
    </>
  );
}

function ProgressStat({ icon: Icon, label, value }: { icon: typeof BriefcaseBusiness; label: string; value: string | number }) {
  return (
    <Card className="p-4">
      <div className="flex items-start gap-3">
        <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-primary-soft text-primary">
          <Icon size={20} />
        </div>
        <div className="min-w-0">
          <div className="text-[24px] font-bold leading-none text-ink">{value}</div>
          <div className="mt-1 text-[12px] text-muted">{label}</div>
        </div>
      </div>
    </Card>
  );
}

function ProgressRow({ practice }: { practice: TeacherPracticeSummary }) {
  const percent = Math.min(100, Math.max(0, practice.progressPercent));
  return (
    <div className="rounded-xl border border-line p-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-[14px] font-semibold text-primary">{practice.moduleCode}</span>
            <span className="text-[13px] font-semibold text-ink">{practice.practiceName}</span>
          </div>
          <div className="mt-1 text-[12px] text-muted">
            {practice.organization} · {formatDate(practice.dateStart)} — {formatDate(practice.dateEnd)}
          </div>
        </div>
        <div className="text-right text-[12px] text-muted">
          <div>
            Этапы: {practice.stagesCompleted}/{practice.stagesTotal}
          </div>
          <div className="mt-1">Документы приняты: {practice.documentsAccepted}</div>
        </div>
      </div>
      <div className="mt-3">
        <div className="progress-track">
          <div className="progress-fill" style={{ width: `${percent}%` }} />
        </div>
        <div className="mt-1 text-[11px] text-muted">Прогресс: {percent}%</div>
      </div>
    </div>
  );
}
