import ExcelJS from "exceljs";
import { randomUUID } from "node:crypto";
import type { MockStore } from "./mock-store";
import type { Row } from "./model";

export async function curriculumTemplate(store: MockStore): Promise<Response> {
  const workbook = new ExcelJS.Workbook();
  const sheet = workbook.addWorksheet("Практики");
  sheet.addRow([
    "Название",
    "Код ПМ",
    "Вид практики",
    "Курс",
    "Семестр",
    "Часы",
    "Начало",
    "Окончание",
  ]);
  sheet.addRow([
    "Учебная практика",
    store.tables["professional-modules"][0]?.code ?? "ПМ.01",
    store.tables["practice-types"][0]?.name ?? "Учебная практика",
    2,
    4,
    72,
    "2027-02-01",
    "2027-02-14",
  ]);
  sheet.getRow(1).font = { bold: true };
  sheet.columns.forEach((column) => {
    column.width = 24;
  });
  const bytes = await workbook.xlsx.writeBuffer();
  return new Response(new Uint8Array(bytes), {
    headers: {
      "Content-Type":
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
      "Content-Disposition": "attachment; filename=curriculum-template.xlsx",
    },
  });
}

export async function previewCurriculum(
  file: File,
  store: MockStore,
): Promise<{ rows: Row[]; errors: string[] }> {
  if (!file.name.toLowerCase().endsWith(".xlsx") || file.size > 5 * 1024 * 1024)
    throw new Error("Нужен XLSX-файл размером до 5 МБ.");
  const workbook = new ExcelJS.Workbook();
  await workbook.xlsx.load(await file.arrayBuffer());
  const sheet = workbook.worksheets[0];
  if (!sheet) throw new Error("В файле нет листов.");
  if (sheet.rowCount > 1001)
    throw new Error("Не более 1000 строк за один импорт.");
  const headers = [
    "Название",
    "Код ПМ",
    "Вид практики",
    "Курс",
    "Семестр",
    "Часы",
    "Начало",
    "Окончание",
  ];
  if (
    headers.some(
      (label, index) =>
        sheet
          .getRow(1)
          .getCell(index + 1)
          .text.trim() !== label,
    )
  )
    throw new Error("Заголовки столбцов не соответствуют шаблону.");
  const rows: Row[] = [],
    errors: string[] = [];
  sheet.eachRow((source, index) => {
    if (index === 1) return;
    const values = headers.map((_, i) => source.getCell(i + 1).text.trim());
    if (values.every((value) => !value)) return;
    const professionalModule = store.tables["professional-modules"].find(
      (row) => row.code === values[1],
    );
    const type = store.tables["practice-types"].find(
      (row) => row.name === values[2],
    );
    if (!values[0]) errors.push(`Строка ${index}: не указано название.`);
    if (!professionalModule)
      errors.push(`Строка ${index}: не найден ПМ «${values[1]}».`);
    if (!type)
      errors.push(`Строка ${index}: не найден вид практики «${values[2]}».`);
    for (const i of [3, 4, 5])
      if (
        !values[i] ||
        !Number.isInteger(Number(values[i])) ||
        Number(values[i]) <= 0
      )
        errors.push(
          `Строка ${index}: поле «${headers[i]}» должно быть положительным целым числом.`,
        );
    const date = (i: number) =>
      source.getCell(i + 1).value instanceof Date
        ? (source.getCell(i + 1).value as Date).toISOString().slice(0, 10)
        : values[i];
    const start = date(6),
      end = date(7);
    if (
      (start && !/^\d{4}-\d{2}-\d{2}$/.test(start)) ||
      (end && !/^\d{4}-\d{2}-\d{2}$/.test(end)) ||
      (start && end && start > end)
    )
      errors.push(`Строка ${index}: неверные даты.`);
    rows.push({
      id: randomUUID(),
      name: values[0],
      professionalModuleId: professionalModule?.id ?? "",
      practiceTypeId: type?.id ?? "",
      course: Number(values[3]),
      semester: Number(values[4]),
      hours: Number(values[5]),
      plannedStart: start || null,
      plannedEnd: end || null,
      sortOrder: rows.length + 1,
    });
  });
  if (!rows.length) errors.push("В файле нет строк для импорта.");
  return { rows, errors };
}
