import { teacherNotificationsFixture } from "./teacherData";

// Explicit test-only HTTP responses. They never report a successful staff write.
export function staffApiStub(path: string, method: string): Response | null {
  if (process.env.STAFF_API_STUBS !== "true") return null;
  const headers = { "X-API-Mode": "stub", "Cache-Control": "no-store" };
  if (path === "v1/notifications" && method === "GET") {
    return Response.json(teacherNotificationsFixture, { headers });
  }
  const unsupportedWrite =
    (method === "POST" && /^v1\/notifications\/(?:[^/]+\/read|read-all)$/.test(path)) ||
    (method === "POST" && /^v1\/documents\/[^/]+\/comments$/.test(path)) ||
    (method === "PATCH" && /^v1\/tasks\/[^/]+\/status$/.test(path));
  if (!unsupportedWrite) return null;
  return Response.json({
    status: 501,
    title: "API-заглушка",
    detail: "Контракт подготовлен, но операция ещё не реализована в Staff API. Данные не изменены.",
  }, { status: 501, headers });
}
