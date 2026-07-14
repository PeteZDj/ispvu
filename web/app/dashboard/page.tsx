import type { Metadata } from "next";
import BrowserTest from "./BrowserTest";

export const metadata: Metadata = {
  title: "Browser speed test",
  description: "Run an independent browser-based internet performance test with ISPvu.",
};

export default function DashboardPage() {
  return <BrowserTest />;
}

