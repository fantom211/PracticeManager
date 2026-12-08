import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { TeacherProfileView } from "./teacher-profile-view";

export default function TeacherProfilePage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <TeacherProfileView />
    </Suspense>
  );
}
