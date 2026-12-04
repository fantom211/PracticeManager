import { redirect } from "next/navigation";

export default async function InternshipDetailPage({
  params,
}: {
  params: Promise<{ participantId: string }>;
}) {
  const { participantId } = await params;
  redirect(`/internships?participantId=${encodeURIComponent(participantId)}`);
}