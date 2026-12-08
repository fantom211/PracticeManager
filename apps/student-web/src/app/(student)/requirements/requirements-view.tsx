"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowRight, CheckCircle2, CircleAlert, FileText } from "lucide-react";
import Link from "next/link";
import { api, errorMessage, queryKeys } from "@/lib/api";
import { documentTone, printTone } from "@/lib/statuses";
import { Card, EmptyState, ErrorState, PageHeader, SkeletonTable, StatusPill } from "@/components/ui";

export function RequirementsView() {
  const query = useQuery({ queryKey: queryKeys.outstanding, queryFn: api.outstanding });

  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }
  if (query.isPending || !query.data) {
    return (
      <div className="flex flex-col gap-5">
        <div className="skeleton h-9 w-64" />
        <SkeletonTable rows={5} />
      </div>
    );
  }

  const items = query.data.items;

  return (
    <>
      <PageHeader
        title="Невыполненные требования"
        subtitle="Документы и действия, которые нужно выполнить по практикам"
      />

      <Card className="p-0">
        {items.length === 0 ? (
          <EmptyState
            icon={CheckCircle2}
            title="Все требования выполнены"
            description="Сейчас нет документов или действий, требующих вашего внимания."
          />
        ) : (
          <div className="table-wrap rounded-none border-0">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Требование</th>
                  <th>Практика</th>
                  <th>Этап</th>
                  <th>Электронный статус</th>
                  <th>Печать / оригинал</th>
                  <th className="actions">Действие</th>
                </tr>
              </thead>
              <tbody>
                {items.map((item, idx) => (
                  <tr key={`${item.participantId}-${item.documentId ?? item.typeCode}-${idx}`}>
                    <td>
                      <div className="flex items-start gap-2">
                        <CircleAlert size={16} className="mt-0.5 shrink-0 text-warning" />
                        <div className="min-w-0">
                          <div className="font-medium text-ink">{item.documentName}</div>
                          <div className="text-[12px] text-muted">{item.reason}</div>
                        </div>
                      </div>
                    </td>
                    <td>
                      <div className="text-[13px] font-medium text-ink">{item.moduleCode}</div>
                      <div className="text-[12px] text-muted">{item.practiceName}</div>
                    </td>
                    <td className="text-[13px] text-muted">{item.stageName ?? "—"}</td>
                    <td>
                      <StatusPill
                        label={item.electronicStatusLabel}
                        tone={documentTone(item.electronicStatus)}
                      />
                    </td>
                    <td>
                      <StatusPill label={item.printStatusLabel} tone={printTone(item.printStatus)} />
                    </td>
                    <td className="actions">
                      {item.documentId ? (
                        <Link
                          href={`/documents/${item.documentId}?participantId=${item.participantId}`}
                          className="btn btn-ghost btn-sm"
                        >
                          <FileText size={15} /> Открыть
                        </Link>
                      ) : (
                        <Link
                          href={`/internships/${item.participantId}`}
                          className="btn btn-ghost btn-sm"
                        >
                          К практике <ArrowRight size={14} />
                        </Link>
                      )}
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
