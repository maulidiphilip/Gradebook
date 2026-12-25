"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { api } from "@/lib/api";

type Sheet = { className: string; subject: string };
type Options = {
  year: string;
  term: number;
  isAdmin: boolean;
  classes: string[];
  sheets: Sheet[];
};
type Row = { studentId: number; name: string; score: number | null };

// Step 1: choose a class and subject. Step 2: the MarkSheet below.
export default function MarksPage() {
  const router = useRouter();
  const [options, setOptions] = useState<Options | null>(null);
  const [selected, setSelected] = useState<Sheet | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    api("/marksheets")
      .then(async (response) => {
        if (response.status === 401) router.replace("/login");
        else if (response.ok) setOptions(await response.json());
        else setError("Something went wrong. Is the API running?");
      })
      .catch(() => setError("Cannot reach the server."));
  }, [router]);

  function openAdminSheet(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const subject = String(form.get("subject")).trim();
    if (subject) setSelected({ className: String(form.get("className")), subject });
  }

  if (!options) return <main>{error || "Loading..."}</main>;

  return (
    <main className="wide">
      <p><Link href="/">Back</Link></p>
      <h1>Enter marks</h1>
      <p>Term {options.term}, {options.year}</p>

      {options.isAdmin ? (
        <form onSubmit={openAdminSheet}>
          <label>
            Class
            <select name="className" required>
              {options.classes.map((name) => <option key={name}>{name}</option>)}
            </select>
          </label>
          <label>
            Subject (spell it the same way every time)
            <input name="subject" maxLength={50} required />
          </label>
          <button type="submit">Open</button>
        </form>
      ) : options.sheets.length === 0 ? (
        <p>You have no classes yet. Ask the admin to assign you one.</p>
      ) : (
        <label>
          Class and subject
          <select
            defaultValue=""
            onChange={(e) => setSelected(options.sheets[Number(e.target.value)])}
          >
            <option value="" disabled>Choose...</option>
            {options.sheets.map((sheet, i) => (
              <option key={i} value={i}>{sheet.className} - {sheet.subject}</option>
            ))}
          </select>
        </label>
      )}

      {/* "key" gives each class and subject a fresh sheet */}
      {selected && (
        <MarkSheet key={`${selected.className}|${selected.subject}`} sheet={selected} />
      )}
    </main>
  );
}

// The list of students with one score box each
function MarkSheet({ sheet }: { sheet: Sheet }) {
  const router = useRouter();
  const [rows, setRows] = useState<Row[] | null>(null);
  const [typed, setTyped] = useState<Record<number, string>>({}); // unsaved input
  const [message, setMessage] = useState("");
  const [busy, setBusy] = useState(false);

  const subject = encodeURIComponent(sheet.subject);

  useEffect(() => {
    api(`/classes/${encodeURIComponent(sheet.className)}/marks/${subject}`)
      .then(async (response) => {
        if (response.status === 401) router.replace("/login");
        else if (response.ok) setRows(await response.json());
        else setMessage("You cannot open this mark sheet.");
      })
      .catch(() => setMessage("Cannot reach the server."));
  }, [sheet, subject, router]);

  async function save(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    setMessage("");

    let saved = 0;
    const failed: string[] = [];
    const remaining = { ...typed };

    for (const row of rows ?? []) {
      const text = typed[row.studentId];
      if (text === undefined || text === "") continue; // not changed

      const score = Number(text);
      try {
        const response = await api(
          `/students/${row.studentId}/marks/${subject}`, "PUT", { score });

        if (response.status === 401) return router.replace("/login");
        if (!response.ok) { failed.push(row.name); continue; }

        saved++;
        delete remaining[row.studentId];
        setRows((current) => current!.map((r) =>
          r.studentId === row.studentId ? { ...r, score } : r));
      } catch {
        failed.push(row.name);
      }
    }

    setTyped(remaining);
    setMessage(`Saved ${saved}.` + (failed.length ? ` Not saved: ${failed.join(", ")}` : ""));
    setBusy(false);
  }

  if (!rows) return <p>{message || "Loading..."}</p>;
  if (rows.length === 0) return <p>No students in this class.</p>;

  return (
    <form onSubmit={save}>
      <h2>{sheet.className} - {sheet.subject}</h2>
      <table>
        <thead>
          <tr><th>Student</th><th>Score (0-100)</th></tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.studentId}>
              <td>{row.name}</td>
              <td>
                <input
                  type="number" min={0} max={100} step={1}
                  aria-label={`Score for ${row.name}`}
                  value={typed[row.studentId] ?? row.score ?? ""}
                  onChange={(e) => setTyped({ ...typed, [row.studentId]: e.target.value })}
                  disabled={busy}
                />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {message && <p role="status">{message}</p>}
      <button type="submit" disabled={busy}>{busy ? "Saving..." : "Save marks"}</button>
    </form>
  );
}
