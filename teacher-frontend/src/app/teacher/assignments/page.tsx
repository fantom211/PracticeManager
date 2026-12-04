import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherAssignmentsView } from "./teacher-assignments-view";

export default function TeacherAssignmentsPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherAssignmentsView />
    </Suspense>
  );
}
