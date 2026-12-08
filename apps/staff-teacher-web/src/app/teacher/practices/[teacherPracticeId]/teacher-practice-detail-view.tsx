"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, BriefcaseBusiness, Building2, CalendarDays, GraduationCap } from "lucide-react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { teacherApi, teacherQueryKeys, errorMessage } from "@/lib/api";
import { formatDate } from "@/lib/format";
import { Card, EmptyState, ErrorState, LoadingScreen, PageHeader, SkeletonCard, StatusPill } from "@/components/ui";

export function TeacherPracticeDetailView() {
  const params = useParams<{ teacherPracticeId: string }>();
  const teacherPracticeId = params.teacherPracticeId;

  const practicesQuery = useQuery({ queryKey: teacherQueryKeys.practices, queryFn: teacherApi.practices });
  const studentsQuery = useQuery({
    queryKey: teacherQueryKeys.practiceStudents(teacherPracticeId),
    queryFn: () => teacherApi.practiceStudents(teacherPracticeId),
  });

  if (practicesQuery.isError) {
    return <ErrorState message={errorMessage(practicesQuery.error)} onRetry={() => void practicesQuery.refetch()} />;
  }
  if (practicesQuery.isPending || !practicesQuery.data) {
    return <LoadingScreen />;
  }

  const practice = practicesQuery.data.items.find((item) => item.teacherPracticeId === teacherPracticeId) ?? null;
  const students = studentsQuery.data ?? [];

  return (
    <>
      <Link
        href="/teacher/practices"
        className="inline-flex w-fit items-center gap-1.5 text-[13px] font-medium text-muted hover:text-primary"
      >
        <ArrowLeft size={15} /> К списку практик
      </Link>

      <PageHeader
        title={practice?.practiceName ?? "Практика"}
        subtitle={practice ? `${practice.moduleCode} · ${practice.moduleName}` : undefined}
        actions={practice ? <StatusPill label={practice.statusLabel} tone={practice.status === "completed" ? "success" : "info"} /> : undefined}
      />

      <Card>
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-[1fr_280px]">
          <div>
            <div className="flex items-start gap-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-xl bg-primary text-white">
                <BriefcaseBusiness size={24} />
              </div>
              <div className="min-w-0">
                <div className="text-[12px] text-muted">{practice?.practiceType}</div>
                <h2 className="mt-1 text-[20px] font-semibold text-ink">{practice?.practiceName}</h2>
                <p className="mt-1 text-[13px] text-muted">
                  {practice?.specialtyCode} · {practice?.specialtyName}
                </p>
              </div>
            </div>

            <div className="mt-6 grid grid-cols-1 gap-x-6 gap-y-4 sm:grid-cols-2">
              <Info icon={CalendarDays} label="Сроки практики" value={practice ? `${formatDate(practice.dateStart)} — ${formatDate(practice.dateEnd)}` : "—"} />
              <Info icon={Building2} label="Организация" value={practice?.organization ?? "—"} />
              <Info icon={GraduationCap} label="Руководитель" value={practice ? `${practice.moduleCode}` : "—"} />
            </div>
          </div>

          <div className="rounded-xl border border-line bg-[#FAFCFF] p-5">
            <div className="text-[12px] text-muted">Студентов</div>
            <div className="mt-2 text-[15px] font-semibold text-ink">{students.length}</div>
            <div className="mt-4 text-[12px] text-muted">Документов на проверке: {practice?.documentsAwaitingReview ?? 0}</div>
            <div className="mt-1 text-[12px] text-muted">Прогресс: {practice?.progressPercent ?? 0}%</div>
          </div>
        </div>
      </Card>

      <Card className="min-w-0">
        <div className="card-header">
          <div>
            <h2 className="section-title">Студенты практики</h2>
            <p className="section-subtitle">Список участников и их текущих статусов</p>
          </div>
        </div>
        {studentsQuery.isPending ? (
          <SkeletonCard lines={3} />
        ) : students.length === 0 ? (
          <EmptyState icon={BriefcaseBusiness} title="Студенты не найдены" />
        ) : (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Студент</th>
                  <th>Организация</th>
                  <th>Этап</th>
                  <th>Статус</th>
                  <th className="actions">Действие</th>
                </tr>
              </thead>
              <tbody>
                {students.map((student) => (
                  <tr key={student.participantId}>
                    <td>
                      <Link href={`/teacher/practices/${teacherPracticeId}/students/${student.participantId}`} className="font-medium hover:text-primary">
                        {student.studentName}
                      </Link>
                      <div className="mt-0.5 text-[12px] text-muted">{student.group}</div>
                    </td>
                    <td className="text-[13px]">{student.organization}</td>
                    <td className="text-[13px] text-muted">{student.stage ?? "—"}</td>
                    <td>
                      <StatusPill label={student.statusLabel} tone={student.status === "completed" ? "success" : "info"} />
                    </td>
                    <td className="actions">
                      <Link href={`/teacher/practices/${teacherPracticeId}/students/${student.participantId}`} className="btn btn-ghost btn-sm">
                        Карточка
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </>
  );
}

function Info({ icon: Icon, label, value }: { icon: typeof CalendarDays; label: string; value: string }) {
  return (
    <div className="flex items-start gap-3">
      <Icon size={17} className="mt-0.5 shrink-0 text-primary" />
      <div className="min-w-0">
        <div className="text-[12px] text-muted">{label}</div>
        <div className="mt-0.5 text-[13px] font-medium text-ink break-words">{value}</div>
      </div>
    </div>
  );
}
