"use client";
import { GraduationCap, ArrowRight, Eye, EyeOff, LoaderCircle } from "lucide-react";
import { useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import { staffRequest } from "@/lib/staff-api";

export default function LoginPage() {
  const router = useRouter(); const cache = useQueryClient();
  const [email, setEmail] = useState(""); const [password, setPassword] = useState(""); const [show, setShow] = useState(false); const [busy, setBusy] = useState(false); const [error, setError] = useState("");
  async function submit(e: FormEvent) { e.preventDefault(); setBusy(true); setError(""); try { await staffRequest("auth/login", "POST", { email, password }); cache.removeQueries({ queryKey: ["staff"] }); router.replace("/staff"); } catch (e) { setError((e as Error).message); } finally { setBusy(false); } }
  return <main className="staff-login"><div className="staff-login-brand"><span className="logo-tile"><GraduationCap size={28} /></span><strong>Производственная практика</strong></div><form onSubmit={submit} className="staff-login-form"><div className="staff-login-icon"><GraduationCap size={30} /></div><h1>Учебная часть</h1><p>Вход в кабинет управления практикой</p><label>Электронная почта<input type="email" autoComplete="username" required value={email} onChange={e => setEmail(e.target.value)} placeholder="name@college.ru" /></label><label>Пароль<div className="staff-password"><input type={show ? "text" : "password"} autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} /><button type="button" title={show ? "Скрыть пароль" : "Показать пароль"} onClick={() => setShow(!show)}>{show ? <EyeOff size={18} /> : <Eye size={18} />}</button></div></label>{error && <div role="alert" className="staff-error">{error}</div>}<button className="btn btn-primary" disabled={busy}>{busy ? <LoaderCircle size={18} className="animate-spin" /> : <ArrowRight size={18} />}Войти</button></form><footer>Информационная система управления практикой</footer></main>;
}
