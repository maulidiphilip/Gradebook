// Everything that talks to the API goes through here.

export type User = { email: string; roles: string[] };
export type Sheet = { className: string; subject: string };
export type Options = {
  year: string; term: number; isAdmin: boolean;
  classes: string[]; sheets: Sheet[];
};
export type Student = { id: number; name: string; className: string; marks: Record<string, number> };
export type Assignment = { id: number; className: string; subject: string; year: string };
export type Teacher = { id: string; email: string; assignments: Assignment[] };
export type Result = {
  position: number | null; studentId: number; name: string;
  average: number | null; grade: string | null;
};
export type MarkRow = { studentId: number; name: string; score: number | null };

// The raw call. The browser sends the login cookie by itself.
export function api(path: string, method = "GET", body?: unknown) {
  return fetch(`/api${path}`, {
    method,
    headers: body ? { "Content-Type": "application/json" } : undefined,
    body: body ? JSON.stringify(body) : undefined,
    cache: "no-store",
  });
}

// Returns the data, or throws an Error with a message a person can understand.
export async function request<T = void>(path: string, method = "GET", body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await api(path, method, body);
  } catch {
    throw new Error("Cannot reach the server. Check your connection and try again.");
  }

  if (response.status === 401) {
    window.location.assign("/login"); // the session ended
    throw new Error("Please sign in again.");
  }
  if (!response.ok) {
    if (response.status === 403) throw new Error("You do not have permission to do that.");
    if (response.status === 429) throw new Error("Too many tries. Wait a minute and try again.");
    const data = await response.json().catch(() => null);
    throw new Error(data?.errors?.join(" ") ?? data?.error ?? "Something went wrong. Please try again.");
  }

  const text = await response.text(); // some answers are empty
  return (text ? JSON.parse(text) : undefined) as T;
}

export const messageOf = (error: unknown) =>
  error instanceof Error ? error.message : "Something went wrong.";
