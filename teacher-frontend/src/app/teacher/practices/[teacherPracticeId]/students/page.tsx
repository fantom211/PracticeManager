import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherStudentsView } from "./teacher-students-view";

export default function TeacherStudentsPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherStudentsView />
    </Suspense>
  );
}
