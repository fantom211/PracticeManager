import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherStudentDetailView } from "./teacher-student-detail-view";

export default function TeacherStudentDetailPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherStudentDetailView />
    </Suspense>
  );
}
