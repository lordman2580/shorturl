"use client";

import { useEffect, useRef, useState } from "react";
import type { AuthState } from "@/lib/types";
import { signOutAndForget } from "@/lib/auth";
import SignInModal from "./SignInModal";

type Props = {
  state: AuthState;
  onChange: (state: AuthState) => void;
};

export default function UserMenu({ state, onChange }: Props) {
  const [open, setOpen] = useState(false);
  const [signinOpen, setSigninOpen] = useState(false);
  const ref = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    const onClick = (e: MouseEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    window.addEventListener("mousedown", onClick);
    return () => window.removeEventListener("mousedown", onClick);
  }, []);

  const handleSignIn = (next: AuthState) => {
    onChange(next);
    setSigninOpen(false);
    setOpen(false);
  };

  const handleSignOut = async () => {
    setOpen(false);
    await signOutAndForget(state);
    onChange({ user: null, tokens: null });
  };

  if (!state.user) {
    return (
      <>
        <button className="user-signin" onClick={() => setSigninOpen(true)}>
          sign in <span className="enter-hint">↵</span>
        </button>
        {signinOpen && (
          <SignInModal onClose={() => setSigninOpen(false)} onSignIn={handleSignIn} />
        )}
      </>
    );
  }

  const { user } = state;

  return (
    <>
      <div className="user-menu" ref={ref}>
        <button
          className="user-trigger"
          onClick={() => setOpen((o) => !o)}
          aria-haspopup="menu"
          aria-expanded={open}
        >
          <span className="user-avatar" aria-hidden="true">{user.avatar}</span>
          <span className="user-handle">{user.name.toLowerCase().replace(/\s+/g, ".")}</span>
          <svg className="user-caret" width="10" height="10" viewBox="0 0 10 10" aria-hidden="true">
            <path
              d="M2 4l3 3 3-3"
              stroke="currentColor"
              strokeWidth="1.4"
              fill="none"
              strokeLinecap="round"
              strokeLinejoin="round"
            />
          </svg>
        </button>
        {open && (
          <div className="user-pop" role="menu">
            <div className="user-pop-head">
              <div className="user-avatar user-avatar-lg" aria-hidden="true">{user.avatar}</div>
              <div>
                <div className="user-pop-name">{user.name}</div>
                <div className="user-pop-mail">{user.mail}</div>
              </div>
            </div>
            <a className="user-pop-item" href="#" onClick={(e) => e.preventDefault()}>
              dashboard
            </a>
            <a className="user-pop-item" href="#" onClick={(e) => e.preventDefault()}>
              settings
            </a>
            <button
              className="user-pop-item"
              onClick={() => {
                setOpen(false);
                setSigninOpen(true);
              }}
            >
              switch account
            </button>
            <div className="user-pop-sep" />
            <button
              className="user-pop-item user-pop-out"
              onClick={() => void handleSignOut()}
            >
              sign out
            </button>
          </div>
        )}
      </div>
      {signinOpen && (
        <SignInModal onClose={() => setSigninOpen(false)} onSignIn={handleSignIn} />
      )}
    </>
  );
}
