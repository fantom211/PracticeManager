"use client";

import { useQuery } from "@tanstack/react-query";
import { BriefcaseBusiness, CheckCircle2, Clock3 } from "lucide-react";
import { useSearchParams } from "next/navigation";
import { useMemo, useState } from "react";
import { InternshipPanel } from "@/components/InternshipPanel";
import { Card, EmptyState, ErrorState, PageHeader, SkeletonCard, StatusPill } from "@/components/ui";
import { api, errorMessage, queryKeys } from "@/lib/api";
import { participantTone } from "@/lib/statuses";
import type { InternshipModuleGroup, InternshipSummary } from "@/lib/types";

type Group = InternshipModuleGroup | {
  moduleId: null;
  code: "other";
  name: "Без модуля";
  order: number;
  completed: boolean;
  stagesTotal: number;
  stagesCompleted: number;
  internships: InternshipSummary[];
};

function kindRank(kind: string) {
  return kind === "УП" ? 0 : 1;
}

export function InternshipsView() {
  const searchParams = useSearchParams();
  const query = useQuery({ queryKey: queryKeys.internships, queryFn: api.internships });

  const groups = useMemo<Group[]>(() => {
    if (!query.data) return [];
    const base: Group[] = [...query.data.modules];
    if (query.data.ungrouped.length > 0) {
      base.push({
        moduleId: null,
        code: "other",
        name: "Без модуля",
        order: 9999,
        completed: false,
        stagesTotal: query.data.ungrouped.length,
        stagesCompleted: query.data.ungrouped.filter((i) => i.status === "completed").length,
        internships: query.data.ungrouped,
      });
    }
    return base;
  }, [query.data]);

  const initialParticipant = searchParams.get("participantId");
  const [selectedId, setSelectedId] = useState<string | null>(initialParticipant);
  const [activeModule, setActiveModule] = useState<string | null>(null);

  const selectedGroup =
    groups.find((group) => group.internships.some((item) => item.participantId === selectedId)) ??
    groups.find((group) => group.code === activeModule) ??
    groups[0];

  const stages = useMemo(() => {
    if (!selectedGroup) return [];
    return [...selectedGroup.internships].sort(
      (a, b) => kindRank(a.practiceKind) - kindRank(b.practiceKind) || a.practiceIndex - b.practiceIndex,
    );
  }, [selectedGroup]);

  const selectedStage =
    stages.find((item) => item.participantId === selectedId) ??
    stages.find((item) => item.status === "inProgress") ??
    stages[0];

  const chooseModule = (group: Group) => {
    setActiveModule(group.code);
    const next =
      group.internships.find((item) => item.status === "inProgress") ?? group.internships[0];
    setSelectedId(next?.participantId ?? null);
  };

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }
  if (query.isPending) {
    return (
      <div className="flex flex-col gap-5">
        <div className="skeleton h-9 w-64" />
        <div className="skeleton h-10 w-full max-w-xl" />
        <SkeletonCard lines={4} />
        <SkeletonCard lines={5} />
      </div>
    );
  }

  return (
    <>
      <PageHeader
        title="Мои практики"
        subtitle="Выберите этап практики — информация и документы появятся ниже"
      />

      {groups.length === 0 ? (
        <Card>
          <EmptyState
            icon={BriefcaseBusiness}
            title="Практики не найдены"
            description="Когда вам назначат практики, они появятся здесь."
          />
        </Card>
      ) : (
        <>
          <div className="flex flex-col gap-3">
            <div className="flex flex-wrap items-center gap-2" role="tablist" aria-label="Профессиональные модули">
              {groups.map((group) => (
                <button
                  key={group.code}
                  type="button"
                  role="tab"
                  aria-selected={selectedGroup?.code === group.code}
                  onClick={() => chooseModule(group)}
                  className={`inline-flex items-center gap-2 rounded-full px-3.5 py-1.5 text-[13px] font-medium transition-colors ${
                    selectedGroup?.code === group.code
                      ? "bg-primary text-white"
                      : "bg-neutral-soft text-muted hover:bg-line hover:text-ink"
                  }`}
                >
                  {group.code === "other" ? group.name : group.code}
                  <span className="opacity-75">{group.internships.length}</span>
                  {group.completed && group.internships.length > 0 && (
                    <CheckCircle2 size={14} aria-label="Модуль завершён" />
                  )}
                </button>
              ))}
            </div>

            {selectedGroup && (
              <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-line bg-white/70 px-3 py-2">
                <div className="flex flex-wrap gap-1.5" role="tablist" aria-label="Этапы практики">
                  {stages.map((stage) => {
                    const active = selectedStage?.participantId === stage.participantId;
                    return (
                      <button
                        key={stage.participantId}
                        type="button"
                        role="tab"
                        aria-selected={active}
                        onClick={() => setSelectedId(stage.participantId)}
                        className={`inline-flex items-center gap-2 rounded-lg px-3 py-1.5 text-[12px] font-semibold transition-colors ${
                          active
                            ? "bg-primary-soft text-primary"
                            : "text-muted hover:bg-neutral-soft hover:text-ink"
                        }`}
                      >
                        <StageDot status={stage.status} />
                        {stage.practiceCode}
                      </button>
                    );
                  })}
                </div>
                <div className="flex items-center gap-2 text-[12px] text-muted">
                  {selectedGroup.completed ? (
                    <StatusPill label="Модуль завершён" tone="success" />
                  ) : (
                    <span className="inline-flex items-center gap-1.5">
                      <Clock3 size={14} />
                      Этапов выполнено: {selectedGroup.stagesCompleted}/{selectedGroup.stagesTotal}
                    </span>
                  )}
                </div>
              </div>
            )}
          </div>

          {selectedStage ? (
            <div className="flex flex-col gap-3">
              <div className="flex flex-wrap items-center gap-2 text-[12px] text-muted">
                <span className="font-semibold text-ink">
                  {selectedGroup?.code} · {selectedStage.practiceCode}
                </span>
                <StatusPill label={selectedStage.statusLabel} tone={participantTone(selectedStage.status)} />
                <span>{selectedStage.practiceName}</span>
              </div>
              <InternshipPanel participantId={selectedStage.participantId} />
            </div>
          ) : (
            <Card>
              <EmptyState icon={BriefcaseBusiness} title="В этом модуле пока нет практик" />
            </Card>
          )}
        </>
      )}
    </>
  );
}

function StageDot({ status }: { status: string }) {
  const color =
    status === "completed"
      ? "bg-success"
      : status === "inProgress"
        ? "bg-info"
        : status === "failed"
          ? "bg-danger"
          : "bg-slate-300";
  return <span className={`h-2 w-2 rounded-full ${color}`} aria-hidden="true" />;
}