"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Download, FileText, MessageSquarePlus } from "lucide-react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { useState } from "react";
import { DocumentPreview } from "@/components/DocumentPreview";
import { TeacherCommentList } from "@/components/TeacherCommentList";
import { Modal } from "@/components/Modal";
import { useToast } from "@/components/ToastProvider";
import { Button, Card, EmptyState, ErrorState, LoadingScreen, StatusPill } from "@/components/ui";
import { teacherApi, teacherQueryKeys, errorMessage } from "@/lib/api";
import { formatBytes, formatDateTime } from "@/lib/format";
import { documentTone, sourceTone } from "@/lib/statuses";
import type { TeacherCommentDto } from "@/lib/types";

const dotColor: Record<string, string> = {
  neutral: "#94A3B8",
  success: "#16A34A",
  warning: "#EA580C",
  danger: "#DC2626",
  info: "#2563EB",
  purple: "#7C3AED",
};

export function TeacherDocumentDetailView() {
  const params = useParams<{ id: string }>();
  const documentId = params.id;
  const queryClient = useQueryClient();
  const { notify } = useToast();
  const [commentDraft, setCommentDraft] = useState("");
  const [commentKind, setCommentKind] = useState<TeacherCommentDto["kind"]>("clarification");
  const [returnOpen, setReturnOpen] = useState(false);
  const [returnComment, setReturnComment] = useState("");

  const documentQuery = useQuery({
    queryKey: teacherQueryKeys.document(documentId),
    queryFn: () => teacherApi.document(documentId),
  });

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: teacherQueryKeys.document(documentId) });
    void queryClient.invalidateQueries({ queryKey: teacherQueryKeys.dashboard });
    void queryClient.invalidateQueries({ queryKey: teacherQueryKeys.notifications });
  };

  const acceptMutation = useMutation({
    mutationFn: (comment: string) => teacherApi.acceptDocument(documentId, comment.trim() || null),
    onSuccess: () => {
      invalidate();
      setReturnOpen(false);
      notify("Документ принят студентом по результатам проверки.");
    },
    onError: (error: unknown) => notify(errorMessage(error), "error"),
  });

  const returnMutation = useMutation({
    mutationFn: (comment: string) => teacherApi.returnDocument(documentId, comment.trim()),
    onSuccess: () => {
      invalidate();
      setReturnOpen(false);
      notify("Документ возвращён студенту на доработку.");
    },
    onError: (error: unknown) => notify(errorMessage(error), "error"),
  });

  const addCommentMutation = useMutation({
    mutationFn: (input: {
      kind: TeacherCommentDto["kind"];
      summary: string;
      fullText?: string;
      versionNumber?: number;
    }) => teacherApi.addComment(documentId, input),
    onSuccess: () => {
      setCommentDraft("");
      invalidate();
      notify("Комментарий преподавателя сохранён.");
    },
    onError: (error: unknown) => notify(errorMessage(error), "error"),
  });

  if (documentQuery.isError) {
    return <ErrorState message={errorMessage(documentQuery.error)} onRetry={() => void documentQuery.refetch()} />;
  }

  const currentDocument = documentQuery.data;

  if (documentQuery.isPending || !currentDocument) {
    return <LoadingScreen />;
  }

  const document = currentDocument;
  const isReturned = document.status === "returned";
  const currentVersionNumber =
    document.versions.length > 0 ? document.versions[document.versions.length - 1].versionNumber : null;

  const backHref = "/teacher/documents";

  return (
    <>
      <Link href={backHref} className="inline-flex w-fit items-center gap-1.5 text-[13px] font-medium text-muted hover:text-primary">
        <ArrowLeft size={15} /> К списку документов
      </Link>

      <Card>
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div className="flex min-w-0 items-start gap-4">
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-xl bg-primary-soft text-primary">
              <FileText size={24} aria-hidden="true" />
            </div>
            <div className="min-w-0">
              <h1 className="page-title">{document.typeName}</h1>
              <p className="page-subtitle">
                {document.studentName} · {document.practiceName} · {document.moduleCode}
              </p>
              <div className="mt-3 flex flex-wrap items-center gap-2">
                <StatusPill label={document.statusLabel} tone={documentTone(document.status)} />
                {document.printStatusLabel && (
                  <StatusPill label={`Печать: ${document.printStatusLabel}`} tone="neutral" dot={false} />
                )}
                {document.isRequired && <StatusPill label="Обязательный" tone="warning" dot={false} />}
                {currentVersionNumber && (
                  <span className="text-[12px] text-muted">Текущая версия: v{currentVersionNumber}</span>
                )}
              </div>
              {document.stageName && <p className="mt-2 text-[12px] text-muted">Этап: {document.stageName}</p>}
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {document.downloadUrl && (
              <a href={document.downloadUrl} download className="btn btn-secondary">
                <Download size={16} /> Скачать
              </a>
            )}
            {document.canReturn && (
              <Button
                variant="danger"
                disabled={returnMutation.isPending}
                onClick={() => {
                  setReturnComment("");
                  setReturnOpen(true);
                }}
              >
                Вернуть
              </Button>
            )}
            {document.canAccept && (
              <Button
                variant="primary"
                disabled={acceptMutation.isPending}
                onClick={() => {
                  setCommentDraft("");
                  acceptMutation.mutate("");
                }}
              >
                Принять
              </Button>
            )}
          </div>
        </div>

        <div className="mt-5 grid min-h-0 grid-cols-1 items-start gap-5 xl:grid-cols-[220px_minmax(0,1fr)_300px]">
          <Card className="min-w-0 p-4">
            <h2 className="mb-3 text-[13px] font-semibold text-muted">Документы практики</h2>
            <p className="text-[13px] text-muted">Сопутствующие документы студента по практике.</p>
          </Card>

          <div className="min-w-0">
            <DocumentPreview
              previewUrl={document.previewUrl}
              downloadUrl={document.downloadUrl}
              fileName={document.versions[0]?.fileName ?? null}
              version={currentVersionNumber}
            />
          </div>

          <div className="flex min-w-0 flex-col gap-5">
            <Card className="p-5">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <h2 className="section-title text-[16px]">Комментарии преподавателя</h2>
                {document.canComment && (
                  <span className="flex items-center gap-2">
                    <select
                      className="input max-w-[160px]"
                      value={commentKind}
                      aria-label="Тип комментария"
                      onChange={(event) => setCommentKind(event.target.value as TeacherCommentDto["kind"])}
                    >
                      <option value="clarification">Замечание</option>
                      <option value="acceptance">Принятие</option>
                      <option value="return">Возврат</option>
                    </select>
                    <input
                      className="input max-w-[280px]"
                      value={commentDraft}
                      onChange={(event) => setCommentDraft(event.target.value)}
                      placeholder="Замечание или комментарий"
                      aria-label="Комментарий преподавателя"
                    />
                    <Button
                      variant="secondary"
                      size="sm"
                      icon={MessageSquarePlus}
                      disabled={addCommentMutation.isPending || !commentDraft.trim()}
                      onClick={() =>
                        addCommentMutation.mutate({
                          kind: commentKind,
                          summary: commentDraft.trim(),
                          fullText: commentDraft.trim(),
                          versionNumber: currentVersionNumber ?? undefined,
                        })
                      }
                    >
                      Отправить
                    </Button>
                  </span>
                )}
              </div>
              <div className="mt-3">
                <TeacherCommentList
                  comments={document.comments ?? []}
                  documentName={document.typeName}
                  documentVersion={currentVersionNumber}
                  isReturned={isReturned}
                  legacyComment={document.teacherComment}
                  legacyCreatedAt={document.updatedAt}
                />
              </div>
              {document.updatedAt && (
                <p className="mt-4 text-[12px] text-muted">Обновлён: {formatDateTime(document.updatedAt)}</p>
              )}
            </Card>

            <Card className="p-5">
              <h2 className="section-title text-[16px]">История версий</h2>
              {document.versions.length === 0 ? (
                <div className="mt-4">
                  <EmptyState icon={FileText} title="Версий пока нет" />
                </div>
              ) : (
                <ol className="mt-4 flex flex-col gap-4">
                  {document.versions.map((version) => (
                    <VersionItem key={version.id} version={version} />
                  ))}
                </ol>
              )}
            </Card>
          </div>
        </div>
      </Card>

      <Modal
        open={returnOpen}
        onClose={() => setReturnOpen(false)}
        title="Возврат документа студенту"
        footer={
          <div className="flex items-center gap-2">
            <Button variant="secondary" onClick={() => setReturnOpen(false)}>
              Отмена
            </Button>
            <Button
              variant="danger"
              disabled={returnMutation.isPending || !returnComment.trim()}
              onClick={() => returnMutation.mutate(returnComment)}
            >
              Вернуть
            </Button>
          </div>
        }
      >
        <div className="flex flex-col gap-3">
          <p className="text-[13px] text-muted">
            Документ вернётся студенту с обязательной доработкой. Опишите замечания.
          </p>
          <textarea
            className="input min-h-28"
            value={returnComment}
            onChange={(event) => setReturnComment(event.target.value)}
            placeholder="Замечания к документу..."
            aria-label="Замечания к документу"
          />
        </div>
      </Modal>
    </>
  );
}

function VersionItem({ version }: { version: import("@/lib/types").DocumentVersion }) {
  return (
    <li className="relative border-l-2 border-line pl-4">
      <span
        className="absolute -left-[5px] top-1.5 h-2 w-2 rounded-full"
        style={{ backgroundColor: dotColor[sourceTone(version.source)] ?? dotColor.neutral }}
        aria-hidden="true"
      />
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-[13px] font-semibold text-ink">v{version.versionNumber}</span>
        <StatusPill label={version.sourceLabel} tone={sourceTone(version.source)} dot={false} />
      </div>
      <div className="mt-1 text-[12px] text-muted">
        Студент · {formatDateTime(version.createdAt)} · {formatBytes(version.sizeBytes)}
      </div>
      <div className="mt-1 truncate text-[12px] text-muted" title={version.fileName}>
        {version.fileName}
      </div>
      {version.teacherComment && <div className="mt-2 text-[12px] text-danger">Комментарий: {version.teacherComment}</div>}
      {version.downloadUrl && (
        <a href={version.downloadUrl} download className="mt-2 inline-flex items-center gap-1 text-[12px] font-semibold text-primary hover:text-primary-hover">
          <Download size={13} /> Скачать версию
        </a>
      )}
    </li>
  );
}
