"use client";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { useAdmin } from "@/lib/useAdmin";

type Assignment = { id: number; className: string; subject: string; year: string };
type Teacher = { id: string; email: string; assignments: Assignment[] };

const PASSWORD_RULE = "10+ characters with upper case, lower case, a number and a symbol";

export default function TeachersPage() {
  const { send, message, setMessage } = useAdmin();
  const [teachers, setTeachers] = useState<Teacher[] | null>(null);
  const [year, setYear] = useState("");

  const load = useCallback(async () => {
    const response = await send("/teachers");
    if (response) setTeachers(await response.json());
  }, [send]);

  useEffect(() => {
    load();
    send("/marksheets").then(async (r) => r && setYear((await r.json()).year));
  }, [load, send]);

  // One helper for all three forms: send, show a message, reload
  async function submit(
    event: React.FormEvent<HTMLFormElement>,
    path: string,
    done: string
  ) {
    event.preventDefault();
    const form = event.currentTarget;
    setMessage("");

    // Form field names match the names the API expects
    const body = Object.fromEntries(new FormData(form));
    if (await send(path, "POST", body)) {
      form.reset();
      setMessage(done);
      load();
    }
  }

  async function remove(teacher: Teacher, a: Assignment) {
    if (!window.confirm(`Remove ${a.className} ${a.subject} from ${teacher.email}?`)) return;
    setMessage("");

    if (await send(`/teachers/${teacher.id}/assignments/${a.id}`, "DELETE")) load();
  }

  return (
    <main className="wide">
      <p><Link href="/">Back</Link></p>
      <h1>Teachers</h1>

      <form onSubmit={(e) => submit(e, "/teachers", "Teacher added.")}>
        <label>Email<input name="email" type="email" required /></label>
        <label>
          First password ({PASSWORD_RULE})
          <input name="password" type="password" autoComplete="new-password" minLength={10} required />
        </label>
        <button type="submit">Add teacher</button>
      </form>

      {/* stays in view while you work further down */}
      {message && <p className="status" role="status">{message}</p>}

      {!teachers ? <p>Loading...</p> : teachers.map((teacher) => (
        <section key={teacher.id}>
          <h2>{teacher.email}</h2>

          {teacher.assignments.length === 0 && <p>No classes yet.</p>}
          <ul>
            {teacher.assignments.map((a) => (
              <li key={a.id}>
                {a.className} - {a.subject} ({a.year}){" "}
                <button className="small" onClick={() => remove(teacher, a)}>Remove</button>
              </li>
            ))}
          </ul>

          <form onSubmit={(e) => submit(e, `/teachers/${teacher.id}/assignments`, "Class assigned.")}>
            <label>Class<input name="className" maxLength={10} required /></label>
            <label>Subject<input name="subject" maxLength={50} required /></label>
            <label>
              School year
              <input name="year" key={year} defaultValue={year} pattern="\d{4}/\d{2}" required />
            </label>
            <button type="submit">Assign class</button>
          </form>

          <details>
            <summary>Reset password</summary>
            <form onSubmit={(e) => submit(e, `/teachers/${teacher.id}/reset-password`, "Password reset.")}>
              <label>
                New password ({PASSWORD_RULE})
                <input name="newPassword" type="password" autoComplete="new-password" minLength={10} required />
              </label>
              <button type="submit">Reset</button>
            </form>
          </details>
        </section>
      ))}
    </main>
  );
}
