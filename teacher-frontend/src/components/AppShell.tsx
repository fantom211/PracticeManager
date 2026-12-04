"use client";

import { useQuery } from "@tanstack/react-query";
import { Bell, BriefcaseBusiness, ClipboardCheck, FileText, GraduationCap, LayoutDashboard, LogOut, TrendingUp, User, type LucideIcon } from "lucide-react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, type ReactNode } from "react";
import { ApiRequestError, teacherApi, teacherQueryKeys } from "@/lib/api";
import { initials } from "@/lib/format";

type NavItem = { href: string; label: string; icon: LucideIcon };

const navItems: NavItem[] = [
  { href: "/teacher/dashboard", label: "Рабочий стол", icon: LayoutDashboard },
  { href: "/teacher/practices", label: "Мои практики", icon: BriefcaseBusiness },
  { href: "/teacher/documents", label: "Документы", icon: FileText },
  { href: "/teacher/assignments", label: "Задания", icon: ClipboardCheck },
  { href: "/teacher/notifications", label: "Уведомления", icon: Bell },
  { href: "/teacher/progress", label: "Академический прогресс", icon: TrendingUp },
  { href: "/teacher/profile", label: "Профиль", icon: User },
];

const pageMeta: Record<string, { title: string; subtitle: string }> = {
  "/teacher/dashboard": {
    title: "Рабочий стол преподавателя",
    subtitle: "Назначенные практики, документы на проверке, сроки",
  },
  "/teacher/practices": {
    title: "Мои практики",
    subtitle: "Практики, группы и студенты, закреплённые за преподавателем",
  },
  "/teacher/documents": {
    title: "Документы",
    subtitle: "Документы студентов на проверке, версии и комментарии",
  },
  "/teacher/assignments": {
    title: "Задания",
    subtitle: "Задания преподавателя и статусы выполнения студентов",
  },
  "/teacher/notifications": {
    title: "Уведомления",
    subtitle: "События по практикам и документам",
  },
  "/teacher/progress": {
    title: "Академический прогресс",
    subtitle: "Прогресс по практикам и результаты аттестаций",
  },
  "/teacher/profile": {
    title: "Профиль",
    subtitle: "Сведения о преподавателе",
  },
};

function metaFor(pathname: string) {
  if (pageMeta[pathname]) return pageMeta[pathname];
  if (pathname.startsWith("/teacher/practices/")) {
    return {
      title: "Мои практики",
      subtitle: "Студенты и практики, закреплённые за преподавателем",
    };
  }
  if (pathname.startsWith("/teacher/documents/")) {
    return {
      title: "Документ",
      subtitle: "Просмотр, проверка и история версий",
    };
  }
  if (pathname.startsWith("/teacher/assignments/")) {
    return {
      title: "Задание",
      subtitle: "Задание и отчёт студента",
    };
  }
  return { title: "Рабочий стол преподавателя", subtitle: "Производственная практика" };
}

export function AppShell({ children }: { children: ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const meta = metaFor(pathname);

  const { data: me, error: meError } = useQuery({
    queryKey: teacherQueryKeys.me,
    queryFn: teacherApi.me,
    retry: false,
    staleTime: 5 * 60_000,
  });
  const { data: dashboard } = useQuery({
    queryKey: teacherQueryKeys.dashboard,
    queryFn: teacherApi.dashboard,
    retry: false,
  });
  const { data: notifications } = useQuery({
    queryKey: teacherQueryKeys.notifications,
    queryFn: teacherApi.notifications,
  });

  useEffect(() => {
    if (meError instanceof ApiRequestError && meError.status === 401) {
      router.replace("/login");
    }
  }, [meError, router]);

  const unread = notifications?.filter((item) => !item.isRead).length ?? 0;
  const awaitingReview = dashboard?.awaitingReview.length ?? 0;

  const handleLogout = async () => {
    await teacherApi.logout();
    router.replace("/login");
  };

  return (
    <div className="shell">
      <aside className="sidebar" aria-label="Основная навигация">
        <div className="sidebar-logo">
          <div className="logo-tile">
            <GraduationCap size={22} aria-hidden="true" />
          </div>
          <div className="logo-text">
            <span>Кабинет</span>
            <span>преподавателя</span>
          </div>
        </div>

        <nav className="nav-list">
          {navItems.map(({ href, label, icon: Icon }) => {
            const active = pathname === href || pathname.startsWith(`${href}/`);
            return (
              <Link
                key={href}
                href={href}
                className={`nav-item ${active ? "nav-item-active" : ""}`}
                aria-current={active ? "page" : undefined}
              >
                <Icon size={18} aria-hidden="true" />
                <span>{label}</span>
                {href === "/teacher/documents" && awaitingReview > 0 && (
                  <span className="nav-badge" aria-label={`${awaitingReview} документов ожидают проверки`}>
                    {awaitingReview}
                  </span>
                )}
              </Link>
            );
          })}
        </nav>

        <div className="sidebar-footer">
          <button type="button" className="nav-item w-full" onClick={() => void handleLogout()}>
            <LogOut size={18} aria-hidden="true" />
            <span>Выйти</span>
          </button>
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="min-w-0">
            <h2 className="truncate text-[17px] font-semibold text-ink">{meta.title}</h2>
            <p className="topbar-subtitle truncate text-[12px] text-muted">{meta.subtitle}</p>
          </div>
          <div className="topbar-actions">
            <Link
              href="/teacher/notifications"
              className="icon-btn bell-wrap"
              aria-label={`Уведомления${unread ? `, непрочитанных: ${unread}` : ""}`}
            >
              <Bell size={18} aria-hidden="true" />
              {unread > 0 && <span className="bell-dot">{unread}</span>}
            </Link>
            <Link href="/teacher/profile" aria-label="Открыть профиль" className="flex items-center gap-2">
              <span className="avatar">{initials(me?.fullName ?? "Преподаватель")}</span>
            </Link>
          </div>
        </header>
        <main className="content">{children}</main>
      </div>
    </div>
  );
}
