import { Suspense } from "react";
import { StaffScreen } from "@/components/staff/StaffScreen";
export const instant = false;
export default function Page() {
  return (
    <Suspense fallback={<div className="staff-loading">Загрузка…</div>}>
      <StaffScreen />
    </Suspense>
  );
}
