import type { Metadata } from "next";
import { Geist, Geist_Mono } from "next/font/google";
import "./globals.css";

const geistSans = Geist({
  variable: "--font-geist-sans",
  subsets: ["latin"],
});

const geistMono = Geist_Mono({
  variable: "--font-geist-mono",
  subsets: ["latin"],
});

export const metadata: Metadata = {
  metadataBase: new URL("https://ispvu.afrosoftware.com"),
  title: {
    default: "ISPvu — Know the connection you pay for",
    template: "%s · ISPvu",
  },
  description: "Private, independent internet performance monitoring for Windows, macOS, Linux and the web.",
  applicationName: "ISPvu",
  icons: {
    icon: [
      { url: "/favicon.ico", sizes: "any" },
      { url: "/favicon-32x32.png", type: "image/png", sizes: "32x32" },
      { url: "/favicon-16x16.png", type: "image/png", sizes: "16x16" },
    ],
    apple: [{ url: "/apple-touch-icon.png", sizes: "180x180", type: "image/png" }],
  },
  manifest: "/manifest.webmanifest",
  openGraph: {
    title: "ISPvu — Know the connection you pay for",
    description: "Turn everyday connection checks into clear, shareable evidence.",
    url: "https://ispvu.afrosoftware.com",
    siteName: "ISPvu",
    images: [{ url: "/og.png", width: 1536, height: 1024, alt: "ISPvu network evidence dashboard" }],
    type: "website",
  },
  twitter: { card: "summary_large_image", title: "ISPvu", description: "Independent internet performance monitoring.", images: ["/og.png"] },
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="en" className="dark">
      <body
        className={`${geistSans.variable} ${geistMono.variable} antialiased`}
      >
        {children}
      </body>
    </html>
  );
}
