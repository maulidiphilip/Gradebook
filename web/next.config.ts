import type { NextConfig } from "next";

// Where the ASP.NET Core API runs
const apiUrl = process.env.API_URL ?? "http://localhost:5080";

const nextConfig: NextConfig = {
  // The browser calls /api/..., and Next.js forwards it to the API.
  // Everything is then "same site", so the login cookie works without CORS.
  async rewrites() {
    return [{ source: "/api/:path*", destination: `${apiUrl}/:path*` }];
  },
};

export default nextConfig;
