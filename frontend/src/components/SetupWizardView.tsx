import type { ThemeMode } from "../lib/theme";
import { MoonIcon, SunIcon } from "./Icons";

export interface SetupWizardViewProps {
  hasWizardProgress: boolean;
  theme: ThemeMode;
  onToggleTheme: () => void;
}

export function SetupWizardView({
  hasWizardProgress,
  theme,
  onToggleTheme,
}: SetupWizardViewProps) {
  return (
    <div className="min-h-screen flex flex-col bg-[var(--bg-canvas)] text-[var(--ink-primary)]">
      <header className="border-b border-[var(--border)] bg-[var(--bg-subtle)]">
        <div className="mx-auto flex max-w-3xl items-center justify-between gap-4 px-6 py-4">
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
                MagangLog Portal
              </p>
              <p className="truncate text-xs leading-tight text-[var(--ink-secondary)]">
                Panduan Pengaturan Awal
              </p>
            </div>
          </div>

          <button
            type="button"
            onClick={onToggleTheme}
            aria-pressed={theme === "dark"}
            aria-label={theme === "light" ? "Aktifkan tema gelap" : "Aktifkan tema terang"}
            className="inline-flex min-h-[38px] items-center gap-2 rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-3 text-sm font-medium text-[var(--ink-primary)] hover:bg-[var(--navy-soft)]"
          >
            {theme === "light" ? <MoonIcon size={16} /> : <SunIcon size={16} />}
            <span>{theme === "light" ? "Gelap" : "Terang"}</span>
          </button>
        </div>
      </header>

      <main className="mx-auto flex w-full max-w-3xl flex-1 flex-col justify-center px-6 py-10">
        <section className="rounded-[var(--radius-sheet)] border border-[var(--border)] bg-[var(--bg-surface)] p-6 sm:p-8 shadow-[var(--shadow-sheet)] space-y-4">
          <h1 className="font-editorial text-3xl font-medium tracking-tight text-[var(--ink-primary)]">
            Pengaturan Awal MagangLog
          </h1>
          <p className="text-sm leading-relaxed text-[var(--ink-secondary)]">
            Konfigurasi aktif belum tersedia. Panduan enam langkah ini akan membantu Anda
            menyiapkan folder proyek, profil kerja, sumber bukti, dan mode pengiriman laporan.
          </p>
          {hasWizardProgress && (
            <p className="rounded-[var(--radius-control)] bg-[var(--status-info-bg)] px-4 py-3 text-sm font-medium text-[var(--status-info-ink)]">
              Progres pengaturan sebelumnya terdeteksi dan siap dilanjutkan.
            </p>
          )}
        </section>
      </main>
    </div>
  );
}
