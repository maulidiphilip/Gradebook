import type { NextConfig } from "next";

// Where the ASP.NET Core API runs
const apiUrl = process.env.API_URL ?? "http://localhost:5080";

const nextConfig: NextConfig = {
  output: "standalone", // a self-contained server for the Docker image
  poweredByHeader: false, // do not advertise what the site runs on
  async headers() {
    return [{
      source: "/:path*",
      headers: [
        // other sites cannot put ours in a frame and trick people into clicking
        { key: "Content-Security-Policy", value: "frame-ancestors 'none'; object-src 'none'; base-uri 'self'; form-action 'self'" },
        { key: "X-Content-Type-Options", value: "nosniff" },
        { key: "Referrer-Policy", value: "no-referrer" },
      ],
    }];
  },
  // The browser calls /api/..., and Next.js forwards it to the API.
  // Everything is then "same site", so the login cookie works without CORS.
  async rewrites() {
    return [{ source: "/api/:path*", destination: `${apiUrl}/:path*` }];
  },
};

export default nextConfig;
