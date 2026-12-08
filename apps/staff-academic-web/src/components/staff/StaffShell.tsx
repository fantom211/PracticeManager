"use client";

import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Bell, BookOpen, Building2, ClipboardCheck, ClipboardList, FileCheck2, Files, GraduationCap, LayoutDashboard, Library, LogOut, Menu, ScrollText, Settings, ShieldCheck, Users, X, type LucideIcon } from "lucide-react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState, type ReactNode } from "react";
import { staffRequest, StaffError, type StaffUser } from "@/lib/staff-api";

const nav: { title: string; items: [string, string, LucideIcon][] }[] = [
  { title: "РАБОЧЕЕ ПРОСТРАНСТВО", items: [["/staff", "Обзор", LayoutDashboard], ["/staff/practices", "Практики", ClipboardList], ["/staff/curriculum-plans", "Учебные планы", BookOpen], ["/staff/students", "Студенты", Users], ["/staff/documents", "Документы", Files], ["/staff/tasks", "Задания", ClipboardCheck], ["/staff/assessments", "Аттестация", FileCheck2]] },
  { title: "УПРАВЛЕНИЕ", items: [["/staff/organizations", "Организации", Building2], ["/staff/contracts", "Договоры", ScrollText], ["/staff/document-templates", "Шаблоны документов", Library], ["/staff/references", "Справочники", GraduationCap], ["/staff/reports", "Отчёты", FileCheck2], ["/staff/audit-logs", "Журнал действий", ShieldCheck], ["/staff/settings", "Настройки", Settings]] },
];

export function StaffShell({ children }: { children: ReactNode }) {
  const pathname = usePathname(); const router = useRouter(); const cache = useQueryClient();
  const [open, setOpen] = useState(false);
  const login = pathname === "/staff/login";
  const session = useQuery({ queryKey: ["staff", "me"], queryFn: () => staffRequest<StaffUser>("auth/me"), enabled: !login, retry: false, staleTime: 30000 });
  useEffect(() => { if (session.error instanceof StaffError && [401, 403].includes(session.error.status)) router.replace("/staff/login"); }, [session.error, router]);
  if (login) return <div className="academic-app">{children}</div>;
  if (!session.data) return <div className="academic-app staff-session"><GraduationCap size={36} /><p>{session.error && !(session.error instanceof StaffError && session.error.status === 401) ? session.error.message : "Загрузка кабинета…"}</p>{session.error && <button className="btn btn-secondary" onClick={() => session.refetch()}>Повторить</button>}</div>;
  const title = nav.flatMap(g => g.items).find(([href]) => pathname === href)?.[1] ?? "Учебная часть";
  return <div className={`academic-app shell ${open ? "staff-nav-open" : ""}`}>
    {open && <button className="staff-backdrop" aria-label="Закрыть меню" onClick={() => setOpen(false)} />}
    <aside className="sidebar">
      <Link href="/staff" className="sidebar-logo" onClick={() => setOpen(false)}><div className="logo-tile"><GraduationCap size={24} /></div><div className="logo-text"><span>Учебная часть</span><span>Управление практикой</span></div></Link>
      <nav className="nav-list">{nav.map(group => <div key={group.title}><div className="staff-nav-caption">{group.title}</div>{group.items.map(([href, label, Icon]) => <Link key={href} href={href} onClick={() => setOpen(false)} className={`nav-item ${pathname === href || (href !== "/staff" && pathname.startsWith(href + "/")) ? "nav-item-active" : ""}`}><Icon size={18} /><span>{label}</span></Link>)}</div>)}</nav>
      <div className="sidebar-footer"><div className="staff-account"><span className="avatar">{session.data.displayName.slice(0, 2).toUpperCase()}</span><div><strong>{session.data.displayName}</strong><small>Администратор</small></div></div><button className="nav-item w-full" onClick={async () => { await staffRequest("auth/logout", "POST"); cache.removeQueries({ queryKey: ["staff"] }); router.replace("/staff/login"); }}><LogOut size={18} />Выйти</button></div>
    </aside>
    <div className="main-area"><header className="topbar"><div className="staff-topbar-heading"><button className="icon-btn staff-menu" title="Меню" onClick={() => setOpen(!open)}>{open ? <X size={20} /> : <Menu size={20} />}</button><div><h2 className="text-[17px] font-semibold">{title}</h2><p className="text-[12px] text-muted">Колледж · Учебная часть</p></div></div><div className="topbar-actions"><Link className="icon-btn" href="/staff/notifications" title="Уведомления"><Bell size={18} /></Link><Link className="avatar" title="Профиль" href="/staff/profile">{session.data.displayName.slice(0, 2).toUpperCase()}</Link></div></header><main className="content staff-content">{children}</main></div>
  </div>;
}
