"use client";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { useAdmin } from "@/lib/useAdmin";

type Student = { id: number; name: string; className: string };

export default function StudentsPage() {
  const { send, message, setMessage } = useAdmin();
  const [students, setStudents] = useState<Student[] | null>(null);
  const [year, setYear] = useState("");
  const [filter, setFilter] = useState("");

  const load = useCallback(async () => {
    const list = await send("/students");
    if (list) setStudents(await list.json());
  }, [send]);

  useEffect(() => {
    load();
    send("/marksheets").then(async (r) => r && setYear((await r.json()).year));
  }, [load, send]);

  async function addStudent(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    setMessage("");

    const response = await send("/students", "POST", {
      name: data.get("name"),
      className: data.get("className"),
    });
    if (!response) return;

    setMessage(`Added ${data.get("name")}.`);
    // Keep the class, so a whole class can be typed quickly
    (form.elements.namedItem("name") as HTMLInputElement).value = "";
    load();
  }

  async function changeClass(student: Student) {
    const className = window.prompt(`New class for ${student.name} (${year})`, student.className);
    if (!className?.trim()) return;
    setMessage("");

    if (await send(`/students/${student.id}/enrolment`, "PUT", { year, className })) load();
  }

  const visible = (students ?? []).filter((s) =>
    `${s.name} ${s.className}`.toLowerCase().includes(filter.toLowerCase()));

  return (
    <main className="wide">
      <p><Link href="/">Back</Link></p>
      <h1>Students {year}</h1>

      <form onSubmit={addStudent}>
        <label>Full name<input name="name" maxLength={100} required /></label>
        <label>Class<input name="className" maxLength={10} required /></label>
        <button type="submit">Add student</button>
      </form>

      {message && <p role="status">{message}</p>}

      <label>
        Search by name or class
        <input value={filter} onChange={(e) => setFilter(e.target.value)} />
      </label>

      {!students ? <p>Loading...</p> : (
        <table>
          <thead><tr><th>Name</th><th>Class</th><th></th></tr></thead>
          <tbody>
            {visible.map((student) => (
              <tr key={student.id}>
                <td>{student.name}</td>
                <td>{student.className}</td>
                <td>
                  <button className="small" onClick={() => changeClass(student)} disabled={!year}>
                    Change class
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </main>
  );
}
