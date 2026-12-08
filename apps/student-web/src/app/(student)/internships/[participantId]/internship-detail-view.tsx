"use client";

import { useQuery } from "@tanstack/react-query";
import {
  ArrowLeft,
  Award,
  BookOpen,
  BriefcaseBusiness,
  Building2,
  CalendarDays,
  Clock3,
  FileText,
  GraduationCap,
  Mail,
  MapPin,
  Phone,
  User,
} from "lucide-react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { api, errorMessage, queryKeys } from "@/lib/api";
import { formatDate, formatDateTime } from "@/lib/format";
import { documentTone, participantTone, printTone, stageTone } from "@/lib/statuses";
import type { InternshipStageDto, StageDocumentDto } from "@/lib/types";
import {
  Card,
  EmptyState,
  ErrorState,
  LoadingScreen,
  PageHeader,
  StatusPill,
} from "@/components/ui";

export function InternshipDetailView() {
  const params = useParams<{ participantId: string }>();
  const participantId = params.participantId;
  const query = useQuery({
    queryKey: queryKeys.internshipDetail(participantId),
    queryFn: () => api.internshipDetail(participantId),
  });

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }
  if (query.isPending || !query.data) return <LoadingScreen />;

  const d = query.data;

  return (
    <>
      <Link
        href="/internships"
        className="inline-flex w-fit items-center gap-1.5 text-[13px] font-medium text-muted hover:text-primary"
      >
        <ArrowLeft size={15} /> К списку практик
      </Link>

      <PageHeader
        title={d.practiceName}
        subtitle={`${d.moduleCode} · ${d.moduleName}`}
        actions={<StatusPill label={d.statusLabel} tone={participantTone(d.status)} />}
      />

      <Card>
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-[1fr_280px]">
          <div>
            <div className="flex items-start gap-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-xl bg-primary text-white">
                <BriefcaseBusiness size={24} />
              </div>
              <div className="min-w-0">
                <div className="text-[12px] text-muted">{d.practiceType}</div>
                <h2 className="mt-1 text-[20px] font-semibold text-ink">{d.practiceName}</h2>
                <p className="mt-1 text-[13px] text-muted">
                  {d.specialtyCode} · {d.specialtyName}
                </p>
              </div>
            </div>

            <div className="mt-6 grid grid-cols-1 gap-x-6 gap-y-4 sm:grid-cols-2">
              <Info icon={CalendarDays} label="Сроки практики" value={`${formatDate(d.dateStart)} — ${formatDate(d.dateEnd)}`} />
              <Info icon={Building2} label="Организация" value={d.organization.name} />
              <Info icon={MapPin} label="Адрес" value={d.organization.address || "—"} />
              <Info icon={Phone} label="Телефон организации" value={d.organization.phone || "—"} />
              <Info icon={Mail} label="Email организации" value={d.organization.email || "—"} />
              <Info icon={User} label="Контактное лицо" value={d.organization.contactPerson || "—"} />
              <Info icon={GraduationCap} label="Руководитель от колледжа" value={formatSupervisor(d.collegeSupervisor.fullName, d.collegeSupervisor.position)} />
              <Info icon={User} label="Руководитель от организации" value={formatSupervisor(d.organizationSupervisor.fullName, d.organizationSupervisor.position)} />
            </div>
          </div>

          <div className="rounded-xl border border-line bg-[#FAFCFF] p-5">
            <div className="text-[12px] text-muted">Текущий период учебного плана</div>
            <div className="mt-2 text-[15px] font-semibold text-ink">
              {d.currentStage?.name ?? "—"}
            </div>
            <dl className="mt-4 space-y-2 text-[12px]">
              <div className="flex justify-between"><dt className="text-muted">Этапы</dt><dd className="font-medium text-ink">{d.stagesCompleted}/{d.stagesTotal}</dd></div>
              <div className="flex justify-between"><dt className="text-muted">Часы</dt><dd className="font-medium text-ink">{d.completedHours}/{d.plannedHours}</dd></div>
              <div className="flex justify-between"><dt className="text-muted">Документы приняты</dt><dd className="font-medium text-ink">{d.documentsAccepted}/{d.documentsTotal}</dd></div>
              <div className="flex justify-between"><dt className="text-muted">Невыполненные требования</dt><dd className={`font-medium ${d.documentsOutstanding > 0 ? "text-warning" : "text-ink"}`}>{d.documentsOutstanding}</dd></div>
            </dl>
          </div>
        </div>
      </Card>

      <div className="grid grid-cols-1 gap-5 xl:grid-cols-[minmax(0,1fr)_320px]">
        <Card className="min-w-0">
          <div className="card-header">
            <div>
              <h2 className="section-title">Учебный план</h2>
              <p className="section-subtitle">Периоды практики по курсам и семестрам, часы и документы</p>
            </div>
          </div>
          <div className="flex flex-col gap-4">
            {d.stages.map((stage) => (
              <StageCard key={stage.id} stage={stage} participantId={d.participantId} />
            ))}
          </div>
        </Card>

        <div className="flex flex-col gap-5">
          <Card>
            <div className="card-header">
              <h2 className="section-title">Оценка</h2>
            </div>
            {d.assessment ? (
              <div className="flex items-start gap-4">
                <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-success-soft text-success">
                  <Award size={22} />
                </div>
                <div>
                  <div className="text-[24px] font-bold text-ink">{d.assessment.grade ?? "—"}</div>
                  <div className="text-[13px] font-medium text-ink">{d.assessment.resultLabel}</div>
                  {d.assessment.date && <div className="text-[12px] text-muted">{formatDateTime(d.assessment.date)}</div>}
                  {d.assessment.comment && <p className="mt-2 rounded-lg bg-neutral-soft p-2 text-[12px] text-muted">{d.assessment.comment}</p>}
                </div>
              </div>
            ) : (
              <EmptyState icon={Award} title="Оценка ещё не выставлена" />
            )}
          </Card>

          <Card>
            <div className="card-header">
              <h2 className="section-title">Задание</h2>
              {d.assignment && (
                <Link href="/assignments" className="text-[13px] font-semibold text-primary hover:text-primary-hover">
                  К заданиям
                </Link>
              )}
            </div>
            {d.assignment ? (
              <div className="flex flex-col gap-3">
                <div>
                  <div className="text-[14px] font-semibold text-ink">{d.assignment.title}</div>
                  <div className="text-[12px] text-muted">Версия шаблона: v{d.assignment.templateVersion}</div>
                </div>
                <div className="text-[13px] text-muted whitespace-pre-line">{d.assignment.instructorContent || "—"}</div>
                <div>
                  <div className="text-[12px] font-medium text-muted">Требования</div>
                  <div className="text-[13px] text-ink whitespace-pre-line">{d.assignment.requirements || "—"}</div>
                </div>
                <div className="text-[12px] text-muted">
                  Отчёт студента: {d.assignment.reportSubmittedAt ? `отправлен ${formatDateTime(d.assignment.reportSubmittedAt)}` : d.assignment.reportUpdatedAt ? `черновик от ${formatDateTime(d.assignment.reportUpdatedAt)}` : "не заполнен"}
                </div>
              </div>
            ) : (
              <EmptyState icon={BookOpen} title="Задание не назначено" />
            )}
          </Card>
        </div>
      </div>

      {d.otherDocuments.length > 0 && (
        <Card>
          <div className="card-header">
            <div>
              <h2 className="section-title">Прочие документы</h2>
              <p className="section-subtitle">Документы, не привязанные к конкретному этапу</p>
            </div>
          </div>
          <DocumentsTable documents={d.otherDocuments} participantId={d.participantId} />
        </Card>
      )}
    </>
  );
}

