"use client";

// The frame around every signed-in page: sidebar, top bar and working area.
import Link from "next/link";
import { usePathname } from "next/navigation";
import { createContext, useContext, useEffect, useRef, useState } from "react";
import { messageOf, request, type Options, type User } from "@/lib/api";
import { Icon, type IconName } from "@/components/icons";
import { Empty, Loading, ToastProvider } from "@/components/ui";

type Session = {
  user: User;
  options: Options;
  isAdmin: boolean;
  setUnsaved: (unsaved: boolean) => void; // pages report unsaved work
};

const SessionContext = createContext<Session | null>(null);
export const useSession = () => useContext(SessionContext)!;

type Item = { href: string; label: string; icon: IconName; admin?: boolean };

const MENU: Item[] = [
  { href: "/", label: "Home", icon: "home" },
  { href: "/marks", label: "Enter marks", icon: "marks" },
  { href: "/results", label: "Results & report cards", icon: "results" },
  { href: "/students", label: "Students", icon: "students", admin: true },
  { href: "/teachers", label: "Teachers", icon: "teachers", admin: true },
  { href: "/promote", label: "End of year", icon: "promote", admin: true },
  { href: "/account", label: "My password", icon: "account" },
];

export function Shell({ children }: { children: React.ReactNode }) {
  const path = usePathname();
  const [data, setData] = useState<{ user: User; options: Options } | null>(null);
  const [error, setError] = useState("");
  const [open, setOpen] = useState(false); // the menu on small screens
  const unsaved = useRef(false);

  useEffect(() => {
    Promise.all([request<User>("/auth/me"), request<Options>("/marksheets")])
      .then(([user, options]) => setData({ user, options }))
      .catch((e) => setError(messageOf(e)));
  }, []);

  useEffect(() => setOpen(false), [path]); // close the menu after moving

  if (!data)
    return error ? <Empty title="We could not open the app">{error}</Empty> : <Loading />;

  const isAdmin = data.user.roles.includes("Admin");
  const items = MENU.filter((item) => isAdmin || !item.admin);
  const adminOnly = MENU.some((item) => item.admin && item.href === path);

  // Warn before leaving a page with unsaved marks
  function leaving(event: React.MouseEvent) {
    if (unsaved.current && !window.confirm("You have unsaved marks. Leave without saving?"))
      event.preventDefault();
    else unsaved.current = false;
  }

  async function signOut(event: React.MouseEvent) {
    leaving(event);
    if (event.defaultPrevented) return;
    await request("/auth/logout", "POST").catch(() => {});
    window.location.assign("/login");
  }

  return (
    <ToastProvider>
      <SessionContext.Provider
        value={{ ...data, isAdmin, setUnsaved: (value) => { unsaved.current = value; } }}>
        <div className="shell">
          <aside className={open ? "sidebar open" : "sidebar"}>
            <div className="brand"><span>SR</span> School Results</div>
            <nav>
              {items.map((item) => (
                <Link key={item.href} href={item.href} onClick={leaving}
                  className={path === item.href ? "active" : ""}
                  aria-current={path === item.href ? "page" : undefined}>
                  <Icon name={item.icon} /> {item.label}
                </Link>
              ))}
            </nav>
            <div className="who">
              <div>{data.user.email}</div>
              <small>{isAdmin ? "Administrator" : "Teacher"}</small>
              <button onClick={signOut}><Icon name="logout" size={18} /> Sign out</button>
            </div>
          </aside>
          {open && <div className="shade" onClick={() => setOpen(false)} />}

          <div className="content">
            <div className="topbar">
              <button className="menu" onClick={() => setOpen(true)} aria-label="Open menu">
                <Icon name="menu" />
              </button>
              <span className="term">Term {data.options.term}, {data.options.year}</span>
            </div>
            <main>
              {adminOnly && !isAdmin
                ? <Empty title="This page is for the administrator" />
                : children}
            </main>
          </div>
        </div>
      </SessionContext.Provider>
    </ToastProvider>
  );
}
