import { useEffect, useState, type ReactNode } from "react";
import type { ThemeMode } from "../lib/theme";
import { AboutDialog } from "./AboutDialog";
import {
  CalendarIcon,
  CloseIcon,
  InfoIcon,
  JournalIcon,
  MenuIcon,
  MoonIcon,
  SettingsIcon,
  SunIcon,
} from "./Icons";

export type WorkspaceRoute = "today" | "calendar" | "settings";

interface NavItem {
  id: WorkspaceRoute;
  label: string;
  renderIcon: () => ReactNode;
}

const NAV_ITEMS: readonly NavItem[] = [
  { id: "today", label: "Hari Ini", renderIcon: () => <JournalIcon size={18} /> },
  { id: "calendar", label: "Kalender Monev", renderIcon: () => <CalendarIcon size={18} /> },
  { id: "settings", label: "Pengaturan", renderIcon: () => <SettingsIcon size={18} /> },
];

export interface DashboardShellProps {
  activeRoute: WorkspaceRoute;
  onSelectRoute: (route: WorkspaceRoute) => void;
  theme: ThemeMode;
  onToggleTheme: () => void;
  children: ReactNode;
}

export function DashboardShell({
  activeRoute,
  onSelectRoute,
  theme,
  onToggleTheme,
  children,
}: DashboardShellProps) {
  const [aboutOpen, setAboutOpen] = useState(false);
  const [drawerOpen, setDrawerOpen] = useState(false);

  const activeNavItem = NAV_ITEMS.find((item) => item.id === activeRoute) ?? NAV_ITEMS[0];

  useEffect(() => {
    if (!drawerOpen) {
      return;
    }
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        setDrawerOpen(false);
      }
    };
    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [drawerOpen]);

  const handleSelectNav = (route: WorkspaceRoute) => {
    onSelectRoute(route);
    setDrawerOpen(false);
  };

  return (
    <div className="min-h-screen flex flex-col min-[860px]:flex-row bg-[var(--bg-canvas)] text-[var(--ink-primary)] overflow-x-clip">
      {/* Compact top bar shown below 860px (e.g. 800x600) so the sidebar never clips labels */}
      <header className="flex min-[860px]:hidden items-center justify-between gap-3 border-b border-[var(--border)] bg-[var(--bg-subtle)] px-4 py-3">
        <div className="flex items-center gap-2.5 min-w-0">
          <button
            type="button"
            onClick={() => setDrawerOpen((prev) => !prev)}
            aria-expanded={drawerOpen}
            aria-controls="dashboard-sidebar"
            aria-label={drawerOpen ? "Tutup menu navigasi" : "Buka menu navigasi"}
            className="inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] text-[var(--ink-primary)] hover:bg-[var(--navy-soft)]"
          >
            {drawerOpen ? <CloseIcon size={18} /> : <MenuIcon size={18} />}
          </button>
          <img
            src="/icon.png"
            alt="Logo MagangLog"
            width={28}
            height={28}
            className="rounded-[6px] shrink-0"
          />
          <span className="truncate text-sm font-semibold text-[var(--ink-primary)]">
            MagangLog
          </span>
        </div>

        <span className="shrink-0 text-xs font-medium text-[var(--ink-secondary)]">
          {activeNavItem.label}
        </span>
      </header>

      {/* Backdrop for drawer mode below 860px */}
      {drawerOpen && (
        <button
          type="button"
          aria-label="Tutup panel navigasi"
          onClick={() => setDrawerOpen(false)}
          className="fixed inset-0 z-30 bg-black/40 min-[860px]:hidden"
        />
      )}

      <aside
        id="dashboard-sidebar"
        aria-label="Navigasi aplikasi"
        className={[
          "flex flex-col justify-between border-r border-[var(--border)] bg-[var(--bg-subtle)]",
          "w-[232px] shrink-0",
          "fixed inset-y-0 left-0 z-40 transition-transform duration-150",
          drawerOpen ? "translate-x-0" : "-translate-x-full",
          "min-[860px]:static min-[860px]:translate-x-0 min-[860px]:min-h-screen",
        ].join(" ")}
      >
        <div className="flex flex-col">
          <div className="flex items-center justify-between gap-2 px-5 py-5">
            <div className="flex items-center gap-3 min-w-0">
              <img
                src="/icon.png"
                alt="Logo MagangLog"
                width={32}
                height={32}
                className="rounded-[6px] shrink-0"
              />
              <div className="min-w-0">
                <p className="truncate text-sm font-semibold leading-tight text-[var(--ink-primary)]">
                  MagangLog
                </p>
                <p className="truncate text-xs leading-tight text-[var(--ink-secondary)]">
                  Portal Logbook
                </p>
              </div>
            </div>

            <button
              type="button"
              onClick={() => setDrawerOpen(false)}
              aria-label="Tutup navigasi"
              className="inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-[var(--radius-control)] text-[var(--ink-secondary)] hover:bg-[var(--bg-surface)] hover:text-[var(--ink-primary)] min-[860px]:hidden"
            >
              <CloseIcon size={18} />
            </button>
          </div>

          <nav aria-label="Navigasi utama" className="mt-2 flex flex-col gap-1 px-3">
            {NAV_ITEMS.map((item) => {
              const isActive = item.id === activeRoute;
              return (
                <button
                  key={item.id}
                  type="button"
                  onClick={() => handleSelectNav(item.id)}
                  aria-current={isActive ? "page" : undefined}
                  className={[
                    "relative flex min-h-[42px] w-full items-center gap-3 rounded-[var(--radius-control)] px-3.5 text-left text-sm whitespace-nowrap",
                    isActive
                      ? "bg-[var(--navy-soft)] font-semibold text-[var(--navy)]"
                      : "font-medium text-[var(--ink-secondary)] hover:bg-[var(--bg-surface)] hover:text-[var(--ink-primary)]",
                  ].join(" ")}
                >
                  {isActive && (
                    <span
                      aria-hidden="true"
                      className="absolute inset-y-2 left-0 w-[3px] rounded-r-[2px] bg-[var(--navy)]"
                    />
                  )}
                  <span className="shrink-0">{item.renderIcon()}</span>
                  <span className="truncate">{item.label}</span>
                </button>
              );
            })}
          </nav>
        </div>

        <div className="flex flex-col gap-1 border-t border-[var(--border)] px-3 py-4">
          <button
            type="button"
            onClick={onToggleTheme}
            aria-pressed={theme === "dark"}
            aria-label={theme === "light" ? "Aktifkan tema gelap" : "Aktifkan tema terang"}
            className="flex min-h-[40px] w-full items-center gap-3 rounded-[var(--radius-control)] px-3.5 text-left text-sm font-medium text-[var(--ink-secondary)] hover:bg-[var(--bg-surface)] hover:text-[var(--ink-primary)]"
          >
            <span className="shrink-0">
              {theme === "light" ? <MoonIcon size={18} /> : <SunIcon size={18} />}
            </span>
            <span className="truncate">{theme === "light" ? "Tema Gelap" : "Tema Terang"}</span>
          </button>

          <button
            type="button"
            onClick={() => {
              setDrawerOpen(false);
              setAboutOpen(true);
            }}
            className="flex min-h-[40px] w-full items-center gap-3 rounded-[var(--radius-control)] px-3.5 text-left text-sm font-medium text-[var(--ink-secondary)] hover:bg-[var(--bg-surface)] hover:text-[var(--ink-primary)]"
          >
            <span className="shrink-0">
              <InfoIcon size={18} />
            </span>
            <span className="truncate">Tentang</span>
          </button>
        </div>
      </aside>

      <main className="min-w-0 flex-1 px-5 py-6 min-[860px]:px-8 min-[860px]:py-8">
        <div className="mx-auto w-full max-w-6xl">{children}</div>
      </main>

      <AboutDialog open={aboutOpen} onClose={() => setAboutOpen(false)} />
    </div>
  );
}
