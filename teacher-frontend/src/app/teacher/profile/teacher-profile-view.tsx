"use client";

import { Award, BookOpen, GraduationCap } from "lucide-react";
import { useQuery } from "@tanstack/react-query";
import { teacherApi, teacherQueryKeys, errorMessage } from "@/lib/api";
import { initials } from "@/lib/format";
import { Card, ErrorState, PageHeader, StatusPill } from "@/components/ui";

export function TeacherProfileView() {
  const query = useQuery({ queryKey: teacherQueryKeys.me, queryFn: teacherApi.me });

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }

  if (query.isPending || !query.data) {
    return (
      <div className="flex flex-col gap-5">
        <div className="skeleton h-9 w-64" />
        <div className="card h-56" />
      </div>
    );
  }

  const teacher = query.data;

  return (
    <>
      <PageHeader title="Профиль" subtitle="Сведения о преподавателе и его учебной принадлежности" />

      <Card className="max-w-3xl">
        <div className="flex flex-col gap-6 sm:flex-row sm:items-start">
          <span className="avatar avatar-lg">{initials(teacher.shortName)}</span>
          <div className="min-w-0 flex-1">
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="text-[20px] font-semibold text-ink">{teacher.fullName}</h2>
              <StatusPill label={teacher.position} tone="info" dot={false} />
            </div>
            <p className="mt-1 text-[13px] text-muted">
              {teacher.specialtyCode} · {teacher.specialtyName}
            </p>
            <div className="mt-4 grid grid-cols-1 gap-3 text-[13px] sm:grid-cols-2">
              <Info label="Код преподавателя" value={teacher.teacherId} />
              <Info label="Учебная группа" value={teacher.group} />
            </div>
          </div>
        </div>
      </Card>

      <Card className="max-w-3xl">
        <div className="card-header">
          <div>
            <h2 className="section-title">Роль в системе</h2>
            <p className="section-subtitle">Что преподаватель может делать в кабинете</p>
          </div>
        </div>
        <ul className="flex flex-col gap-2 text-[13px] text-muted">
          <li className="flex items-center gap-2">
            <GraduationCap size={15} className="text-primary" /> Назначение практик и контроль этапов студентов.
          </li>
          <li className="flex items-center gap-2">
            <BookOpen size={15} className="text-primary" /> Проверка документов и фиксация замечаний.
          </li>
          <li className="flex items-center gap-2">
            <Award size={15} className="text-primary" /> Выставление итоговых оценок по аттестациям.
          </li>
        </ul>
      </Card>
    </>
  );
}

function Info({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <div className="text-[11px] font-medium uppercase tracking-wide text-muted">{label}</div>
      <div className="mt-0.5 font-medium text-ink">{value}</div>
    </div>
  );
}
