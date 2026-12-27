"use client";

import { useRouter } from "next/navigation";
import { useCallback, useState } from "react";
import { api } from "@/lib/api";

// Shared by the admin pages: calls the API and turns failures into messages.
// The API itself enforces who is an admin.
export function useAdmin() {
  const router = useRouter();
  const [message, setMessage] = useState("");

  // Returns the response when it worked, otherwise null
  const send = useCallback(
    async (path: string, method = "GET", body?: unknown) => {
      try {
        const response = await api(path, method, body);
        if (response.ok) return response;

        if (response.status === 401) router.replace("/login");
        else if (response.status === 403) setMessage("Only the admin can use this page.");
        else {
          // The API sends { error: "..." } or { errors: ["..."] }
          const data = await response.json().catch(() => null);
          setMessage(data?.errors?.join(" ") ?? data?.error ?? "Something went wrong.");
        }
      } catch {
        setMessage("Cannot reach the server.");
      }
      return null;
    },
    [router]
  );

  return { send, message, setMessage };
}
