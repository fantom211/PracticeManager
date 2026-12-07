import http from "node:http";

// A disposable HTTP peer for outbound tests. Never point it at a working database.
const source = process.env.SNAPSHOT_SOURCE ?? "http://127.0.0.1:5082";
async function snapshot(name) {
  const response = await fetch(`${source}/api/integration-stubs/${name}`);
  if (!response.ok) throw new Error(`Snapshot export: HTTP ${response.status}`);
  return response.json();
}
const academic = await snapshot("academic-snapshot");
const teaching = await snapshot("teaching-snapshot");
academic.profile.firstName = "ExternalApiTest";
const current = teaching.participants.find((p) => p.status === "inProgress");
const currentStage = current.stages.find((s) => s.stageId === current.currentStageId);
currentStage.completedHours = 7;

const events = new Map();
const requests = [];
let failEvents = false;
let failReads = false;
const server = http.createServer(async (request, response) => {
  const send = (status, value) => {
    response.writeHead(status, { "Content-Type": "application/json" });
    response.end(JSON.stringify(value));
  };
  const url = new URL(request.url, "http://localhost");
  requests.push(`${request.method} ${url.pathname}`);
  if (request.method === "GET" && url.pathname === "/test-state") {
    return send(200, { requests, events: [...events.values()], participantId: current.participantId });
  }
  if (request.method === "POST" && url.pathname === "/test-fail-events") {
    failEvents = url.searchParams.get("enabled") === "true";
    return send(200, { failEvents });
  }
  if (request.method === "POST" && url.pathname === "/test-fail-reads") {
    failReads = url.searchParams.get("enabled") === "true";
    return send(200, { failReads });
  }
  if (request.method === "GET" && url.pathname.startsWith("/api/v1/students/")) {
    if (failReads) return send(503, { detail: "Test read failure" });
    if (url.pathname.endsWith("/academic-snapshot")) return send(200, academic);
    if (url.pathname.endsWith("/teaching-snapshot")) return send(200, teaching);
  }
  if (request.method === "POST" && url.pathname === "/api/v1/student-events") {
    if (failEvents) return send(503, { detail: "Test delivery failure" });
    try {
      let body = "";
      for await (const chunk of request) body += chunk;
      const change = JSON.parse(body);
      if (!change.eventId) return send(400, { detail: "Missing eventId" });
      events.set(change.eventId, change);
      return send(202, { accepted: true });
    } catch { return send(400, { detail: "Invalid JSON" }); }
  }
  send(404, { detail: "Not found" });
});
server.listen(Number(process.env.PORT ?? 5084), "0.0.0.0", () => {
  console.log(`External HTTP mock listening on ${server.address().port}; snapshot source ${source}`);
});
