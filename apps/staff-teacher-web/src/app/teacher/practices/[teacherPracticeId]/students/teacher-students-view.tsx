"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowRight, BriefcaseBusiness } from "lucide-react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { teacherApi, teacherQueryKeys, errorMessage } from "@/lib/api";
import { Card, EmptyState, ErrorState, PageHeader, SkeletonCard, StatusPill } from "@/components/ui";

export function TeacherStudentsView() {
  const params = useParams<{ teacherPracticeId: string }>();
  const teacherPracticeId = params.teacherPracticeId;

  const query = useQuery({
    queryKey: teacherQueryKeys.practiceStudents(teacherPracticeId),
    queryFn: () => teacherApi.practiceStudents(teacherPracticeId),
  });

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }
  if (query.isPending) {
    return (
      <div className="flex flex-col gap-5">
        <div className="skeleton h-9 w-64" />
        <SkeletonCard lines={3} />
      </div>
    );
  }

  const students = query.data ?? [];

  return (
    <>
      <PageHeader
        title="Студенты практики"
        subtitle={`Список студентов, закреплённых на практику ${teacherPracticeId}`}
        actions={
          <Link href={`/teacher/practices/${teacherPracticeId}`} className="btn btn-secondary">
            К практике
          </Link>
        }
      />

      <Card className="p-0">
        {students.length === 0 ? (
          <EmptyState icon={BriefcaseBusiness} title="Студенты не найдены" />
        ) : (
          <div className="table-wrap rounded-none border-x-0 border-b-0">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Студент</th>
                  <th>Группа</th>
                  <th>Организация</th>
                  <th>Этап</th>
                  <th>Статус</th>
                  <th>Прогресс</th>
                  <th className="actions">Действие</th>
                </tr>
              </thead>
              <tbody>
                {students.map((student) => (
                  <tr key={student.participantId}>
                    <td>
                      <Link
                        href={`/teacher/practices/${teacherPracticeId}/students/${student.participantId}`}
                        className="font-medium hover:text-primary"
                      >
                        {student.studentName}
                      </Link>
                      <div className="mt-0.5 text-[12px] text-muted">{student.group}</div>
                    </td>
                    <td className="text-[13px]">{student.organization}</td>
                    <td className="text-[13px] text-muted">{student.stage ?? "—"}</td>
                    <td>
                      <StatusPill label={student.statusLabel} tone={student.status === "completed" ? "success" : "info"} />
                    </td>
                    <td className="text-[13px] text-muted">{student.progressPercent}%</td>
                    <td className="text-[13px] text-muted">{student.documents.total} (принято: {student.documents.accepted})</td>
                    <td className="actions">
                      <Link
                        href={`/teacher/practices/${teacherPracticeId}/students/${student.participantId}`}
                        className="btn btn-ghost btn-sm"
                      >
                        Карточка <ArrowRight size={14} />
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
