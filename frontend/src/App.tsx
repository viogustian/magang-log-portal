import { useCallback, useEffect, useState } from "react";
import { DashboardShell, type WorkspaceRoute } from "./components/DashboardShell";
import { AlertIcon, MoonIcon, SunIcon } from "./components/Icons";
import { SetupWizardView } from "./components/SetupWizardView";
import { fetchSetupStatus, type SetupStatus } from "./lib/api";
import { readStoredTheme, toggleTheme, type ThemeMode } from "./lib/theme";

type AppGateState =
  | { kind: "loading" }
  | { kind: "error"; message: string }
  | { kind: "setup"; hasWizardProgress: boolean }
  | { kind: "dashboard" };

function isForcedSetupView(): boolean {
  if (typeof window === "undefined") {
    return false;
  }
  const params = new URLSearchParams(window.location.search);
  return params.get("view") === "setup";
}

function WorkspacePlaceholder({
  title,
  description,
}: {
  title: string;
  description: string;
}) {
  return (
    <div className="space-y-6">
      <div className="space-y-1.5">
        <h1 className="font-editorial text-3xl font-medium tracking-tight text-[var(--ink-primary)]">
          {title}
        </h1>
        <p className="max-w-2xl text-sm leading-relaxed text-[var(--ink-secondary)]">
          {description}
        </p>
      </div>

      <section className="rounded-[var(--radius-sheet)] border border-[var(--border)] bg-[var(--bg-surface)] p-6 shadow-[var(--shadow-sheet)]">
        <p className="text-sm text-[var(--ink-secondary)]">
          Ruang kerja ini siap menerima modul fitur pada tahap berikutnya.
        </p>
      </section>
    </div>
  );
}

export function App() {
  const [theme, setTheme] = useState<ThemeMode>(() => readStoredTheme());
  const [activeRoute, setActiveRoute] = useState<WorkspaceRoute>("today");
  const [gateState, setGateState] = useState<AppGateState>(() =>
    isForcedSetupView() ? { kind: "setup", hasWizardProgress: false } : { kind: "loading" },
  );

  const checkSetupStatus = useCallback(async (signal?: AbortSignal) => {
    const forcedSetup = isForcedSetupView();
    if (!forcedSetup) {
      setGateState({ kind: "loading" });
    }

    try {
      const status: SetupStatus = await fetchSetupStatus(signal);
      if (forcedSetup || !status.configured) {
        setGateState({
          kind: "setup",
          hasWizardProgress: status.has_wizard_progress,
        });
      } else {
        setGateState({ kind: "dashboard" });
      }
    } catch (error) {
      if (signal?.aborted) {
        return;
      }
      if (forcedSetup) {
        setGateState({ kind: "setup", hasWizardProgress: false });
        return;
      }
      const message =
        error instanceof Error ? error.message : "Tidak dapat terhubung ke server lokal.";
      setGateState({ kind: "error", message });
    }
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    void checkSetupStatus(controller.signal);
    return () => controller.abort();
  }, [checkSetupStatus]);

  const handleToggleTheme = () => {
    setTheme((prev) => toggleTheme(prev));
  };

  if (gateState.kind === "loading") {
    return (
      <div className="min-h-screen flex flex-col bg-[var(--bg-canvas)] text-[var(--ink-primary)]">
        <header className="flex justify-end px-6 py-4">
          <button
            type="button"
            onClick={handleToggleTheme}
            aria-pressed={theme === "dark"}
            aria-label={theme === "light" ? "Aktifkan tema gelap" : "Aktifkan tema terang"}
            className="inline-flex min-h-[38px] items-center gap-2 rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-3 text-sm font-medium text-[var(--ink-primary)] hover:bg-[var(--navy-soft)]"
          >
            {theme === "light" ? <MoonIcon size={16} /> : <SunIcon size={16} />}
            <span>{theme === "light" ? "Gelap" : "Terang"}</span>
          </button>
        </header>
        <main className="mx-auto flex w-full max-w-lg flex-1 flex-col items-center justify-center px-6 text-center">
          <img
            src="/icon.png"
            alt="Logo MagangLog"
            width={48}
            height={48}
            className="rounded-[10px]"
          />
          <h1 className="font-editorial mt-4 text-2xl font-medium text-[var(--ink-primary)]">
            MagangLog Portal
          </h1>
          <p role="status" className="mt-2 text-sm text-[var(--ink-secondary)]">
            Memeriksa status konfigurasi lokal Anda...
          </p>
        </main>
      </div>
    );
  }

  if (gateState.kind === "error") {
    return (
      <div className="min-h-screen flex flex-col bg-[var(--bg-canvas)] text-[var(--ink-primary)]">
        <header className="flex justify-end px-6 py-4">
          <button
            type="button"
            onClick={handleToggleTheme}
            aria-pressed={theme === "dark"}
            aria-label={theme === "light" ? "Aktifkan tema gelap" : "Aktifkan tema terang"}
            className="inline-flex min-h-[38px] items-center gap-2 rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-3 text-sm font-medium text-[var(--ink-primary)] hover:bg-[var(--navy-soft)]"
          >
            {theme === "light" ? <MoonIcon size={16} /> : <SunIcon size={16} />}
            <span>{theme === "light" ? "Gelap" : "Terang"}</span>
          </button>
        </header>
        <main className="mx-auto flex w-full max-w-lg flex-1 flex-col items-center justify-center px-6">
          <section className="w-full space-y-4 rounded-[var(--radius-sheet)] border border-[var(--border)] bg-[var(--bg-surface)] p-6 shadow-[var(--shadow-sheet)]">
            <div className="flex items-center gap-2.5 text-[var(--status-danger-ink)]">
              <AlertIcon size={20} />
              <h1 className="font-editorial text-2xl font-medium text-[var(--ink-primary)]">
                Server Lokal Belum Merespons
              </h1>
            </div>
            <p role="alert" className="text-sm leading-relaxed text-[var(--ink-secondary)]">
              {gateState.message}
            </p>
            <button
              type="button"
              onClick={() => void checkSetupStatus()}
              className="inline-flex min-h-[40px] items-center rounded-[var(--radius-control)] bg-[var(--navy)] px-4 text-sm font-medium text-[var(--navy-ink)] hover:bg-[var(--navy-hover)]"
            >
              Coba Lagi
            </button>
          </section>
        </main>
      </div>
    );
  }

  if (gateState.kind === "setup") {
    return (
      <SetupWizardView
        hasWizardProgress={gateState.hasWizardProgress}
        theme={theme}
        onToggleTheme={handleToggleTheme}
      />
    );
  }

  return (
    <DashboardShell
      activeRoute={activeRoute}
      onSelectRoute={setActiveRoute}
      theme={theme}
      onToggleTheme={handleToggleTheme}
    >
      {activeRoute === "today" && (
        <WorkspacePlaceholder
          title="Hari Ini"
          description="Tinjau draf logbook harian dan linimasa bukti aktivitas Anda sebelum dikirim ke portal Monev."
        />
      )}
      {activeRoute === "calendar" && (
        <WorkspacePlaceholder
          title="Kalender Monev"
          description="Pantau status pengisian laporan sepanjang bulan dan periksa detail setiap tanggal."
        />
      )}
      {activeRoute === "settings" && (
        <WorkspacePlaceholder
          title="Pengaturan"
          description="Atur profil kerja, folder proyek, jadwal pengingat, koneksi Antigravity CLI, dan cek sistem."
        />
      )}
    </DashboardShell>
  );
}

export default App;
