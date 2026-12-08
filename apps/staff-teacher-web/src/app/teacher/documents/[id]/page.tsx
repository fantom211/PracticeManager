import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherDocumentDetailView } from "./teacher-document-detail-view";

export default function TeacherDocumentDetailPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherDocumentDetailView />
    </Suspense>
  );
}
