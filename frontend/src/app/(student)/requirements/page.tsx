import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { RequirementsView } from "./requirements-view";

export default function RequirementsPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <RequirementsView />
    </Suspense>
  );
}
