import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherDocumentsView } from "./teacher-documents-view";

export default function TeacherDocumentsPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherDocumentsView />
    </Suspense>
  );
}
