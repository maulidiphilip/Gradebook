"use client";

import Link from "next/link";
import { useState } from "react";
import { useRouter } from "next/navigation";
import { api } from "@/lib/api";

export default function PasswordPage() {
  const router = useRouter();
  const [message, setMessage] = useState("");
  const [busy, setBusy] = useState(false);

  async function change(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);

    // Typing it twice catches spelling mistakes
    if (data.get("newPassword") !== data.get("repeat")) {
      setMessage("The two new passwords do not match.");
      return;
    }

    setBusy(true);
    setMessage("");

    try {
      const response = await api("/auth/change-password", "POST", {
        currentPassword: data.get("currentPassword"),
        newPassword: data.get("newPassword"),
      });

      if (response.status === 401) return router.replace("/login");

      if (response.ok) {
        form.reset();
        setMessage("Password changed.");
      } else {
        const body = await response.json().catch(() => null);
        setMessage(body?.errors?.join(" ") ?? "Could not change the password.");
      }
    } catch {
      setMessage("Cannot reach the server.");
    }
    setBusy(false);
  }

  return (
    <main>
      <p><Link href="/">Back</Link></p>
      <h1>Change password</h1>
      <form onSubmit={change}>
        <label>
          Current password
          <input name="currentPassword" type="password" autoComplete="current-password" required />
        </label>
        <label>
          New password (10+ characters with upper case, lower case, a number and a symbol)
          <input name="newPassword" type="password" autoComplete="new-password" minLength={10} required />
        </label>
        <label>
          New password again
          <input name="repeat" type="password" autoComplete="new-password" minLength={10} required />
        </label>
        {message && <p role="status">{message}</p>}
        <button type="submit" disabled={busy}>{busy ? "Saving..." : "Change password"}</button>
      </form>
    </main>
  );
}
