export type Row = Record<string, unknown>;
export type StaffUser = { id: string; displayName: string; email: string; role: string };

export class StaffError extends Error {
  constructor(public status: number, message: string) { super(message); }
}

export async function staffRequest<T = unknown>(path: string, method = "GET", body?: unknown): Promise<T> {
  const response = await fetch(`/api/staff/${path}`, {
    method, cache: "no-store",
    headers: body instanceof FormData || body === undefined ? undefined : { "Content-Type": "application/json" },
    body: body === undefined ? undefined : body instanceof FormData ? body : JSON.stringify(body),
  });
  if (!response.ok) {
    const error = await response.json().catch(() => ({ detail: "Не удалось выполнить запрос" }));
    const fields = error.errors ? Object.values(error.errors).flat().join(". ") : "";
    throw new StaffError(response.status, [error.detail ?? error.title ?? "Ошибка запроса", fields].filter(Boolean).join(". "));
  }
  if (response.status === 204) return undefined as T;
  return response.json();
}

export function rowsOf(value: unknown): Row[] {
  if (Array.isArray(value)) return value;
  if (value && typeof value === "object" && Array.isArray((value as Row).items)) return (value as { items: Row[] }).items;
  return [];
}

export async function allRows(path: string): Promise<Row[]> {
  const result: Row[] = [];
  for (let page = 1; page <= 1000; page++) {
    const data = await staffRequest<Row | Row[]>(`${path}${path.includes("?") ? "&" : "?"}page=${page}&pageSize=100`);
    const rows = rowsOf(data); result.push(...rows);
    if (Array.isArray(data) || rows.length < 100 || result.length >= Number(data.total ?? Infinity)) return result;
  }
  throw new Error("Слишком большой список для выбора");
}

export const text = (value: unknown): string => value == null ? "" : String(value);
export const rowName = (row: Row): string => text(row.name ?? row.title ?? row.displayName ?? row.fullName ?? [row.lastName, row.firstName, row.middleName].filter(Boolean).join(" ")) || text(row.code ?? row.number ?? row.email ?? row.id);
export const asRow = (value: unknown): Row => value && typeof value === "object" && !Array.isArray(value) ? value as Row : {};
export function unwrap(value: Row): Row {
  for (const key of ["practice", "participant", "document", "organization", "plan", "template", "contract"]) if (value[key] && typeof value[key] === "object") return asRow(value[key]);
  return value;
}

export const labels: Record<string, string> = {
  draft: "Черновик", planned: "Запланирована", active: "Действует", completed: "Завершено", cancelled: "Отменена",
  assigned: "Назначено", notStarted: "Не начато", inProgress: "В процессе", submitted: "На проверке", accepted: "Принято",
  returned: "На доработке", notUploaded: "Не загружен", expired: "Истёк", terminated: "Расторгнут", onApproval: "На согласовании",
  passed: "Аттестован", failed: "Не сдал", notAssessed: "Не аттестован", notSubmitted: "Не сдан", archived: "Архив", admin: "Учебная часть", teacher: "Преподаватель",
};
