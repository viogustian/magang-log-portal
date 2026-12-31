import { useCallback, useEffect, useState } from "react";
import { AlertIcon, CheckIcon, MoonIcon, RefreshIcon, SunIcon } from "./components/Icons";
import { fetchSetupStatus, type SetupStatus } from "./lib/api";
import { isWebViewBridgeAvailable } from "./lib/bridge";
import { readStoredTheme, toggleTheme, type ThemeMode } from "./lib/theme";

type LoadState =
  | { kind: "loading" }
  | { kind: "error"; message: string }
  | { kind: "ready"; data: SetupStatus };

export function App() {
  const [theme, setTheme] = useState<ThemeMode>(() => readStoredTheme());
  const [statusState, setStatusState] = useState<LoadState>({ kind: "loading" });

  const loadStatus = useCallback(async (signal?: AbortSignal) => {
    setStatusState({ kind: "loading" });
    try {
      const data = await fetchSetupStatus(signal);
      setStatusState({ kind: "ready", data });
    } catch (error) {
      if (signal?.aborted) {
        return;
      }
      const message =
        error instanceof Error ? error.message : "Tidak dapat terhubung ke server lokal.";
      setStatusState({ kind: "error", message });
    }
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    void loadStatus(controller.signal);
    return () => controller.abort();
  }, [loadStatus]);

  const handleToggleTheme = () => {
    setTheme((prev) => toggleTheme(prev));
  };

  const bridgeActive = isWebViewBridgeAvailable();

  return (
    <div className="min-h-screen flex flex-col bg-[var(--bg-canvas)] text-[var(--ink-primary)]">
      <header className="border-b border-[var(--border)] bg-[var(--bg-subtle)]">
        <div className="mx-auto flex max-w-5xl items-center justify-between gap-4 px-6 py-4">
          <div className="flex items-center gap-3 min-w-0">
            <img
              src="/icon.png"
              alt="Logo MagangLog Portal"
              width={32}
              height={32}
              className="rounded-[6px] shrink-0"
            />
            <div className="min-w-0">
              <p className="text-sm font-semibold leading-tight text-[var(--ink-primary)]">
                MagangLog Portal
              </p>
              <p className="text-xs leading-tight text-[var(--ink-secondary)]">
                Ruang Kerja Logbook Harian
              </p>
            </div>
          </div>

          <button
            type="button"
            onClick={handleToggleTheme}
            aria-label={theme === "light" ? "Aktifkan tema gelap" : "Aktifkan tema terang"}
            className="inline-flex min-h-[38px] items-center gap-2 rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-3 text-sm font-medium text-[var(--ink-primary)] hover:bg-[var(--navy-soft)]"
          >
            {theme === "light" ? <MoonIcon size={16} /> : <SunIcon size={16} />}
            <span>{theme === "light" ? "Gelap" : "Terang"}</span>
          </button>
        </div>
      </header>

      <main className="mx-auto flex w-full max-w-5xl flex-1 flex-col gap-6 px-6 py-10">
        <div className="space-y-2">
          <h1 className="font-editorial text-3xl font-medium tracking-tight text-[var(--ink-primary)]">
            Fondasi Antarmuka Siap
          </h1>
          <p className="max-w-2xl text-sm leading-relaxed text-[var(--ink-secondary)]">
            Halaman awal ini memastikan koneksi antara server lokal, tipografi luring, token tema
            terang dan gelap, serta jembatan desktop berjalan baik sebelum modul ruang kerja
            ditambahkan.
          </p>
        </div>

        <section
          aria-labelledby="status-heading"
          className="rounded-[var(--radius-sheet)] border border-[var(--border)] bg-[var(--bg-surface)] p-6 shadow-[var(--shadow-sheet)]"
        >
          <div className="flex flex-wrap items-start justify-between gap-4">
            <div className="space-y-1">
              <h2
                id="status-heading"
                className="font-editorial text-xl font-medium text-[var(--ink-primary)]"
              >
                Status Konfigurasi Lokal
              </h2>
              <p className="text-sm text-[var(--ink-secondary)]">
                Ringkasan kesiapan aplikasi Anda saat ini.
              </p>
            </div>

            <button
              type="button"
              onClick={() => void loadStatus()}
              disabled={statusState.kind === "loading"}
              className="inline-flex min-h-[38px] items-center gap-2 rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-3 text-sm font-medium text-[var(--ink-primary)] hover:bg-[var(--navy-soft)] disabled:opacity-60"
            >
              <RefreshIcon size={16} />
              <span>Cek Ulang</span>
            </button>
          </div>

          <div className="mt-5">
            {statusState.kind === "loading" && (
              <div
                role="status"
                className="rounded-[var(--radius-control)] bg-[var(--status-info-bg)] px-4 py-3 text-sm font-medium text-[var(--status-info-ink)]"
              >
                Memeriksa status konfigurasi dari server lokal...
              </div>
            )}

            {statusState.kind === "error" && (
              <div
                role="alert"
                className="flex flex-wrap items-center justify-between gap-3 rounded-[var(--radius-control)] bg-[var(--status-danger-bg)] px-4 py-3 text-sm text-[var(--status-danger-ink)]"
              >
                <div className="flex items-center gap-2">
                  <AlertIcon size={18} />
                  <span>{statusState.message}</span>
                </div>
                <button
                  type="button"
                  onClick={() => void loadStatus()}
                  className="inline-flex min-h-[34px] items-center rounded-[var(--radius-chip)] border border-[var(--status-danger-ink)] px-3 text-xs font-semibold text-[var(--status-danger-ink)]"
                >
                  Coba Lagi
                </button>
              </div>
            )}

            {statusState.kind === "ready" && (
              <dl className="grid gap-4 sm:grid-cols-2">
                <div className="rounded-[var(--radius-control)] bg-[var(--bg-subtle)] p-4">
                  <dt className="text-xs font-medium text-[var(--ink-muted)]">
                    Status Pengaturan Awal
                  </dt>
                  <dd className="mt-2 flex items-center gap-2">
                    <span
                      className={`inline-flex items-center gap-1.5 rounded-[var(--radius-pill)] px-2.5 py-1 text-xs font-semibold ${
                        statusState.data.configured
                          ? "bg-[var(--status-success-bg)] text-[var(--status-success-ink)]"
                          : "bg-[var(--status-warn-bg)] text-[var(--status-warn-ink)]"
                      }`}
                    >
                      {statusState.data.configured ? (
                        <CheckIcon size={14} />
                      ) : (
                        <AlertIcon size={14} />
                      )}
                      {statusState.data.configured ? "Siap Digunakan" : "Perlu Pengaturan Awal"}
                    </span>
                  </dd>
                </div>

                <div className="rounded-[var(--radius-control)] bg-[var(--bg-subtle)] p-4">
                  <dt className="text-xs font-medium text-[var(--ink-muted)]">Mode Lingkungan</dt>
                  <dd className="mt-2 text-sm font-medium text-[var(--ink-primary)]">
                    {bridgeActive ? "Jendela Desktop WebView2" : "Peramban Standar (Fallback)"}
                  </dd>
                </div>

                <div className="rounded-[var(--radius-control)] bg-[var(--bg-subtle)] p-4 sm:col-span-2">
                  <dt className="text-xs font-medium text-[var(--ink-muted)]">
                    Lokasi Berkas Konfigurasi
                  </dt>
                  <dd className="font-mono-tabular mt-1.5 break-all text-xs text-[var(--ink-secondary)]">
                    {statusState.data.config_path}
                  </dd>
                </div>
              </dl>
            )}
          </div>
        </section>
      </main>
    </div>
  );
}

export default App;
