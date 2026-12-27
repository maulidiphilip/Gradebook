"use client";

// Mark entry: pick a class and subject, type scores, save.
import { useSearchParams } from "next/navigation";
import { Suspense, useEffect, useState } from "react";
import { messageOf, request, type MarkRow, type Sheet, type Student } from "@/lib/api";
import { useSession } from "@/components/shell";
import { Empty, Loading, PageHeader, Progress, useToast } from "@/components/ui";

export default function MarksPage() {
  // useSearchParams needs a Suspense boundary around it
  return <Suspense fallback={<Loading />}><Marks /></Suspense>;
}

function Marks() {
  const { options, isAdmin } = useSession();
  const params = useSearchParams(); // links from Home pre-select a sheet
  const [className, setClassName] = useState(params.get("class") ?? "");
  const [subject, setSubject] = useState(params.get("subject") ?? "");
  const [open, setOpen] = useState<Sheet | null>(
    params.get("class") && params.get("subject")
      ? { className: params.get("class")!, subject: params.get("subject")! }
      : null);
  const [known, setKnown] = useState<string[]>([]);
  const { setUnsaved } = useSession();

  // Suggest subjects already in use, to avoid spelling the same one two ways
  useEffect(() => {
    if (!isAdmin) return;
    request<Student[]>("/students")
      .then((list) => setKnown([...new Set(list.flatMap((s) => Object.keys(s.marks)))].sort()))
      .catch(() => {});
  }, [isAdmin]);

  function choose(sheet: Sheet) {
    setUnsaved(false);
    setOpen(sheet);
  }

  return (
    <>
      <PageHeader title="Enter marks"
        help="Choose a class and subject. Type each score out of 100, then press Save." />

      {isAdmin ? (
        <form className="card toolbar" onSubmit={(e) => {
          e.preventDefault();
          choose({ className, subject: subject.trim() });
        }}>
          <label>Class
            <select value={className} onChange={(e) => setClassName(e.target.value)} required>
              <option value="">Choose a class</option>
              {options.classes.map((c) => <option key={c}>{c}</option>)}
            </select>
          </label>
          <label>Subject
            <input value={subject} onChange={(e) => setSubject(e.target.value)}
              list="subjects" placeholder="e.g. Maths" maxLength={50} required />
            <datalist id="subjects">{known.map((s) => <option key={s} value={s} />)}</datalist>
          </label>
          <button className="btn">Open mark sheet</button>
        </form>
      ) : (
        <div className="chips">
          {options.sheets.map((sheet, i) => (
            <button key={i}
              className={open?.className === sheet.className && open.subject === sheet.subject ? "chip active" : "chip"}
              onClick={() => choose(sheet)}>
              {sheet.subject} · {sheet.className}
            </button>
          ))}
        </div>
      )}

      {open
        ? <MarkSheet key={`${open.className}|${open.subject}`} sheet={open} />
        : <Empty title="No mark sheet open">
            {!isAdmin && options.sheets.length === 0
              ? "You have no classes yet. Ask the administrator."
              : "Choose one above to begin."}
          </Empty>}
    </>
  );
}

function MarkSheet({ sheet }: { sheet: Sheet }) {
  const { setUnsaved } = useSession();
  const toast = useToast();
  const [rows, setRows] = useState<MarkRow[] | null>(null);
  const [typed, setTyped] = useState<Record<number, string>>({}); // not saved yet
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const subject = encodeURIComponent(sheet.subject);
  const changes = Object.keys(typed).length;

  useEffect(() => {
    request<MarkRow[]>(`/classes/${encodeURIComponent(sheet.className)}/marks/${subject}`)
      .then(setRows)
      .catch((e) => setError(messageOf(e)));
  }, [sheet, subject]);

  // Also warn if the tab is closed or refreshed with unsaved marks
  useEffect(() => {
    setUnsaved(changes > 0);
    if (changes === 0) return;
    const warn = (e: BeforeUnloadEvent) => e.preventDefault();
    window.addEventListener("beforeunload", warn);
    return () => window.removeEventListener("beforeunload", warn);
  }, [changes, setUnsaved]);

  function type(row: MarkRow, value: string) {
    setTyped((all) => {
      const next = { ...all };
      // An empty box, or the saved score again, is not a change
      if (value === "" || Number(value) === row.score) delete next[row.studentId];
      else next[row.studentId] = value;
      return next;
    });
  }

  // Pressing Enter jumps to the next student instead of saving
  function nextOnEnter(event: React.KeyboardEvent<HTMLInputElement>) {
    if (event.key !== "Enter") return;
    event.preventDefault();
    const boxes = [...document.querySelectorAll<HTMLInputElement>("input.score")];
    boxes[boxes.indexOf(event.currentTarget) + 1]?.focus();
  }

  async function save(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    let saved = 0;
    const failed: string[] = [];

    for (const row of rows ?? []) {
      const text = typed[row.studentId];
      if (text === undefined) continue;
      try {
        const score = Number(text);
        await request(`/students/${row.studentId}/marks/${subject}`, "PUT", { score });
        saved++;
        setRows((all) => all!.map((r) => r.studentId === row.studentId ? { ...r, score } : r));
        setTyped((all) => { const next = { ...all }; delete next[row.studentId]; return next; });
      } catch {
        failed.push(row.name);
      }
    }

    if (saved) toast(`Saved ${saved} mark${saved === 1 ? "" : "s"}.`);
    if (failed.length) toast(`Not saved: ${failed.join(", ")}`, true);
    setBusy(false);
  }

  if (error) return <Empty title="Could not open this sheet">{error}</Empty>;
  if (!rows) return <Loading />;
  if (rows.length === 0) return <Empty title="No students in this class" />;

  return (
    <form className="card" onSubmit={save}>
      <div className="card-head">
        <h2>{sheet.subject} · Class {sheet.className}</h2>
        <Progress done={rows.filter((r) => r.score !== null).length} total={rows.length} />
      </div>
      <table>
        <thead><tr><th>Student</th><th>Score out of 100</th></tr></thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.studentId} className={row.studentId in typed ? "changed" : ""}>
              <td>{row.name}</td>
              <td>
                <input className="score" type="number" min={0} max={100} step={1} inputMode="numeric"
                  aria-label={`Score for ${row.name}`} placeholder="-"
                  value={typed[row.studentId] ?? row.score ?? ""}
                  onChange={(e) => type(row, e.target.value)}
                  onKeyDown={nextOnEnter} disabled={busy} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <div className="savebar">
        <span>{changes ? `${changes} unsaved change${changes === 1 ? "" : "s"}` : "Everything is saved"}</span>
        <button className="btn" disabled={busy || changes === 0}>{busy ? "Saving..." : "Save marks"}</button>
      </div>
    </form>
  );
}
