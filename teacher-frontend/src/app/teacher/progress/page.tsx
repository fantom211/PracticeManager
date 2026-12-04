import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherProgressView } from "./teacher-progress-view";

export default function TeacherProgressPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherProgressView />
    </Suspense>
  );
}
