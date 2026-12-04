import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { AssignmentsView } from "./assignments-view";

export default function AssignmentsPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <AssignmentsView />
    </Suspense>
  );
}
