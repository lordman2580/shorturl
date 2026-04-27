"use client";

import { useEffect, useState } from "react";
import type { Theme } from "@/lib/types";

type Props = {
  theme: Theme;
  onChange: (t: Theme) => void;
};

export default function TweaksPanel({ theme, onChange }: Props) {
  const [open, setOpen] = useState(false);
  const [available, setAvailable] = useState(false);

  useEffect(() => {
    const onMessage = (e: MessageEvent) => {
      const data = e.data as { type?: string } | null;
      if (!data || typeof data !== "object") return;
      if (data.type === "__activate_edit_mode") setOpen(true);
      if (data.type === "__deactivate_edit_mode") setOpen(false);
    };
    window.addEventListener("message", onMessage);
    setAvailable(true);
    try {
      window.parent?.postMessage({ type: "__edit_mode_available" }, "*");
    } catch {
      /* noop */
    }
    return () => window.removeEventListener("message", onMessage);
  }, []);

  const close = () => {
    setOpen(false);
    try {
      window.parent?.postMessage({ type: "__edit_mode_dismissed" }, "*");
    } catch {
      /* noop */
    }
  };

  if (!available) return null;

  return (
    <>
      {!open && (
        <button
          type="button"
          className="tweaks-fab"
          onClick={() => setOpen(true)}
          aria-label="Open tweaks"
        >
          tweaks
        </button>
      )}
      {open && (
        <aside className="tweaks-panel" role="dialog" aria-label="Tweaks">
          <header className="tweaks-head">
            <span className="tweaks-title">Tweaks</span>
            <button
              type="button"
              className="tweaks-close"
              onClick={close}
              aria-label="Close tweaks"
            >
              ×
            </button>
          </header>
          <section className="tweaks-section">
            <div className="tweaks-section-title">appearance</div>
            <div className="tweaks-row">
              <span className="tweaks-label">theme</span>
              <div className="tweaks-segment" role="radiogroup" aria-label="theme">
                {(["light", "dark"] as Theme[]).map((t) => (
                  <button
                    key={t}
                    type="button"
                    role="radio"
                    aria-checked={theme === t}
                    className={`seg ${theme === t ? "seg-on" : ""}`}
                    onClick={() => onChange(t)}
                  >
                    {t}
                  </button>
                ))}
              </div>
            </div>
          </section>
        </aside>
      )}
    </>
  );
}
