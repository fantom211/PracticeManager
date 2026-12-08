"use client";

import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { GraduationCap, LogIn } from "lucide-react";
import { Alert, Button } from "@/components/ui";
import { teacherApi, errorMessage } from "@/lib/api";

export default function LoginPage() {
  const router = useRouter();
  const [email, setEmail] = useState("teacher@example.com");
  const [password, setPassword] = useState("Teacher123!");
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError(null);
    setPending(true);
    try {
      await teacherApi.login(email.trim(), password);
      router.replace("/teacher/dashboard");
    } catch (loginError) {
      setError(errorMessage(loginError));
    } finally {
      setPending(false);
    }
  };

  return (
    <div className="flex min-h-screen items-center justify-center bg-app p-4">
      <div className="card w-full max-w-md">
        <div className="flex items-center gap-3">
          <div className="logo-tile">
            <GraduationCap size={22} aria-hidden="true" />
          </div>
          <div className="logo-text">
            <span>Кабинет</span>
            <span>преподавателя</span>
          </div>
        </div>

        <h1 className="mt-6 text-[22px] font-bold text-ink">Вход в систему</h1>
        <p className="mt-1 text-[13px] text-muted">
          Используйте учётную запись преподавателя Staff API.
        </p>

        <form className="mt-6 flex flex-col gap-4" onSubmit={handleSubmit}>
          <div>
            <label className="label" htmlFor="login-email">
              Email
            </label>
            <input
              id="login-email"
              className="input"
              type="email"
              autoComplete="username"
              value={email}
              onChange={(event) => setEmail(event.target.value)}
              required
            />
          </div>
          <div>
            <label className="label" htmlFor="login-password">
              Пароль
            </label>
            <input
              id="login-password"
              className="input"
              type="password"
              autoComplete="current-password"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              required
            />
          </div>

          {error && <Alert tone="error">{error}</Alert>}

          <Button type="submit" variant="primary" icon={LogIn} disabled={pending} className="w-full justify-center">
            {pending ? "Вход…" : "Войти"}
          </Button>
        </form>

        <p className="mt-5 rounded-xl bg-[#FAFCFF] p-3 text-[12px] text-muted">
          Демо-учётная запись из README Staff API: <b>teacher@example.com</b> / <b>Teacher123!</b>
        </p>
      </div>
    </div>
  );
}
