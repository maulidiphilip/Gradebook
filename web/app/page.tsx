"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { api, type User } from "@/lib/api";

// Home page: only for logged-in users
export default function HomePage() {
  const router = useRouter();
  const [user, setUser] = useState<User | null>(null);
  const [error, setError] = useState("");

  // Ask the API who we are when the page opens
  useEffect(() => {
    api("/auth/me")
      .then(async (response) => {
        if (response.status === 401) router.replace("/login");
        else if (response.ok) setUser(await response.json());
        else setError("Something went wrong. Is the API running?");
      })
      .catch(() => setError("Cannot reach the server."));
  }, [router]);

  async function logout() {
    await api("/auth/logout", "POST");
    router.replace("/login");
  }

  // The API still checks every request; this page only decides what to show
  if (!user) return <main>{error || "Loading..."}</main>;

  return (
    <main>
      <h1>Welcome</h1>
      <p>{user.email}</p>
      <p>Role: {user.roles.join(", ")}</p>
      <p><Link href="/marks">Enter marks</Link></p>
      <p><Link href="/results">Class results</Link></p>
      {user.roles.includes("Admin") && (
        <>
          <p><Link href="/admin/students">Manage students</Link></p>
          <p><Link href="/admin/teachers">Manage teachers</Link></p>
          <p><Link href="/admin/promote">Promote classes</Link></p>
        </>
      )}
      <p><Link href="/password">Change password</Link></p>
      <button onClick={logout}>Sign out</button>
    </main>
  );
}
