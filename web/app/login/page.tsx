"use client"; // runs in the browser, because it has a form and state

import { useRouter } from "next/navigation";
import { useState } from "react";
import { api } from "@/lib/api";

export default function LoginPage() {
  const router = useRouter();
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault(); // stop the browser reloading the page
    setBusy(true);
    setError("");

    const form = new FormData(event.currentTarget);

    try {
      const response = await api("/auth/login", "POST", {
        email: form.get("email"),
        password: form.get("password"),
      });

      if (response.ok) {
        router.replace("/");
        return;
      }

      setError(
        response.status === 401
          ? "Wrong email or password. After several tries the account locks for a few minutes."
          : "Something went wrong. Is the API running?"
      );
    } catch {
      setError("Cannot reach the server.");
    }

    setBusy(false);
  }

  return (
    <main>
      <h1>School Results</h1>
      <form onSubmit={handleSubmit}>
        <label>
          Email
          <input name="email" type="email" autoComplete="username" required />
        </label>
        <label>
          Password
          <input name="password" type="password" autoComplete="current-password" required />
        </label>
        {error && <p className="error" role="alert">{error}</p>}
        <button type="submit" disabled={busy}>
          {busy ? "Signing in..." : "Sign in"}
        </button>
      </form>
    </main>
  );
}
