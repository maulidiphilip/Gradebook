"use client";

import { useState } from "react";
import { api } from "@/lib/api";

export default function LoginPage() {
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [show, setShow] = useState(false);

  async function signIn(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = Object.fromEntries(new FormData(event.currentTarget));
    setBusy(true);
    setError("");
    try {
      const response = await api("/auth/login", "POST", data);
      if (response.ok) return window.location.assign("/");
      setError(response.status === 401
        ? "Wrong email or password. After several tries the account locks for a few minutes."
        : response.status === 429
          ? "Too many tries. Wait a minute and try again."
          : "Something went wrong. Please try again.");
    } catch {
      setError("Cannot reach the server.");
    }
    setBusy(false);
  }

  return (
    <div className="login">
      <section className="hero">
        <div className="brand"><span>SR</span> School Results</div>
        <h1>Marks, positions and report cards in one place.</h1>
        <p>Teachers enter scores. The school gets rankings and printable report cards.</p>
      </section>
      <section className="signin">
        <form onSubmit={signIn}>
          <h2>Sign in</h2>
          <label>Email<input name="email" type="email" autoComplete="username" required autoFocus /></label>
          <label>Password<input name="password" type={show ? "text" : "password"} autoComplete="current-password" required /></label>
          <label className="check"><input type="checkbox" checked={show} onChange={(e) => setShow(e.target.checked)} /> Show password</label>
          {error && <p className="error" role="alert">{error}</p>}
          <button className="btn" disabled={busy}>{busy ? "Signing in..." : "Sign in"}</button>
          <small>Forgot your password? Ask your school administrator.</small>
        </form>
      </section>
    </div>
  );
}
