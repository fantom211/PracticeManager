import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherPracticeDetailView } from "./teacher-practice-detail-view";

export default function TeacherPracticeDetailPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherPracticeDetailView />
    </Suspense>
  );
}
