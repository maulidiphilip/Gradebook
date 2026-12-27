"use client";

// Home: what has been done this term, and what to do next.
import Link from "next/link";
import { useEffect, useState } from "react";
import { messageOf, request, type MarkRow, type Student, type Teacher } from "@/lib/api";
import { useSession } from "@/components/shell";
import { Empty, Loading, PageHeader, Progress } from "@/components/ui";

export default function HomePage() {
  const { isAdmin } = useSession();
  return isAdmin ? <AdminHome /> : <TeacherHome />;
}

function AdminHome() {
  const { options } = useSession();
  const [data, setData] = useState<{ students: Student[]; teachers: Teacher[] } | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    Promise.all([request<Student[]>("/students"), request<Teacher[]>("/teachers")])
      .then(([students, teachers]) => setData({ students, teachers }))
      .catch((e) => setError(messageOf(e)));
  }, []);

  if (error) return <Empty title="Could not load">{error}</Empty>;
  if (!data) return <Loading />;

  const { students, teachers } = data;
  const hasMarks = (s: Student) => Object.keys(s.marks).length > 0;
  const marked = students.filter(hasMarks).length;
  const assigned = teachers.some((t) => t.assignments.some((a) => a.year === options.year));

  // Setup guide for a new school. Disappears when everything is done.
  const steps = [
    { done: students.length > 0, text: "Add your students", href: "/students" },
    { done: teachers.length > 0, text: "Add your teachers", href: "/teachers" },
    { done: assigned, text: "Give each teacher their classes", href: "/teachers" },
    { done: marked > 0, text: "Enter the first marks", href: "/marks" },
  ];

  return (
    <>
      <PageHeader title="Welcome" help="Here is how this term is going." />

      <div className="stats">
        <div className="card stat"><small>Students</small><b>{students.length}</b></div>
        <div className="card stat"><small>Teachers</small><b>{teachers.length}</b></div>
        <div className="card stat"><small>Classes</small><b>{options.classes.length}</b></div>
        <div className="card stat">
          <small>Students with marks</small><b>{marked}</b>
          <Progress done={marked} total={students.length} />
        </div>
      </div>

      {steps.some((s) => !s.done) && (
        <section className="card">
          <h2>Getting started</h2>
          <ol className="steps">
            {steps.map((step) => (
              <li key={step.text} className={step.done ? "done" : ""}>
                <Link href={step.href}>{step.text}</Link>
              </li>
            ))}
          </ol>
        </section>
      )}

      <section className="card">
        <h2>Classes</h2>
        {options.classes.length === 0 ? <Empty title="No classes yet">Add a student to create one.</Empty> : (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Class</th><th>Students</th><th>Have marks</th><th></th></tr></thead>
              <tbody>
                {options.classes.map((name) => {
                  const inClass = students.filter((s) => s.className === name);
                  return (
                    <tr key={name}>
                      <td><b>{name}</b></td>
                      <td>{inClass.length}</td>
                      <td><Progress done={inClass.filter(hasMarks).length} total={inClass.length} /></td>
                      <td className="right">
                        <Link className="btn ghost" href={`/results?class=${encodeURIComponent(name)}`}>
                          See results
                        </Link>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </>
  );
}

function TeacherHome() {
  const { options } = useSession();
  const [progress, setProgress] = useState<Record<number, [number, number]>>({});

  // Count how many marks are filled in on each of my sheets
  useEffect(() => {
    options.sheets.forEach((sheet, i) => {
      request<MarkRow[]>(
        `/classes/${encodeURIComponent(sheet.className)}/marks/${encodeURIComponent(sheet.subject)}`)
        .then((rows) => setProgress((all) =>
          ({ ...all, [i]: [rows.filter((r) => r.score !== null).length, rows.length] })))
        .catch(() => {});
    });
  }, [options]);

  return (
    <>
      <PageHeader title="Welcome" help="Choose a class to enter or check marks." />
      {options.sheets.length === 0 ? (
        <Empty title="You have no classes yet">Ask the administrator to give you one.</Empty>
      ) : (
        <div className="grid">
          {options.sheets.map((sheet, i) => (
            <Link key={i} className="card tile"
              href={`/marks?class=${encodeURIComponent(sheet.className)}&subject=${encodeURIComponent(sheet.subject)}`}>
              <b>{sheet.subject}</b>
              <span>Class {sheet.className}</span>
              {progress[i] && <Progress done={progress[i][0]} total={progress[i][1]} />}
            </Link>
          ))}
        </div>
      )}
    </>
  );
}
