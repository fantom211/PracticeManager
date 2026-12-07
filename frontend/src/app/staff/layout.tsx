import type { ReactNode } from "react";
import { Suspense } from "react";
import { StaffShell } from "@/components/staff/StaffShell";
import "./staff.css";
export default function Layout({ children }: { children: ReactNode }) {
  return (
    <Suspense fallback={<div className="p-8">Загрузка…</div>}>
      <StaffShell>{children}</StaffShell>
    </Suspense>
  );
}
