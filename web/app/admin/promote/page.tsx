"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { useAdmin } from "@/lib/useAdmin";

type Options = { year: string; classes: string[] };

// "2026/27" becomes "2027/28"
function nextYear(year: string) {
  const start = Number(year.slice(0, 4)) + 1;
  return `${start}/${String((start + 1) % 100).padStart(2, "0")}`;
}

export default function PromotePage() {
  const { send, message, setMessage } = useAdmin();
  const [options, setOptions] = useState<Options | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    send("/marksheets").then(async (r) => r && setOptions(await r.json()));
  }, [send]);

  async function promote(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const from = String(data.get("fromClass")).trim().toUpperCase();
    const toClass = String(data.get("toClass")).trim().toUpperCase();
    const fromYear = String(data.get("fromYear"));
    const toYear = String(data.get("toYear"));

    // There is no undo button, so ask first
    if (!window.confirm(`Move ${from} (${fromYear}) to ${toClass} (${toYear})?`)) return;

    setBusy(true);
    setMessage("");

    const response = await send(`/classes/${encodeURIComponent(from)}/promote`, "POST",
      { fromYear, toYear, toClass });

    if (response) {
      const { moved } = await response.json();
      setMessage(moved === 0
        ? `Nobody was moved. ${from} is empty, or its students already have a class for ${toYear}.`
        : `Moved ${moved} student(s) from ${from} to ${toClass}.`);
    }
    setBusy(false);
  }

  if (!options) return <main>{message || "Loading..."}</main>;

  return (
    <main>
      <p><Link href="/">Back</Link></p>
      <h1>Promote a class</h1>
      <p>Old marks and results stay with the old class.</p>

      <form onSubmit={promote}>
        <label>
          From class
          <input name="fromClass" list="classes" maxLength={10} required />
          <datalist id="classes">
            {options.classes.map((name) => <option key={name} value={name} />)}
          </datalist>
        </label>
        <label>
          From year
          <input name="fromYear" defaultValue={options.year} pattern="\d{4}/\d{2}" required />
        </label>
        <label>To class<input name="toClass" maxLength={10} required /></label>
        <label>
          To year
          <input name="toYear" defaultValue={nextYear(options.year)} pattern="\d{4}/\d{2}" required />
        </label>
        {message && <p role="status">{message}</p>}
        <button type="submit" disabled={busy}>{busy ? "Moving..." : "Promote class"}</button>
      </form>
    </main>
  );
}
