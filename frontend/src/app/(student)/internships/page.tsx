import { Suspense } from "react";
import { LoadingScreen } from "@/components/ui";
import { InternshipsView } from "./internships-view";

export default function InternshipsPage() {
  return (
    <Suspense fallback={<LoadingScreen />}>
      <InternshipsView />
    </Suspense>
  );
}
