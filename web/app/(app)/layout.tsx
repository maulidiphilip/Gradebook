import { Shell } from "@/components/shell";

// Every page inside the (app) folder gets the sidebar.
export default function AppLayout({ children }: { children: React.ReactNode }) {
  return <Shell>{children}</Shell>;
}
