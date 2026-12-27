"use client";

import { useCallback, useEffect, useState } from "react";
import { messageOf, request, type Student } from "@/lib/api";
import { useSession } from "@/components/shell";
import { Icon } from "@/components/icons";
import { Empty, Loading, Modal, PageHeader, useToast } from "@/components/ui";

export default function StudentsPage() {
  const { options } = useSession();
  const toast = useToast();
  const [students, setStudents] = useState<Student[] | null>(null);
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState(""); // "" = every class
  const [adding, setAdding] = useState(false);
  const [moving, setMoving] = useState<Student | null>(null);

  const [editing, setEditing] = useState<Student | null>(null);
  const [removing, setRemoving] = useState<Student | null>(null);

  async function rename(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const name = new FormData(event.currentTarget).get("name");
    try {
      await request(`/students/${editing!.id}`, "PUT", { name });
      toast("Name saved.");
      setEditing(null);
      load();
    } catch (e) { toast(messageOf(e), true); }
  }

  async function remove() {
    try {
      await request(`/students/${removing!.id}`, "DELETE");
      toast(`${removing!.name} was removed.`);
      setRemoving(null);
      load();
    } catch (e) { toast(messageOf(e), true); }
  }

  const load = useCallback(() => {
    request<Student[]>("/students").then(setStudents).catch((e) => toast(messageOf(e), true));
  }, [toast]);
  useEffect(load, [load]);

  const classes = [...new Set((students ?? []).map((s) => s.className))].sort();
  const visible = (students ?? []).filter((s) =>
    (!filter || s.className === filter) && s.name.toLowerCase().includes(search.toLowerCase()));

  async function add(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = Object.fromEntries(new FormData(form));
    try {
      await request("/students", "POST", data);
      toast(`${data.name} was added.`);
      // Keep the class, so a whole class can be typed quickly
      const name = form.elements.namedItem("name") as HTMLInputElement;
      name.value = "";
      name.focus();
      load();
    } catch (e) { toast(messageOf(e), true); }
  }

  async function move(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    try {
      await request(`/students/${moving!.id}/enrolment`, "PUT",
        { year: options.year, className: data.get("className") });
      toast(`${moving!.name} was moved.`);
      setMoving(null);
      load();
    } catch (e) { toast(messageOf(e), true); }
  }

  return (
    <>
      <PageHeader title="Students" help={`Everyone enrolled in ${options.year}.`}>
        <button className="btn" onClick={() => setAdding(true)}><Icon name="plus" size={18} /> Add student</button>
      </PageHeader>

      <div className="card toolbar">
        <label>Search by name
          <input type="search" value={search} onChange={(e) => setSearch(e.target.value)} />
        </label>
        <label>Class
          <select value={filter} onChange={(e) => setFilter(e.target.value)}>
            <option value="">All classes</option>
            {classes.map((c) => <option key={c}>{c}</option>)}
          </select>
        </label>
      </div>

      {!students ? <Loading /> : visible.length === 0 ? (
        <Empty title={students.length ? "Nobody matches your search" : "No students yet"}>
          {!students.length && "Press Add student to begin."}
        </Empty>
      ) : (
        <div className="card table-wrap">
          <table>
            <thead><tr><th>Name</th><th>Class</th><th></th></tr></thead>
            <tbody>
              {visible.map((s) => (
                <tr key={s.id}>
                  <td>{s.name}</td><td>{s.className}</td>
                  <td className="right">
                    <div className="actions end">
                      <button className="btn ghost" onClick={() => setEditing(s)}>Edit name</button>
                      <button className="btn ghost" onClick={() => setMoving(s)}>Move class</button>
                      <button className="btn ghost" onClick={() => setRemoving(s)}>Remove</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {adding && (
        <Modal title="Add a student" onClose={() => setAdding(false)}>
          <form onSubmit={add}>
            <label>Full name<input name="name" maxLength={100} required autoFocus /></label>
            <label>Class<input name="className" maxLength={10} list="classes" placeholder="e.g. 2A" required /></label>
            <datalist id="classes">{classes.map((c) => <option key={c} value={c} />)}</datalist>
            <button className="btn">Save student</button>
          </form>
        </Modal>
      )}

      {editing && (
        <Modal title="Edit name" onClose={() => setEditing(null)}>
          <form onSubmit={rename}>
            <label>Full name<input name="name" defaultValue={editing.name} maxLength={100} required autoFocus /></label>
            <button className="btn">Save name</button>
          </form>
        </Modal>
      )}

      {removing && (
        <Modal title={`Remove ${removing.name}?`} onClose={() => setRemoving(null)}>
          <p>This deletes the student, all their marks and past results. It cannot be undone.</p>
          <button className="btn danger" onClick={remove}>Remove for good</button>
        </Modal>
      )}

      {moving && (
        <Modal title={`Move ${moving.name}`} onClose={() => setMoving(null)}>
          <form onSubmit={move}>
            <label>New class for {options.year}
              <input name="className" defaultValue={moving.className} maxLength={10} required autoFocus />
            </label>
            <button className="btn">Move student</button>
          </form>
        </Modal>
      )}
    </>
  );
}
