import { chromium } from "@playwright/test";
import assert from "node:assert/strict";
import { mkdir } from "node:fs/promises";

const base = process.env.STAFF_UI_TEST_URL ?? "http://localhost:3100";
const email = process.env.STAFF_UI_EMAIL;
const password = process.env.STAFF_UI_PASSWORD;
if (!email || !password) throw new Error("STAFF_UI_EMAIL and STAFF_UI_PASSWORD are required");
const browser = await chromium.launch({ channel: "chrome", headless: true });
const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
const output = process.env.STAFF_UI_SCREENSHOTS ?? "test-results/academic";
await mkdir(output, { recursive: true });
try {
  const unauthorized = await context.request.get(`${base}/api/staff/students`);
  assert.equal(unauthorized.status(), 401);
  await page.goto(`${base}/staff/login`);
  await page.getByRole("textbox", { name: "Электронная почта" }).fill(email);
  await page.getByRole("textbox", { name: "Пароль" }).fill(password);
  await page.getByRole("button", { name: "Войти", exact: true }).click();
  await page.waitForURL(`${base}/staff`);
  await page.getByRole("heading", { name: "Обзор учебной части" }).waitFor();
  await page.getByRole("link", { name: /^Активные практики \d/ }).waitFor();
  await page.screenshot({ path: `${output}/dashboard-desktop.png`, fullPage: true });
  const cookies = await context.cookies();
  assert(cookies.some(c => c.name === "practice_academic_session" && c.httpOnly));
  assert(!(await page.evaluate(() => document.cookie)).includes("practice_academic_session"));

  const sections = ["practices", "students", "curriculum-plans", "documents", "tasks", "assessments", "organizations", "contracts", "document-templates", "references", "reports", "audit-logs", "settings", "profile", "notifications"];
  for (const section of sections) {
    await page.goto(`${base}/staff/${section}`);
    await page.locator("main h1").waitFor();
    await page.waitForLoadState("networkidle");
    const alerts = await page.locator("main .staff-error").allTextContents();
    assert.equal(alerts.length, 0, `${section}: ${alerts.join("; ")}`);
    console.log(`PASS section ${section}`);
  }

  await page.goto(`${base}/staff/organizations`);
  await page.getByRole("button", { name: "Добавить", exact: true }).click();
  const name = `Проверка интерфейса ${Date.now()}`;
  const dialog = page.getByRole("dialog");
  await dialog.getByLabel("Название", { exact: false }).first().fill(name);
  await dialog.getByRole("button", { name: "Сохранить" }).click();
  await dialog.waitFor({ state: "hidden" });
  await page.getByRole("textbox", { name: "Поиск", exact: true }).fill(name);
  await page.getByRole("link", { name, exact: true }).waitFor();
  await page.getByRole("link", { name, exact: true }).click();
  await page.getByRole("heading", { name, exact: true }).waitFor();
  const id = page.url().split("/").at(-1);
  const deleted = await context.request.delete(`${base}/api/staff/organizations/${id}`);
  assert.equal(deleted.status(), 204);
  console.log("PASS organization create/read/delete");

  const practices = await (await context.request.get(`${base}/api/staff/practices?pageSize=100`)).json();
  const practice = practices.items.find(p => p.status === "active") ?? practices.items[0];
  await page.goto(`${base}/staff/practices/${practice.id}`);
  await page.getByRole("tab", { name: "Студенты", exact: true }).click();
  await page.waitForLoadState("networkidle");
  assert.equal(await page.locator("main .staff-error").count(), 0);
  await page.screenshot({ path: `${output}/practice-desktop.png`, fullPage: true });
  const student = page.getByRole("link", { name: "Карточка", exact: true }).first();
  await student.click();
  await page.getByRole("tab", { name: "Документы", exact: true }).click();
  await page.waitForLoadState("networkidle");
  assert.equal(await page.locator("main .staff-error").count(), 0);
  console.log("PASS practice/participant navigation");

  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto(`${base}/staff`);
  await page.getByRole("heading", { name: "Обзор учебной части" }).waitFor();
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth);
  assert.equal(overflow, false, "Mobile page overflow");
  await page.screenshot({ path: `${output}/dashboard-mobile.png`, fullPage: true });
  await page.getByRole("button", { name: "Меню", exact: true }).click();
  await page.getByRole("link", { name: "Студенты", exact: true }).click();
  await page.getByRole("heading", { name: "Студенты", exact: true, level: 1 }).waitFor();
  await page.screenshot({ path: `${output}/students-mobile.png`, fullPage: true });
  assert.deepEqual(errors, []);
  console.log("PASS mobile navigation and console");
} finally { await browser.close(); }
