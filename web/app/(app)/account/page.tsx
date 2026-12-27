"use client";

import { useState } from "react";
import { messageOf, request } from "@/lib/api";
import { PageHeader, useToast } from "@/components/ui";

export default function AccountPage() {
  const toast = useToast();
  const [password, setPassword] = useState("");
  const [repeat, setRepeat] = useState("");
  const [busy, setBusy] = useState(false);

  // Shown as a checklist that ticks off while typing
  const rules = [
    ["At least 10 characters", password.length >= 10],
    ["An upper case and a lower case letter", /[A-Z]/.test(password) && /[a-z]/.test(password)],
    ["A number", /\d/.test(password)],
    ["A symbol, such as - or !", /[^A-Za-z0-9]/.test(password)],
    ["Both new passwords match", password !== "" && password === repeat],
  ] as const;

  async function change(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const currentPassword = new FormData(form).get("currentPassword");
    setBusy(true);
    try {
      await request("/auth/change-password", "POST", { currentPassword, newPassword: password });
      toast("Your password was changed.");
      form.reset();
      setPassword("");
      setRepeat("");
    } catch (e) { toast(messageOf(e), true); }
    setBusy(false);
  }

  return (
    <>
      <PageHeader title="My password" help="Choose a password only you know." />
      <form className="card narrow" onSubmit={change}>
        <label>Current password<input name="currentPassword" type="password" autoComplete="current-password" required /></label>
        <label>New password
          <input type="password" autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)} required />
        </label>
        <label>New password again
          <input type="password" autoComplete="new-password" value={repeat} onChange={(e) => setRepeat(e.target.value)} required />
        </label>
        <ul className="rules">
          {rules.map(([text, ok]) => <li key={text} className={ok ? "ok" : ""}>{ok ? "✓" : "○"} {text}</li>)}
        </ul>
        <button className="btn" disabled={busy || rules.some(([, ok]) => !ok)}>Change password</button>
      </form>
    </>
  );
}
