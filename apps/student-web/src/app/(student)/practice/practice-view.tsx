"use client";

import { useQuery } from "@tanstack/react-query";
import { BriefcaseBusiness, Clock3 } from "lucide-react";
import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { useMemo, useState } from "react";
import { InternshipPanel } from "@/components/InternshipPanel";
import { Card, EmptyState, ErrorState, PageHeader, SkeletonCard, StatusPill } from "@/components/ui";
import { api, errorMessage, queryKeys } from "@/lib/api";
import { participantTone } from "@/lib/statuses";
import type { InternshipSummary } from "@/lib/types";

export function PracticeView() {
  const searchParams = useSearchParams();
  const query = useQuery({ queryKey: queryKeys.internships, queryFn: api.internships });

  const active = useMemo(() => {
    if (!query.data) return [] as InternshipSummary[];
    return [...query.data.modules.flatMap((module) => module.internships), ...query.data.ungrouped]
      .filter((item) => item.status !== "completed" && item.status !== "failed")
      .sort((a, b) => Number(b.status === "inProgress") - Number(a.status === "inProgress"));
  }, [query.data]);

  const initialParticipant = searchParams.get("participantId");
  const [selectedId, setSelectedId] = useState<string | null>(initialParticipant);
  const selected =
    active.find((item) => item.participantId === selectedId) ??
    active.find((item) => item.status === "inProgress") ??
    active[0];

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }
  if (query.isPending) {
    return (
      <div className="flex flex-col gap-5">
        <div className="skeleton h-9 w-64" />
        <SkeletonCard lines={5} />
        <SkeletonCard lines={5} />
      </div>
    );
  }

  return (
    <>
      <PageHeader
        title={selected ? `${selected.moduleCode} · ${selected.practiceCode}` : "Текущая практика"}
        subtitle={selected ? selected.practiceName : "Актуальная практика и документы"}
        actions={
          selected ? (
            <StatusPill label={selected.statusLabel} tone={participantTone(selected.status)} />
          ) : undefined
        }
      />

      {active.length === 0 ? (
        <Card>
          <EmptyState
            icon={BriefcaseBusiness}
            title="Нет текущей практики"
            description="Все практики завершены. История практик доступна в личном кабинете."
          />
        </Card>
      ) : (
        <>
          {active.length > 1 && (
            <div
              className="flex flex-wrap gap-1.5 rounded-xl border border-line bg-white/70 p-1.5"
              role="tablist"
              aria-label="Текущие практики"
            >
              {active.map((item) => (
                <button
                  key={item.participantId}
                  type="button"
                  role="tab"
                  aria-selected={selected?.participantId === item.participantId}
                  onClick={() => setSelectedId(item.participantId)}
                  className={`inline-flex items-center gap-2 rounded-lg px-3 py-1.5 text-[12px] font-semibold transition-colors ${
                    selected?.participantId === item.participantId
                      ? "bg-primary-soft text-primary"
                      : "text-muted hover:bg-neutral-soft hover:text-ink"
                  }`}
                >
                  <span
                    className={`h-2 w-2 rounded-full ${
                      item.status === "inProgress" ? "bg-info" : "bg-slate-300"
                    }`}
                    aria-hidden="true"
                  />
                  {item.practiceCode}
                </button>
              ))}
            </div>
          )}

          {selected && (
            <>
              <div className="flex flex-wrap items-center gap-3 text-[12px] text-muted">
                <span className="inline-flex items-center gap-1.5">
                  <Clock3 size={14} /> {selected.statusLabel}
                </span>
                <Link href="/internships" className="font-semibold text-primary hover:text-primary-hover">
                  Все практики и этапы
                </Link>
              </div>
              <InternshipPanel participantId={selected.participantId} />
            </>
          )}
        </>
      )}
    </>
  );
}