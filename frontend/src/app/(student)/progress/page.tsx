"use client";

import { useQuery } from "@tanstack/react-query";
import {
  CheckCircle2,
  FileCheck2,
  GraduationCap,
  TrendingUp,
} from "lucide-react";
import Link from "next/link";
import { api, errorMessage, queryKeys } from "@/lib/api";
import { formatDate } from "@/lib/format";
import { participantTone } from "@/lib/statuses";
import {
  Card,
  EmptyState,
  ErrorState,
  PageHeader,
  SkeletonCard,
  StatusPill,
} from "@/components/ui";

export default function ProgressPage() {
  const query = useQuery({ queryKey: queryKeys.progress, queryFn: api.progress });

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
        <SkeletonCard lines={5} />
      </div>
    );
  }

  const { overall, internships } = query.data;

  return (
    <>
      <PageHeader
        title="Академический прогресс"
        subtitle="Прогресс по практикам, этапам и документам"
      />

      <div className="grid grid-cols-2 gap-4 xl:grid-cols-4">
        <Metric icon={TrendingUp} label="Общий прогресс" value={`${overall.progressPercent}%`} />
        <Metric
          icon={GraduationCap}
          label="Практики завершены"
          value={`${overall.internshipsCompleted}/${overall.internshipsTotal}`}
        />
        <Metric
          icon={CheckCircle2}
          label="Этапы завершены"
          value={`${overall.stagesCompleted}/${overall.stagesTotal}`}
          hint={overall.stagesProblem > 0 ? `Проблемных: ${overall.stagesProblem}` : undefined}
          hintTone={overall.stagesProblem > 0 ? "danger" : "muted"}
        />
        <Metric
          icon={FileCheck2}
          label="Документы приняты"
          value={`${overall.documentsAccepted}/${overall.documentsTotal}`}
          hint={overall.documentsOutstanding > 0 ? `Невыполнено: ${overall.documentsOutstanding}` : undefined}
          hintTone={overall.documentsOutstanding > 0 ? "warning" : "muted"}
        />
      </div>

      <Card>
        <div className="card-header">
          <div>
            <h2 className="section-title">Сводка</h2>
            <p className="section-subtitle">Фактические показатели по всем практикам</p>
          </div>
        </div>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
          <Stat label="Этапы в работе" value={overall.stagesInProgress} />
          <Stat label="Этапы с проблемами" value={overall.stagesProblem} tone={overall.stagesProblem > 0 ? "danger" : undefined} />
          <Stat label="Документы на проверке" value={overall.documentsSubmitted} />
          <Stat label="Документы возвращены" value={overall.documentsReturned} tone={overall.documentsReturned > 0 ? "danger" : undefined} />
          <Stat label="Документы приняты" value={overall.documentsAccepted} />
          <Stat label="Невыполненные требования" value={overall.documentsOutstanding} tone={overall.documentsOutstanding > 0 ? "warning" : undefined} />
          <Stat label="Часы выполнено" value={`${overall.completedHours}/${overall.plannedHours}`} />
          <Stat label="Общий прогресс" value={`${overall.progressPercent}%`} />
        </div>
      </Card>

      <Card>
        <div className="card-header">
          <div>
            <h2 className="section-title">Прогресс по практикам</h2>
            <p className="section-subtitle">Детализация по каждой практике</p>
          </div>
        </div>
        {internships.length === 0 ? (
          <EmptyState icon={GraduationCap} title="Нет данных по практикам" />
        ) : (
          <div className="flex flex-col gap-4">
            {internships.map((item) => (
              <Link
                key={item.participantId}
                href={`/internships/${item.participantId}`}
                className="block rounded-xl border border-line p-4 transition-colors hover:border-primary/40 hover:bg-[#FAFCFF]"
              >
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div className="min-w-0">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="text-[13px] font-semibold text-primary">{item.moduleCode}</span>
                      <StatusPill label={item.statusLabel} tone={participantTone(item.status)} />
                    </div>
                    <div className="mt-1 text-[15px] font-semibold text-ink">{item.practiceName}</div>
                    <div className="mt-0.5 text-[12px] text-muted">
                      {formatDate(item.dateStart)} — {formatDate(item.dateEnd)}
                    </div>
                  </div>
                  <div className="text-right">
                    <div className="text-[22px] font-bold text-primary">{item.progressPercent}%</div>
                    {item.grade && <div className="text-[12px] font-medium text-ink">Оценка: {item.grade}</div>}
                  </div>
                </div>

                <div className="progress-track mt-3">
                  <div className="progress-fill" style={{ width: `${Math.min(100, Math.max(0, item.progressPercent))}%` }} />
                </div>

                <div className="mt-3 grid grid-cols-2 gap-3 text-[12px] sm:grid-cols-4 xl:grid-cols-6">
                  <MiniStat label="Этапы" value={`${item.stagesCompleted}/${item.stagesTotal}`} />
                  <MiniStat label="В работе" value={item.stagesInProgress} />
                  <MiniStat label="Проблемы" value={item.stagesProblem} tone={item.stagesProblem > 0 ? "danger" : undefined} />
                  <MiniStat label="Док. приняты" value={`${item.documentsAccepted}/${item.documentsTotal}`} />
                  <MiniStat label="Требования" value={item.documentsOutstanding} tone={item.documentsOutstanding > 0 ? "warning" : undefined} />
                  <MiniStat label="Часы" value={`${item.completedHours}/${item.plannedHours}`} />
                </div>
              </Link>
            ))}
          </div>
        )}
      </Card>
    </>
  );
}

function Metric({
  icon: Icon,
  label,
  value,
  hint,
  hintTone = "muted",
}: {
  icon: typeof TrendingUp;
  label: string;
  value: string | number;
  hint?: string;
  hintTone?: "muted" | "danger" | "warning";
}) {
  const hintClass = hintTone === "danger" ? "text-danger" : hintTone === "warning" ? "text-warning" : "text-muted";
  return (
    <Card className="p-4">
      <div className="flex items-start gap-3">
        <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-primary-soft text-primary">
          <Icon size={20} />
        </div>
        <div className="min-w-0">
          <div className="text-[24px] font-bold leading-none text-ink">{value}</div>
          <div className="mt-1 text-[12px] text-muted">{label}</div>
          {hint && <div className={`mt-0.5 text-[11px] ${hintClass}`}>{hint}</div>}
        </div>
      </div>
    </Card>
  );
}

function Stat({ label, value, tone }: { label: string; value: string | number; tone?: "danger" | "warning" }) {
  const valueClass = tone === "danger" ? "text-danger" : tone === "warning" ? "text-warning" : "text-ink";
  return (
    <div className="rounded-lg border border-line bg-[#FAFCFF] p-3">
      <div className="text-[12px] text-muted">{label}</div>
      <div className={`mt-1 text-[18px] font-semibold ${valueClass}`}>{value}</div>
    </div>
  );
}

function MiniStat({ label, value, tone }: { label: string; value: string | number; tone?: "danger" | "warning" }) {
  const valueClass = tone === "danger" ? "text-danger" : tone === "warning" ? "text-warning" : "text-ink";
  return (
    <div>
      <div className="text-muted">{label}</div>
      <div className={`font-semibold ${valueClass}`}>{value}</div>
    </div>
  );
}
