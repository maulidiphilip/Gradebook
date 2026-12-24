// Small helpers for talking to the API.

export type User = { email: string; roles: string[] };

// Adds the /api prefix and JSON headers. The browser sends the cookie itself.
export function api(path: string, method = "GET", body?: unknown) {
  return fetch(`/api${path}`, {
    method,
    headers: body ? { "Content-Type": "application/json" } : undefined,
    body: body ? JSON.stringify(body) : undefined,
    cache: "no-store",
  });
}
