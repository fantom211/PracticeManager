import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { DashboardView } from "./dashboard-view";

export default function DashboardPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <DashboardView />
    </Suspense>
  );
}
