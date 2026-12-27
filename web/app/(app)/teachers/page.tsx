"use client";

import { useCallback, useEffect, useState } from "react";
import { messageOf, request, type Assignment, type Teacher } from "@/lib/api";
import { useSession } from "@/components/shell";
import { Icon } from "@/components/icons";
import { Empty, Loading, Modal, PageHeader, useToast } from "@/components/ui";

// Which pop-up is open
type Popup =
  | { kind: "add" }
  | { kind: "assign" | "reset" | "delete"; teacher: Teacher }
  | { kind: "remove"; teacher: Teacher; assignment: Assignment };

// A strong first password, so nobody has to invent one
function makePassword() {
  const bytes = crypto.getRandomValues(new Uint8Array(8));
  return "Sr-" + [...bytes].map((b) => b.toString(16).padStart(2, "0")).join("") + "7";
}

export default function TeachersPage() {
  const { options } = useSession();
  const toast = useToast();
  const [teachers, setTeachers] = useState<Teacher[] | null>(null);
  const [popup, setPopup] = useState<Popup | null>(null);
  const [password, setPassword] = useState("");

  const load = useCallback(() => {
    request<Teacher[]>("/teachers").then(setTeachers).catch((e) => toast(messageOf(e), true));
  }, [toast]);
  useEffect(load, [load]);

  function openWithPassword(next: Popup) {
    setPassword(makePassword());
    setPopup(next);
  }

  // Shared by all the forms: run, close, say what happened, reload
  async function run(action: () => Promise<unknown>, done: string) {
    try {
      await action();
      toast(done);
      setPopup(null);
      load();
    } catch (e) { toast(messageOf(e), true); }
  }

  const formData = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    return Object.fromEntries(new FormData(event.currentTarget));
  };

  const passwordField = (name: string) => (
    <label>Password (give this to the teacher)
      <input name={name} value={password} onChange={(e) => setPassword(e.target.value)} minLength={10} required />
      <button type="button" className="btn ghost" onClick={() =>
        navigator.clipboard.writeText(password).then(() => toast("Password copied."))}>Copy</button>
    </label>
  );

  return (
    <>
      <PageHeader title="Teachers" help="Add teachers and choose what each one teaches.">
        <button className="btn" onClick={() => openWithPassword({ kind: "add" })}>
          <Icon name="plus" size={18} /> Add teacher
        </button>
      </PageHeader>

      {!teachers ? <Loading /> : teachers.length === 0 ? (
        <Empty title="No teachers yet">Press Add teacher to begin.</Empty>
      ) : (
        <div className="grid">
          {teachers.map((teacher) => (
            <article key={teacher.id} className="card">
              <h2 className="email">{teacher.email}</h2>
              <div className="chips">
                {teacher.assignments.length === 0 && <span>No classes yet</span>}
                {teacher.assignments.map((a) => (
                  <button key={a.id} className="chip" title="Remove this class"
                    onClick={() => setPopup({ kind: "remove", teacher, assignment: a })}>
                    {a.subject} · {a.className} · {a.year} ✕
                  </button>
                ))}
              </div>
              <div className="actions">
                <button className="btn" onClick={() => setPopup({ kind: "assign", teacher })}>Give a class</button>
                <button className="btn ghost" onClick={() => openWithPassword({ kind: "reset", teacher })}>Reset password</button>
                <button className="btn ghost" onClick={() => setPopup({ kind: "delete", teacher })}>Remove teacher</button>
              </div>
            </article>
          ))}
        </div>
      )}

      {popup?.kind === "add" && (
        <Modal title="Add a teacher" onClose={() => setPopup(null)}>
          <form onSubmit={(e) => { const body = formData(e); run(() => request("/teachers", "POST", body), "Teacher added."); }}>
            <label>Email<input name="email" type="email" required autoFocus /></label>
            {passwordField("password")}
            <button className="btn">Save teacher</button>
          </form>
        </Modal>
      )}

      {popup?.kind === "assign" && (
        <Modal title="Give a class" onClose={() => setPopup(null)}>
          <form onSubmit={(e) => { const body = formData(e); run(() => request(`/teachers/${popup.teacher.id}/assignments`, "POST", body), "Class given."); }}>
            <p>{popup.teacher.email}</p>
            <label>Class<input name="className" maxLength={10} list="classes" required autoFocus /></label>
            <datalist id="classes">{options.classes.map((c) => <option key={c} value={c} />)}</datalist>
            <label>Subject<input name="subject" maxLength={50} placeholder="e.g. Maths" required /></label>
            <label>School year<input name="year" defaultValue={options.year} pattern="\d{4}/\d{2}" required /></label>
            <button className="btn">Save</button>
          </form>
        </Modal>
      )}

      {popup?.kind === "reset" && (
        <Modal title="Reset password" onClose={() => setPopup(null)}>
          <form onSubmit={(e) => { const body = formData(e); run(() => request(`/teachers/${popup.teacher.id}/reset-password`, "POST", body), "Password reset."); }}>
            <p>{popup.teacher.email}</p>
            {passwordField("newPassword")}
            <button className="btn">Set new password</button>
          </form>
        </Modal>
      )}

      {popup?.kind === "delete" && (
        <Modal title="Remove this teacher?" onClose={() => setPopup(null)}>
          <p>{popup.teacher.email} will no longer be able to sign in. Marks they entered are kept.</p>
          <button className="btn danger" onClick={() => run(
            () => request(`/teachers/${popup.teacher.id}`, "DELETE"), "Teacher removed.")}>
            Remove teacher
          </button>
        </Modal>
      )}

      {popup?.kind === "remove" && (
        <Modal title="Remove this class?" onClose={() => setPopup(null)}>
          <p>{popup.teacher.email} will no longer enter {popup.assignment.subject} marks for {popup.assignment.className}. Marks already saved are kept.</p>
          <button className="btn danger" onClick={() => run(
            () => request(`/teachers/${popup.teacher.id}/assignments/${popup.assignment.id}`, "DELETE"), "Class removed.")}>
            Remove class
          </button>
        </Modal>
      )}
    </>
  );
}
