import { notFound } from "next/navigation";
import { resources } from "@/lib/staff-model";
import { ResourceDetail } from "@/components/staff/ResourceDetail";
export default async function DetailPage({ params }: { params: Promise<{ resource: string; id: string }> }) {
  const { resource, id } = await params;
  if ((!resources[resource] && resource !== "participants") || !/^[a-f0-9-]{36}$/i.test(id)) notFound();
  return <ResourceDetail resource={resource} id={id} />;
}
