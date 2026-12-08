import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherDashboardView } from "./teacher-dashboard-view";

export default function TeacherDashboardPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherDashboardView />
    </Suspense>
  );
}
