"use client";

// End of year: move a whole class up, after showing who will move.
import { useEffect, useState } from "react";
import { messageOf, request, type Student } from "@/lib/api";
import { useSession } from "@/components/shell";
import { Modal, PageHeader, useToast } from "@/components/ui";

// "2026/27" becomes "2027/28"
function nextYear(year: string) {
  const start = Number(year.slice(0, 4)) + 1;
  return `${start}/${String((start + 1) % 100).padStart(2, "0")}`;
}

export default function PromotePage() {
  const { options } = useSession();
  const toast = useToast();
  const [students, setStudents] = useState<Student[]>([]);
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);

  const toYear = nextYear(options.year);
  const moving = students.filter((s) => s.className === from);

  useEffect(() => {
    request<Student[]>("/students").then(setStudents).catch((e) => toast(messageOf(e), true));
  }, [toast]);

  async function promote() {
    setBusy(true);
    try {
      const { moved } = await request<{ moved: number }>(
        `/classes/${encodeURIComponent(from)}/promote`, "POST",
        { fromYear: options.year, toYear, toClass: to });
      toast(moved ? `Moved ${moved} student(s) to ${to.toUpperCase()}.`
                  : "Nobody moved: they already have a class for next year.");
      setConfirming(false);
    } catch (e) { toast(messageOf(e), true); }
    setBusy(false);
  }

  return (
    <>
      <PageHeader title="End of year"
        help={`Move each class from ${options.year} to ${toYear}. Old results are kept.`} />

      <form className="card toolbar" onSubmit={(e) => { e.preventDefault(); setConfirming(true); }}>
        <label>Class now
          <select value={from} onChange={(e) => setFrom(e.target.value)} required>
            <option value="">Choose a class</option>
            {options.classes.map((c) => <option key={c}>{c}</option>)}
          </select>
        </label>
        <label>Class next year
          <input value={to} onChange={(e) => setTo(e.target.value)} maxLength={10} placeholder="e.g. 3A" required />
        </label>
        <button className="btn" disabled={moving.length === 0}>Review and move</button>
      </form>

      {from && (
        <section className="card">
          <h2>{moving.length} student(s) in {from}</h2>
          <ul className="names">{moving.map((s) => <li key={s.id}>{s.name}</li>)}</ul>
        </section>
      )}

      {confirming && (
        <Modal title="Please check" onClose={() => setConfirming(false)}>
          <p>Move <b>{moving.length} student(s)</b> from <b>{from}</b> to <b>{to.toUpperCase()}</b> for {toYear}?</p>
          <p>There is no undo button.</p>
          <button className="btn" onClick={promote} disabled={busy}>{busy ? "Moving..." : "Yes, move them"}</button>
        </Modal>
      )}
    </>
  );
}
