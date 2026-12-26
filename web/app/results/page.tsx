"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { api } from "@/lib/api";

type Options = {
  year: string;
  term: number;
  isAdmin: boolean;
  classes: string[];
  sheets: { className: string; subject: string }[];
};
type Result = {
  position: number | null;
  studentId: number;
  name: string;
  average: number | null;
  grade: string | null;
};
type Shown = { className: string; year: string; term: string; rows: Result[] };

export default function ResultsPage() {
  const router = useRouter();
  const [options, setOptions] = useState<Options | null>(null);
  const [shown, setShown] = useState<Shown | null>(null);
  const [message, setMessage] = useState("");
  const [busy, setBusy] = useState(false);

  // Gives us the current term and the classes this user works with
  useEffect(() => {
    api("/marksheets")
      .then(async (response) => {
        if (response.status === 401) router.replace("/login");
        else if (response.ok) setOptions(await response.json());
        else setMessage("Something went wrong. Is the API running?");
      })
      .catch(() => setMessage("Cannot reach the server."));
  }, [router]);

  async function show(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const className = String(form.get("className")).trim().toUpperCase();
    const year = String(form.get("year")).trim();
    const term = String(form.get("term"));

    setBusy(true);
    setMessage("");
    setShown(null);

    try {
      const query = new URLSearchParams({ year, term });
      const response = await api(`/classes/${encodeURIComponent(className)}/results?${query}`);

      if (response.status === 401) return router.replace("/login");

      if (response.ok) setShown({ className, year, term, rows: await response.json() });
      else if (response.status === 403) setMessage("You do not teach that class in that year.");
      else if (response.status === 400) setMessage("Year must look like 2026/27.");
      else setMessage("Something went wrong.");
    } catch {
      setMessage("Cannot reach the server.");
    }
    setBusy(false);
  }

  if (!options) return <main>{message || "Loading..."}</main>;

  // Admin: every class. Teacher: their own, without repeats.
  const classes = options.isAdmin
    ? options.classes
    : [...new Set(options.sheets.map((sheet) => sheet.className))];

  return (
    <main className="wide">
      <p><Link href="/">Back</Link></p>
      <h1>Class results</h1>

      <form onSubmit={show}>
        <label>
          Class
          <input name="className" list="classes" maxLength={10} required />
          <datalist id="classes">
            {classes.map((name) => <option key={name} value={name} />)}
          </datalist>
        </label>
        <label>
          School year
          <input name="year" defaultValue={options.year} pattern="\d{4}/\d{2}" required />
        </label>
        <label>
          Term
          <select name="term" defaultValue={options.term}>
            <option value="1">Term 1</option>
            <option value="2">Term 2</option>
            <option value="3">Term 3</option>
          </select>
        </label>
        <button type="submit" disabled={busy}>{busy ? "Loading..." : "Show results"}</button>
      </form>

      {message && <p className="error" role="alert">{message}</p>}
      {shown && <ResultsTable shown={shown} isAdmin={options.isAdmin} />}
    </main>
  );
}

function ResultsTable({ shown, isAdmin }: { shown: Shown; isAdmin: boolean }) {
  const { className, year, term, rows } = shown;
  const query = new URLSearchParams({ year, term }).toString();

  if (rows.length === 0) return <p>No students were in {className} that year.</p>;

  return (
    <>
      <h2>{className}: Term {term}, {year}</h2>
      <table>
        <thead>
          <tr>
            <th>Position</th><th>Student</th><th>Average</th><th>Grade</th>
            {isAdmin && <th>Report card</th>}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.studentId}>
              <td>{row.position ?? "-"}</td>
              <td>{row.name}</td>
              <td>{row.average?.toFixed(1) ?? "No marks"}</td>
              <td>{row.grade ?? "-"}</td>
              {isAdmin && (
                <td>
                  {/* a normal link: the browser downloads the PDF */}
                  <a href={`/api/students/${row.studentId}/report-card?${query}`}>Download</a>
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
      {isAdmin && (
        <p>
          <a href={`/api/classes/${encodeURIComponent(className)}/report-cards?${query}`}>
            Download all report cards
          </a>
        </p>
      )}
    </>
  );
}
