import { redirect } from "next/navigation";

// The teacher frontend is mounted at the root of its own Next.js application;
// the root path redirects to the teacher dashboard.
export const instant = false;

export default function HomePage() {
  redirect("/teacher/dashboard");
}
