import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherPracticesView } from "./teacher-practices-view";

export default function TeacherPracticesPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherPracticesView />
    </Suspense>
  );
}
