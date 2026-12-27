"use client";

// Positions and averages for one class, plus report card downloads.
import { useSearchParams } from "next/navigation";
import { Suspense, useEffect, useState } from "react";
import { messageOf, request, type Result, type Student } from "@/lib/api";
import { useSession } from "@/components/shell";
import { Icon } from "@/components/icons";
import { Empty, Loading, PageHeader } from "@/components/ui";

export default function ResultsPage() {
  return <Suspense fallback={<Loading />}><Results /></Suspense>;
}

function Results() {
  const { options, isAdmin } = useSession();
  // Teachers can only pick from the classes and subjects they teach
  const classes = isAdmin ? options.classes : [...new Set(options.sheets.map((s) => s.className))];
  const asked = useSearchParams().get("class");
  const first_ = asked && classes.includes(asked) ? asked : classes[0] ?? "";

  const [className, setClassName] = useState(first_);
  const [subject, setSubject] = useState(
    isAdmin ? "" : options.sheets.find((s) => s.className === first_)?.subject ?? "");
  const [known, setKnown] = useState<string[]>([]);
  const [year, setYear] = useState(options.year);
  const [term, setTerm] = useState(String(options.term));
  const [rows, setRows] = useState<Result[] | null>(null);
  const [error, setError] = useState("");

  // This year and the four before it
  const first = Number(options.year.slice(0, 4));
  const years = [0, 1, 2, 3, 4].map((back) =>
    `${first - back}/${String((first - back + 1) % 100).padStart(2, "0")}`);

  const query = new URLSearchParams({ year, term }).toString(); // for report cards
  const resultsQuery = subject ? `${query}&${new URLSearchParams({ subject })}` : query;

  // The admin may also look at one subject
  useEffect(() => {
    if (!isAdmin) return;
    request<Student[]>("/students")
      .then((list) => setKnown([...new Set(list.flatMap((s) => Object.keys(s.marks)))].sort()))
      .catch(() => {});
  }, [isAdmin]);

  // Results load as soon as a choice changes: no button to find
  useEffect(() => {
    if (!className) return;
    let current = true; // ignore answers to old choices
    setRows(null);
    setError("");
    request<Result[]>(`/classes/${encodeURIComponent(className)}/results?${resultsQuery}`)
      .then((data) => current && setRows(data))
      .catch((e) => current && setError(messageOf(e)));
    return () => { current = false; };
  }, [className, resultsQuery]);

  const ranked = rows?.filter((r) => r.average !== null) ?? [];
  const average = ranked.reduce((sum, r) => sum + r.average!, 0) / (ranked.length || 1);
  const passed = ranked.filter((r) => r.grade !== "F").length;

  return (
    <>
      <PageHeader title="Results & report cards" help={isAdmin ? "See who came where in each class." : "See how your classes did in your subject."}>
        {isAdmin && ranked.length > 0 && (
          <a className="btn" href={`/api/classes/${encodeURIComponent(className)}/report-cards?${query}`}>
            <Icon name="download" size={18} /> All report cards
          </a>
        )}
      </PageHeader>

      <div className="card toolbar">
        {isAdmin ? (
          <>
            <label>Class
              <select value={className} onChange={(e) => setClassName(e.target.value)}>
                {classes.map((c) => <option key={c}>{c}</option>)}
              </select>
            </label>
            <label>Subject
              <select value={subject} onChange={(e) => setSubject(e.target.value)}>
                <option value="">All subjects</option>
                {known.map((s) => <option key={s}>{s}</option>)}
              </select>
            </label>
            <label>School year
              <select value={year} onChange={(e) => setYear(e.target.value)}>
                {years.map((y) => <option key={y}>{y}</option>)}
              </select>
            </label>
          </>
        ) : (
          <label>Class and subject
            <select value={JSON.stringify([className, subject])} onChange={(e) => {
              const [nextClass, nextSubject] = JSON.parse(e.target.value);
              setClassName(nextClass);
              setSubject(nextSubject);
            }}>
              {options.sheets.map((s) => (
                <option key={`${s.className} ${s.subject}`} value={JSON.stringify([s.className, s.subject])}>
                  {s.subject} · {s.className}
                </option>
              ))}
            </select>
          </label>
        )}
        <label>Term
          <select value={term} onChange={(e) => setTerm(e.target.value)}>
            <option value="1">Term 1</option><option value="2">Term 2</option><option value="3">Term 3</option>
          </select>
        </label>
      </div>

      {!className ? <Empty title="No classes yet" />
        : error ? <Empty title="Could not show results">{error}</Empty>
        : !rows ? <Loading />
        : rows.length === 0 ? <Empty title="No students in this class that year" />
        : (
          <>
            <div className="stats">
              <div className="card stat"><small>{subject ? `${subject} average` : "Class average"}</small><b>{ranked.length ? average.toFixed(1) : "-"}</b></div>
              <div className="card stat"><small>Passed</small><b>{passed} of {ranked.length}</b></div>
              <div className="card stat"><small>Top student</small><b className="small">{ranked[0]?.name ?? "-"}</b></div>
            </div>
            <div className="card table-wrap">
              <table>
                <thead>
                  <tr><th>Position</th><th>Student</th><th>{subject ? "Score" : "Average"}</th><th>Grade</th>{isAdmin && <th></th>}</tr>
                </thead>
                <tbody>
                  {rows.map((r) => (
                    <tr key={r.studentId}>
                      <td><span className={r.position && r.position <= 3 ? "rank top" : "rank"}>{r.position ?? "-"}</span></td>
                      <td>{r.name}</td>
                      <td>{r.average?.toFixed(1) ?? <em>No marks yet</em>}</td>
                      <td>{r.grade && <span className={`grade g${r.grade}`}>{r.grade}</span>}</td>
                      {isAdmin && (
                        <td className="right">
                          <a className="btn ghost" href={`/api/students/${r.studentId}/report-card?${query}`}>
                            <Icon name="download" size={16} /> Report card
                          </a>
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
    </>
  );
}
