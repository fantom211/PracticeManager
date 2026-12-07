"use client";
import { useState, type FormEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, GraduationCap, LogIn } from "lucide-react";
import { staffWrite } from "@/lib/staff/client";
import type { StaffUser } from "@/lib/staff/model";

export default function Login() {
  const router = useRouter(),
    cache = useQueryClient();
  const [email, setEmail] = useState("teacher@example.com"),
    [password, setPassword] = useState("Teacher123!"),
    [error, setError] = useState(""),
    [busy, setBusy] = useState(false);
  async function submit(event: FormEvent) {
    event.preventDefault();
    setError("");
    setBusy(true);
    try {
      await staffWrite<StaffUser>("auth/login", { email, password });
      cache.removeQueries({ queryKey: ["staff"] });
      router.push("/staff/dashboard");
    } catch (error) {
      setError((error as Error).message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <main className="staff-auth">
      <div className="staff-login-panel">
        <span className="logo-tile">
          <GraduationCap size={26} />
        </span>
        <div>
          <h1 className="text-[26px] font-bold">Кабинет сотрудника</h1>
          <p className="mt-2 text-[14px] text-muted">Практическая подготовка</p>
        </div>
        <div className="staff-segment" role="group" aria-label="Учётная запись">
          <button
            type="button"
            className={email === "teacher@example.com" ? "selected" : ""}
            onClick={() => {
              setEmail("teacher@example.com");
              setPassword("Teacher123!");
            }}
          >
            Преподаватель
          </button>
          <button
            type="button"
            className={email === "admin@example.com" ? "selected" : ""}
            onClick={() => {
              setEmail("admin@example.com");
              setPassword("Admin123!");
            }}
          >
            Учебная часть
          </button>
        </div>
        <form onSubmit={submit} className="flex flex-col gap-4">
          <label className="staff-field">
            Email
            <input
              className="input"
              type="email"
              autoComplete="username"
              required
              value={email}
              onChange={(event) => setEmail(event.target.value)}
            />
          </label>
          <label className="staff-field">
            Пароль
            <input
              className="input"
              type="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(event) => setPassword(event.target.value)}
            />
          </label>
          {error && (
            <p role="alert" className="text-[13px] text-danger">
              {error}
            </p>
          )}
          <button className="btn btn-primary w-full" disabled={busy}>
            <LogIn size={17} />
            {busy ? "Вход…" : "Войти"}
          </button>
        </form>
        <Link
          href="/dashboard"
          className="inline-flex items-center gap-2 text-[13px] text-muted"
        >
          <ArrowLeft size={15} />
          Кабинет студента
        </Link>
      </div>
    </main>
  );
}
