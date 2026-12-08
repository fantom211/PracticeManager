"use client";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Download, GraduationCap, ArrowUpRight, KeyRound } from "lucide-react";
import Link from "next/link";
import { useState } from "react";
import { staffRequest, rowsOf, text, asRow, type Row } from "@/lib/staff-api";
import { resources, type Field } from "@/lib/staff-model";
import { StaffForm } from "./StaffForm";

const settingsFields: Field[] = [
  { key: "fullName", label: "Полное наименование колледжа", required: true }, { key: "shortName", label: "Краткое наименование" },
  { key: "legalAddress", label: "Юридический адрес" }, { key: "actualAddress", label: "Фактический адрес" }, { key: "phone", label: "Телефон" }, { key: "email", label: "Почта", type: "email" },
  { key: "directorFullName", label: "ФИО директора" }, { key: "directorPosition", label: "Должность директора" }, { key: "directorAuthority", label: "Основание полномочий" }, { key: "city", label: "Город" },
  { key: "programLevel", label: "Уровень образования" }, { key: "programKind", label: "Вид программы" },
];

export function StaffSpecialPage({ section }: { section: string }) {
  if (section === "references") return <><div className="staff-heading"><div><h1 className="page-title">Справочники</h1><p className="page-subtitle">Учебные данные и нормативная структура</p></div></div><div className="staff-ref-grid">{["specialties", "groups", "teachers", "professional-modules", "practice-types", "document-types", "practice-catalog"].map(key => <Link className="staff-ref-item" href={`/staff/${key}`} key={key}><div className="staff-stat-icon blue"><GraduationCap size={22} /></div><div><strong>{resources[key].title}</strong><small>Просмотр и редактирование</small></div><ArrowUpRight size={17} style={{ marginLeft: "auto", color: "#94a3b8" }} /></Link>)}</div></>;
  if (section === "reports") return <Reports />;
  if (section === "settings") return <Settings />;
  return <Profile />;
}

function Settings() {
  const cache = useQueryClient(); const [saved, setSaved] = useState(false);
  const query = useQuery({ queryKey: ["staff", "settings"], queryFn: () => staffRequest<Row>("settings/college") });
  return <><h1 className="page-title">Настройки колледжа</h1>{saved && <div className="staff-success">Реквизиты сохранены</div>}{query.error && <div className="staff-error">{query.error.message}</div>}{query.data && <section className="staff-section" style={{ maxWidth: 860 }}><StaffForm fields={settingsFields} initial={query.data} close={() => { setSaved(false); query.refetch(); }} save={async body => { await staffRequest("settings/college", "PATCH", body); setSaved(true); await cache.invalidateQueries({ queryKey: ["staff", "settings"] }); }} /></section>}</>;
}

function Profile() {
  const query = useQuery({ queryKey: ["staff", "me"], queryFn: () => staffRequest<Row>("auth/me") }); const [saved, setSaved] = useState(false);
  return <><h1 className="page-title">Профиль сотрудника</h1><dl className="staff-details"><div><dt>Сотрудник</dt><dd>{text(query.data?.displayName)}</dd></div><div><dt>Электронная почта</dt><dd>{text(query.data?.email)}</dd></div><div><dt>Роль</dt><dd>Учебная часть</dd></div></dl><section style={{ maxWidth: 620 }}><div className="staff-section-head"><h2 className="section-title"><KeyRound size={19} style={{ display: "inline", marginRight: 8 }} />Смена пароля</h2></div>{saved && <div className="staff-success">Пароль изменён</div>}<StaffForm fields={[{ key: "currentPassword", label: "Текущий пароль", type: "password", required: true }, { key: "newPassword", label: "Новый пароль", type: "password", required: true }]} close={() => setSaved(false)} save={async body => { await staffRequest("auth/change-password", "POST", body); setSaved(true); }} /></section></>;
}

function Reports() {
  const [kind, setKind] = useState("practices"); const [year, setYear] = useState("");
  const query = useQuery({ queryKey: ["staff", "report", kind, year], queryFn: () => staffRequest<Row>(`reports/${kind}${year ? `?academicYear=${encodeURIComponent(year)}` : ""}`) });
  const rows = rowsOf(query.data); const columns = [...new Set(rows.flatMap(row => Object.keys(row)))];
  return <><div className="staff-heading"><div><h1 className="page-title">Отчёты</h1><p className="page-subtitle">Сводные данные по практикам колледжа</p></div><a className="btn btn-primary" href={`/api/staff/reports/${kind}/export${year ? `?academicYear=${encodeURIComponent(year)}` : ""}`}><Download size={17} />Скачать XLSX</a></div><div className="staff-toolbar"><select aria-label="Вид отчёта" style={{ maxWidth: 300 }} value={kind} onChange={e => setKind(e.target.value)}>{Object.entries({ practices: "Практики", students: "Студенты", documents: "Документы", organizations: "Организации", summary: "Общая сводка" }).map(([key, label]) => <option key={key} value={key}>{label}</option>)}</select><input style={{ maxWidth: 220 }} placeholder="Учебный год: 2026/2027" aria-label="Учебный год" value={year} onChange={e => setYear(e.target.value)} /></div>{query.error && <div className="staff-error">{query.error.message}</div>}<div className="staff-table-wrap"><table className="staff-table"><thead><tr>{columns.map(key => <th key={key}>{key}</th>)}</tr></thead><tbody>{rows.map((row, i) => <tr key={i}>{columns.map(key => <td key={key}>{typeof row[key] === "object" ? text(asRow(row[key]).name) : text(row[key])}</td>)}</tr>)}</tbody></table>{!rows.length && <div className="staff-empty">{query.isPending ? "Загрузка отчёта…" : "Нет данных по выбранным условиям"}</div>}</div></>;
}
