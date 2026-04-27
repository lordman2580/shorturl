"use client";

import { useEffect, useState } from "react";
import type { AuthState, DemoUser } from "@/lib/types";
import { devSignIn } from "@/lib/auth";

const DEMO_USERS: DemoUser[] = [
  { id: "jl", name: "Jamie Lin", mail: "jamie@sh.rt", avatar: "jl", role: "free_user" },
  { id: "rk", name: "Riku Kato", mail: "riku@sh.rt", avatar: "rk", role: "paid_user" },
  { id: "vn", name: "Vera Nuñez", mail: "vera@sh.rt", avatar: "vn", role: "admin" },
];

type Props = {
  onClose: () => void;
  onSignIn: (state: AuthState) => void;
};

type Tab = "password" | "demo" | "google";

export default function SignInModal({ onClose, onSignIn }: Props) {
  const [tab, setTab] = useState<Tab>("demo");
  const [email, setEmail] = useState("");
  const [pw, setPw] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  const submitPassword = (e?: React.FormEvent) => {
    e?.preventDefault?.();
    if (!email || !pw) return;
    // No password backend yet — surface an honest message rather than fake success.
    setError("password sign-in not yet wired — use the demo or google tab.");
  };

  const submitGoogle = () => {
    // Backend OAuth flow lives at /auth/google/login. Browser redirect, not a
    // fetch — the browser cookie scheme + callback handle the round-trip.
    const apiBase =
      process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/$/, "") || "http://localhost:5125";
    window.location.href = `${apiBase}/auth/google/login`;
  };

  const submitDemo = async (profile: DemoUser) => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      const state = await devSignIn(profile);
      onSignIn(state);
    } catch (err) {
      setError((err as Error).message);
      setBusy(false);
    }
  };

  return (
    <div className="modal-scrim" onMouseDown={onClose}>
      <div
        className="modal"
        role="dialog"
        aria-label="Sign in"
        onMouseDown={(e) => e.stopPropagation()}
      >
        <header className="modal-head">
          <div>
            <div className="modal-title">Sign in to sh.rt</div>
            <div className="modal-sub">authenticate to manage your links</div>
          </div>
          <button className="modal-close" onClick={onClose} aria-label="Close">
            ×
          </button>
        </header>

        <div className="tabs" role="tablist">
          {(
            [
              { k: "password", label: "password" },
              { k: "demo", label: "demo user" },
              { k: "google", label: "google" },
            ] as const
          ).map((t) => (
            <button
              key={t.k}
              role="tab"
              aria-selected={tab === t.k}
              className={`tab ${tab === t.k ? "tab-on" : ""}`}
              onClick={() => {
                setTab(t.k);
                setError(null);
              }}
            >
              {t.label}
            </button>
          ))}
        </div>

        <div className="modal-body">
          {tab === "password" && (
            <form onSubmit={submitPassword} className="auth-form">
              <label className="auth-label">
                <span>email</span>
                <input
                  type="email"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="you@example.com"
                  autoFocus
                />
              </label>
              <label className="auth-label">
                <span>password</span>
                <input
                  type="password"
                  value={pw}
                  onChange={(e) => setPw(e.target.value)}
                  placeholder="••••••••"
                />
              </label>
              <button type="submit" className="auth-submit" disabled={!email || !pw || busy}>
                {busy ? "signing in…" : <>sign in <span className="enter-hint">↵</span></>}
              </button>
              <div className="auth-meta">
                <a href="#" onClick={(e) => e.preventDefault()}>forgot password</a>
                <span>·</span>
                <a href="#" onClick={(e) => e.preventDefault()}>create account</a>
              </div>
            </form>
          )}

          {tab === "demo" && (
            <div className="demo-list">
              <div className="demo-hint">
                pick a demo profile — backend mints a fresh token each click
              </div>
              {DEMO_USERS.map((u) => (
                <button
                  key={u.id}
                  className="demo-row"
                  onClick={() => void submitDemo(u)}
                  disabled={busy}
                >
                  <span className="user-avatar" aria-hidden="true">{u.avatar}</span>
                  <span className="demo-meta">
                    <span className="demo-name">{u.name}</span>
                    <span className="demo-mail">
                      {u.mail} {u.role && u.role !== "free_user" ? `· ${u.role}` : ""}
                    </span>
                  </span>
                  <span className="demo-arrow">→</span>
                </button>
              ))}
            </div>
          )}

          {tab === "google" && (
            <div className="google-pane">
              <button className="google-btn" onClick={submitGoogle} disabled={busy}>
                <svg width="18" height="18" viewBox="0 0 18 18" aria-hidden="true">
                  <path fill="#4285F4" d="M17.64 9.2c0-.64-.06-1.25-.16-1.84H9v3.48h4.84a4.14 4.14 0 01-1.8 2.72v2.26h2.92c1.7-1.57 2.68-3.88 2.68-6.62z" />
                  <path fill="#34A853" d="M9 18c2.43 0 4.47-.8 5.96-2.18l-2.92-2.26c-.8.54-1.84.86-3.04.86-2.34 0-4.32-1.58-5.03-3.7H.92v2.34A9 9 0 009 18z" />
                  <path fill="#FBBC05" d="M3.97 10.72A5.4 5.4 0 013.68 9c0-.6.1-1.18.29-1.72V4.94H.92A9 9 0 000 9c0 1.45.35 2.82.92 4.06l3.05-2.34z" />
                  <path fill="#EA4335" d="M9 3.58c1.32 0 2.5.45 3.44 1.34l2.58-2.58A9 9 0 009 0 9 9 0 00.92 4.94l3.05 2.34C4.68 5.16 6.66 3.58 9 3.58z" />
                </svg>
                {busy ? "redirecting…" : "continue with google"}
              </button>
              <div className="google-note">
                we&apos;ll redirect to accounts.google.com to verify your identity. Google OAuth
                client id must be configured server-side via User Secrets.
              </div>
            </div>
          )}

          {error && <div className="error-banner" role="alert">{error}</div>}
        </div>
      </div>
    </div>
  );
}
