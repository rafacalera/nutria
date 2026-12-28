import { Link } from "@tanstack/react-router";
import type { ReactNode } from "react";

const pages = [
  { to: "/", label: "Today", icon: "M4 11 11 4l7 7M6 9.5V18h10V9.5" },
  { to: "/history", label: "History", icon: "M4 6h14v12H4zM4 10h14M8 4v4M14 4v4" },
  { to: "/chat", label: "Chat", icon: "M4 5h14v10h-7l-4 4v-4H4z" },
  { to: "/profile", label: "Profile", icon: "M11 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7ZM4 19c.8-3.6 3.4-5.5 7-5.5s6.200 1.900 7 5.500" },
] as const;

export function Header({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <header className="flex flex-col gap-4 bg-mango px-5 pt-4 pb-6 lg:px-10">
      <div className="flex min-h-11 items-center justify-between gap-6">
        <span className="font-display text-2xl leading-none font-extrabold tracking-tight">Nutria</span>
        <nav aria-label="Main" className="hidden gap-6 lg:flex">
          {pages.map((page) => (
            <Link
              key={page.to}
              to={page.to}
              className="flex min-h-11 items-center font-medium aria-[current=page]:font-bold"
            >
              {page.label}
            </Link>
          ))}
        </nav>
      </div>
      <h1 className="text-4xl leading-none font-extrabold lg:text-5xl">{title}</h1>
      {children}
    </header>
  );
}

export function BottomNav() {
  return (
    <nav
      aria-label="Main, bottom"
      className="sticky bottom-0 z-10 grid grid-cols-4 border-t border-line bg-white pb-[env(safe-area-inset-bottom)] lg:hidden"
    >
      {pages.map((page) => (
        <Link
          key={page.to}
          to={page.to}
          className="flex min-h-14 flex-col items-center justify-center gap-0.5 text-sm font-medium text-muted aria-[current=page]:font-bold aria-[current=page]:text-beet"
        >
          <svg
            aria-hidden="true"
            width="22"
            height="22"
            viewBox="0 0 22 22"
            fill="none"
            stroke="currentColor"
            strokeWidth="2"
            strokeLinecap="round"
            strokeLinejoin="round"
          >
            <path d={page.icon} />
          </svg>
          {page.label}
        </Link>
      ))}
    </nav>
  );
}

export function Shell({ children, aside }: { children: ReactNode; aside?: ReactNode }) {
  return (
    <div className="min-h-dvh lg:flex">
      <div className="flex min-h-dvh min-w-0 flex-1 flex-col">
        <main className="flex-1">{children}</main>
        <BottomNav />
      </div>
      {aside}
    </div>
  );
}
