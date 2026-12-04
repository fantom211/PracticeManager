import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherNotificationsView } from "./teacher-notifications-view";

export default function TeacherNotificationsPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherNotificationsView />
    </Suspense>
  );
}
