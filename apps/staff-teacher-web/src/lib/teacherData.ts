import type { TeacherNotificationItem } from "./types";

/**
 * Local stub data for the one teacher feature the Staff API does not expose yet:
 * teacher notifications. The real endpoints are requested in `apiforback.md`.
 */
export const teacherNotificationsFixture: TeacherNotificationItem[] = [
  {
    id: "stub-notification-1",
    title: "Документ ожидает проверки",
    message: "Студент отправил документ по практике. Откройте раздел «Документы», чтобы проверить его.",
    isRead: false,
    link: "/teacher/documents",
    createdAt: new Date().toISOString(),
  },
  {
    id: "stub-notification-2",
    title: "Заглушка уведомлений",
    message: "Staff API пока не отдаёт уведомления преподавателя — данные демонстрационные.",
    isRead: true,
    link: "/teacher/dashboard",
    createdAt: new Date(Date.now() - 86_400_000).toISOString(),
  },
];
