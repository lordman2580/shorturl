"use client";

import { useEffect, useRef, useState } from "react";
import GlyphQR from "./GlyphQR";
import TweaksPanel from "./TweaksPanel";
import UserMenu from "./UserMenu";
import type { AuthState, Phase, ShortLink, ShortenError, Theme } from "@/lib/types";
import { ALPHABET, SAMPLE_URLS, isValidUrl, normalizeUrl } from "@/lib/url";
import { createShortLink, stripScheme } from "@/lib/api";
import { loadAuth, saveAuth } from "@/lib/auth";

const THEME_STORAGE_KEY = "shorturl-theme";
const EMPTY_AUTH: AuthState = { user: null, tokens: null };

export default function Shortener() {
  const [theme, setTheme] = useState<Theme>("light");
  const [auth, setAuth] = useState<AuthState>(EMPTY_AUTH);
  const [input, setInput] = useState<string>("");
  const [phase, setPhase] = useState<Phase>("idle");
  const [result, setResult] = useState<ShortLink | null>(null);
  const [copied, setCopied] = useState<boolean>(false);
  const [showQR, setShowQR] = useState<boolean>(false);
  const [history, setHistory] = useState<ShortLink[]>([]);
  const [crunchText, setCrunchText] = useState<string>("");
  const [error, setError] = useState<ShortenError | null>(null);
  const inputRef = useRef<HTMLInputElement | null>(null);

  const dark = theme === "dark";
  const valid = isValidUrl(input);

  // Hydrate theme + auth from localStorage / system preference on mount.
  useEffect(() => {
    if (typeof window === "undefined") return;
    const stored = window.localStorage.getItem(THEME_STORAGE_KEY) as Theme | null;
    if (stored === "light" || stored === "dark") {
      setTheme(stored);
    } else if (window.matchMedia?.("(prefers-color-scheme: dark)").matches) {
      setTheme("dark");
    }
    setAuth(loadAuth());
  }, []);

  // Sync theme → DOM + localStorage.
  useEffect(() => {
    document.documentElement.dataset.theme = dark ? "dark" : "light";
    try {
      window.localStorage?.setItem(THEME_STORAGE_KEY, theme);
    } catch {
      /* private mode — fail silently */
    }
  }, [theme, dark]);

  // Persist auth changes through localStorage.
  const handleAuthChange = (next: AuthState) => {
    setAuth(next);
    saveAuth(next);
  };

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape" && phase === "done") reset();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [phase]);

  const runCrunchAnimation = (longUrl: string): Promise<void> =>
    new Promise<void>((resolve) => {
      let frame = 0;
      const totalFrames = 22;
      const startStr = longUrl.replace(/^https?:\/\//, "");
      const id = window.setInterval(() => {
        frame++;
        const progress = frame / totalFrames;
        const remaining = Math.max(10, Math.round(startStr.length * (1 - progress)));
        let str = startStr.slice(0, remaining);
        const scramble = Math.min(4, str.length);
        const head = str.slice(0, str.length - scramble);
        const tail = Array.from(
          { length: scramble },
          () => ALPHABET[Math.floor(Math.random() * ALPHABET.length)]
        ).join("");
        str = head + tail;
        setCrunchText(str);
        if (frame >= totalFrames) {
          window.clearInterval(id);
          resolve();
        }
      }, 38);
    });

  const shorten = async (): Promise<void> => {
    if (!valid || phase === "crunching") return;
    setPhase("crunching");
    setCopied(false);
    setShowQR(false);
    setError(null);

    const long = normalizeUrl(input);

    const [, apiResult] = await Promise.all([
      runCrunchAnimation(long),
      createShortLink(long, auth),
    ]);

    if (!apiResult.ok) {
      setError(apiResult.error);
      setPhase("idle");
      return;
    }

    const value = apiResult.value;
    const link: ShortLink = {
      short: stripScheme(value.shortUrl),
      long: value.originalUrl,
      slug: value.code,
      createdAt: Date.parse(value.createdAt) || Date.now(),
    };
    setResult(link);
    setHistory((h) => [link, ...h].slice(0, 4));
    setPhase("done");
  };

  const reset = (): void => {
    setPhase("idle");
    setResult(null);
    setInput("");
    setShowQR(false);
    setCopied(false);
    setError(null);
    inputRef.current?.focus();
  };

  const copyShort = (): void => {
    if (!result) return;
    navigator.clipboard?.writeText(`https://${result.short}`).catch(() => {});
    setCopied(true);
    window.setTimeout(() => setCopied(false), 1600);
  };

  const fillSample = (): void => {
    const sample = SAMPLE_URLS[Math.floor(Math.random() * SAMPLE_URLS.length)];
    setInput(sample);
    inputRef.current?.focus();
  };

  const errorMessage = formatError(error);

  return (
    <div className="page" data-phase={phase}>
      <header className="topbar">
        <div className="brand">
          <span className="brand-mark" aria-hidden="true">
            <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round">
              <path d="M9.5 14.5L14.5 9.5" />
              <path d="M11 6.5l1.5-1.5a4 4 0 015.5 5.5L16.5 12" />
              <path d="M13 17.5L11.5 19a4 4 0 01-5.5-5.5L7.5 12" />
            </svg>
          </span>
          <span className="brand-text">sh.rt</span>
          <span className="brand-divider">/</span>
          <span className="brand-sub">link compactor</span>
        </div>
        <nav className="topnav">
          <a href="#docs" onClick={(e) => e.preventDefault()}>docs</a>
          <a href="#api" onClick={(e) => e.preventDefault()}>api</a>
          <a href="#changelog" onClick={(e) => e.preventDefault()}>changelog</a>
          <span className="status"><span className="status-dot" /> all systems normal</span>
          <UserMenu state={auth} onChange={handleAuthChange} />
        </nav>
      </header>

      <main className="hero">
        <div className="hero-inner">
          <div className="hero-meta">
            <span className="meta-line">v4.2.1</span>
            <span className="meta-line">·</span>
            <span className="meta-line">{auth.user ? `signed in as ${auth.user.role}` : "no signup"}</span>
            <span className="meta-line">·</span>
            <span className="meta-line">redirects in &lt;30ms</span>
          </div>

          <h1 className="headline">
            Long links,<br />
            made <em>short</em>.
          </h1>
          <p className="subhead">
            Paste a URL. Get a tiny one. Built for engineers who&apos;d rather
            <span className="kbd">curl</span> than click.
          </p>

          <section className="shortener" data-phase={phase}>
            {phase !== "done" ? (
              <div className="form">
                <div className={`field ${(input && !valid) || error ? "field-error" : ""}`}>
                  <span className="field-prefix">https://</span>
                  <input
                    ref={inputRef}
                    type="text"
                    placeholder="paste a long url here"
                    value={input.replace(/^https?:\/\//i, "")}
                    onChange={(e) => { setInput(e.target.value); if (error) setError(null); }}
                    onKeyDown={(e) => { if (e.key === "Enter") void shorten(); }}
                    spellCheck={false}
                    autoCapitalize="off"
                    autoCorrect="off"
                    disabled={phase === "crunching"}
                  />
                  {!input && phase === "idle" && (
                    <button className="sample-btn" onClick={fillSample} type="button">
                      try sample ↵
                    </button>
                  )}
                </div>
                <button
                  className="primary"
                  onClick={() => void shorten()}
                  disabled={!valid || phase === "crunching"}
                >
                  {phase === "crunching" ? (
                    <span className="crunch">
                      <span className="crunch-pre">→ </span>
                      <span className="crunch-text">{crunchText || "compressing..."}</span>
                    </span>
                  ) : (
                    <>shorten <span className="enter-hint">↵</span></>
                  )}
                </button>
                {errorMessage && (
                  <div className="error-banner" role="alert">{errorMessage}</div>
                )}
              </div>
            ) : (
              result && (
                <div className="result">
                  <div className="result-row">
                    <div className="result-main">
                      <div className="result-label">short link</div>
                      <a className="result-short" href={`https://${result.short}`} onClick={(e) => e.preventDefault()}>
                        <span className="result-host">{stripHost(result.short)}/</span><span className="result-slug">{result.slug}</span>
                      </a>
                      <div className="result-long" title={result.long}>↳ {result.long}</div>
                    </div>
                    <div className="result-actions">
                      <button className={`pill ${copied ? "pill-ok" : ""}`} onClick={copyShort}>
                        {copied ? "copied ✓" : "copy"}
                      </button>
                      <button className="pill" onClick={() => setShowQR((s) => !s)}>
                        {showQR ? "hide qr" : "qr"}
                      </button>
                      <button className="pill pill-ghost" onClick={reset}>
                        new <span className="kbd-mini">esc</span>
                      </button>
                    </div>
                  </div>
                  {showQR && (
                    <div className="qr-panel">
                      <div className="qr-frame">
                        <GlyphQR seed={result.slug} size={132} dark={dark ? "#fafafa" : "#0a0a0a"} />
                      </div>
                      <div className="qr-meta">
                        <div className="qr-meta-label">scan</div>
                        <div className="qr-meta-val">{result.short}</div>
                        <div className="qr-meta-note">preview · 21×21 · png/svg export available via api</div>
                        <div className="qr-format-row">
                          <button className="chip">.png</button>
                          <button className="chip">.svg</button>
                          <button className="chip">.eps</button>
                        </div>
                      </div>
                    </div>
                  )}
                </div>
              )
            )}
          </section>

          {history.length > 0 && phase !== "crunching" && (
            <div className="history">
              <div className="history-label">— this session</div>
              <ul>
                {history.map((h, i) => (
                  <li key={h.slug + i}>
                    <span className="h-short">{h.short}</span>
                    <span className="h-arrow">←</span>
                    <span className="h-long">{h.long}</span>
                  </li>
                ))}
              </ul>
            </div>
          )}

          <div className="curl-demo">
            <div className="curl-label">or pipe it:</div>
            <pre className="curl-code">
<span className="c-comment"># shorten from your terminal</span>{"\n"}
<span className="c-cmd">$</span> curl -X POST sh.rt/api/links \{"\n"}
{"     "}-H <span className="c-str">&apos;Content-Type: application/json&apos;</span> \{"\n"}
{"     "}-d <span className="c-str">&apos;{`{`}&quot;originalUrl&quot;:&quot;https://your-very-long-url...&quot;{`}`}&apos;</span>
            </pre>
          </div>
        </div>
      </main>

      <footer className="foot">
        <div className="foot-l">
          <span>© 2026 sh.rt</span>
          <span className="foot-sep">·</span>
          <a href="#" onClick={(e) => e.preventDefault()}>terms</a>
          <a href="#" onClick={(e) => e.preventDefault()}>privacy</a>
          <a href="#" onClick={(e) => e.preventDefault()}>abuse</a>
          <a href="#" onClick={(e) => e.preventDefault()}>status</a>
        </div>
        <div className="foot-r">
          <a href="#" onClick={(e) => e.preventDefault()}>github</a>
          <a href="#" onClick={(e) => e.preventDefault()}>@shrt</a>
          <span className="foot-sep">·</span>
          <span className="foot-built">built on .net 9 · cf workers · neon · upstash</span>
        </div>
      </footer>

      <TweaksPanel theme={theme} onChange={setTheme} />
    </div>
  );
}

function stripHost(short: string): string {
  const slash = short.indexOf("/");
  return slash > 0 ? short.slice(0, slash) : short;
}

function formatError(error: ShortenError | null): string | null {
  if (!error) return null;
  switch (error.kind) {
    case "rate-limited":
      return `Slow down — try again in ${error.retryAfterSeconds}s. (${error.detail ?? "rate limit hit"})`;
    case "validation":
      return `That URL doesn't look right: ${error.detail}`;
    case "network":
      return `Couldn't reach the server. Is the API running? (${error.detail})`;
    case "server":
      return `Server returned ${error.status}: ${error.detail}`;
  }
}