function StageCard({ stage, participantId }: { stage: InternshipStageDto; participantId: string }) {
  const tone = stage.hasProblems || stage.isOverdue ? "danger" : stageTone(stage.status);
  const period =
    stage.course > 0 && stage.semester > 0
      ? `${stage.course} курс · ${stage.semester} семестр`
      : null;
  return (
    <div className="rounded-xl border border-line p-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-[12px] font-semibold uppercase tracking-wide text-primary">
              Учебный план
            </span>
            <StatusPill label={stage.statusLabel} tone={tone} />
            {stage.isOverdue && <StatusPill label="Просрочен" tone="danger" dot={false} />}
          </div>
          <h3 className="mt-1 text-[15px] font-semibold text-ink">
            {period ?? stage.name}
          </h3>
          {period && stage.name !== period && (
            <p className="mt-1 text-[13px] text-muted">{stage.name}</p>
          )}
          {stage.description && !stage.description.startsWith("Период учебного плана") && (
            <p className="mt-1 text-[13px] text-muted">{stage.description}</p>
          )}
        </div>
        <div className="text-right text-[12px] text-muted">
          <div>
            <Clock3 size={13} className="mr-1 inline" />
            {stage.completedHours}/{stage.plannedHours} ч.
          </div>
          <div className="mt-1">
            {stage.plannedStart || stage.plannedEnd
              ? `${formatDate(stage.plannedStart)} — ${formatDate(stage.plannedEnd)}`
              : "Сроки не заданы"}
          </div>
        </div>
      </div>

      {stage.documents.length > 0 ? (
        <div className="mt-4">
          <DocumentsTable documents={stage.documents} participantId={participantId} compact />
        </div>
      ) : (
        <div className="mt-4 rounded-lg bg-neutral-soft px-3 py-2 text-[12px] text-muted">
          Документы для этого этапа не назначены.
        </div>
      )}
    </div>
  );
}

function DocumentsTable({
  documents,
  participantId,
  compact = false,
}: {
  documents: StageDocumentDto[];
  participantId: string;
  compact?: boolean;
}) {
  return (
    <div className="table-wrap">
      <table className="data-table">
        <thead>
          <tr>
            <th>Документ</th>
            <th>Электронный статус</th>
            <th>Печать / оригинал</th>
            {!compact && <th>Срок сдачи</th>}
            <th className="actions">Действие</th>
          </tr>
        </thead>
        <tbody>
          {documents.map((doc) => (
            <tr key={doc.id}>
              <td>
                <Link href={`/documents/${doc.id}?participantId=${participantId}`} className="flex items-center gap-2 font-medium hover:text-primary">
                  <FileText size={15} className="shrink-0 text-muted" />
                  <span className="min-w-0">
                    <span className="block">{doc.name}</span>
                    <span className="block text-[12px] font-normal text-muted">
                      {doc.typeName}{doc.isRequired ? " · обязательный" : ""}
                    </span>
                  </span>
                </Link>
              </td>
              <td><StatusPill label={doc.electronicStatusLabel} tone={documentTone(doc.electronicStatus)} /></td>
              <td><StatusPill label={doc.printStatusLabel} tone={printTone(doc.printStatus)} /></td>
              {!compact && <td className="whitespace-nowrap text-[13px] text-muted">{doc.dueDate ? formatDate(doc.dueDate) : "—"}</td>}
              <td className="actions">
                <Link href={`/documents/${doc.id}?participantId=${participantId}`} className="btn btn-ghost btn-sm">
                  Открыть
                </Link>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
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

function formatSupervisor(name: string, position: string | null) {
  return position ? `${name}, ${position}` : name;
}
