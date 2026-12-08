import { notFound } from "next/navigation";
import { Suspense } from "react";
import { resources } from "@/lib/staff-model";
import { ResourceList } from "@/components/staff/ResourceList";
import { StaffSpecialPage } from "@/components/staff/StaffSpecialPage";

export default async function ResourcePage({ params }: { params: Promise<{ resource: string }> }) {
  const { resource } = await params;
  if (["references", "reports", "settings", "profile"].includes(resource)) return <StaffSpecialPage section={resource} />;
  if (!resources[resource]) notFound();
  return <Suspense fallback={<div className="staff-empty">Загрузка…</div>}><ResourceList key={resource} resource={resource} /></Suspense>;
}
