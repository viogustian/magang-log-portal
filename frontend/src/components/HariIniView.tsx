import { useCallback, useEffect, useRef, useState, type MouseEvent } from "react";
import {
  approveEntry,
  DEFAULT_PORTAL_URL,
  fetchTodayEntry,
  fetchTodayEvidence,
  fetchTodayStatus,
  regenerateEntryDraft,
  saveEntryEdit,
  type EntryDetail,
  type EvidenceItem,
  type TodayStatus,
} from "../lib/api";
import { isWebViewBridgeAvailable, openExternalUrl } from "../lib/bridge";
import {
  EMPTY_DRAFT_FIELDS,
  formatIndonesianDate,
  getTodayIsoDate,
  POLL_INTERVAL_MS,
  resolveStatusPresentation,
  statusToneClass,
  type DraftFields,
} from "../lib/today";
import {
  DraftEditorSheet,
  type SheetFeedback,
  type SubmitProgress,
} from "./DraftEditorSheet";
import { EvidenceTimeline } from "./EvidenceTimeline";
import { AlertIcon, ExternalLinkIcon, RefreshIcon } from "./Icons";
import { QuickReflectionNote } from "./QuickReflectionNote";

function entryToFields(entry: EntryDetail | null): DraftFields {
  if (!entry) {
    return { ...EMPTY_DRAFT_FIELDS };
  }
  return {
    kehadiran: entry.kehadiran || "Hadir",
    aktivitas: entry.aktivitas || "",
    pembelajaran: entry.pembelajaran || "",
    kendala: entry.kendala || "",
  };
}

function getErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof Error && error.message.trim().length > 0) {
    return error.message.trim();
  }
  return fallback;
}

export function HariIniView() {
  const [loading, setLoading] = useState(true);
  const [offlineMessage, setOfflineMessage] = useState<string | null>(null);
  const [todayStatus, setTodayStatus] = useState<TodayStatus | null>(null);
  const [evidenceItems, setEvidenceItems] = useState<EvidenceItem[]>([]);
  const [evidenceLoading, setEvidenceLoading] = useState(true);
  const [evidenceError, setEvidenceError] = useState<string | null>(null);
  const [hasActiveEntry, setHasActiveEntry] = useState(false);
  const [forceDraftEditor, setForceDraftEditor] = useState(false);
  const [fields, setFields] = useState<DraftFields>({ ...EMPTY_DRAFT_FIELDS });
  const [validationErrors, setValidationErrors] = useState<string[]>([]);
  const [feedback, setFeedback] = useState<SheetFeedback | null>(null);
  const [activeAction, setActiveAction] = useState<"save" | "draft" | "approve" | null>(null);
  const [submitProgress, setSubmitProgress] = useState<SubmitProgress | null>(null);

  const isDirtyRef = useRef(false);

  const loadEvidence = useCallback(
    async (signal?: AbortSignal, options?: { silent?: boolean }) => {
      if (!options?.silent) {
        setEvidenceLoading(true);
      }
      try {
        const items = await fetchTodayEvidence(signal);
        if (signal?.aborted) {
          return;
        }
        setEvidenceItems(items);
        setEvidenceError(null);
      } catch (error) {
        if (signal?.aborted) {
          return;
        }
        setEvidenceError(
          getErrorMessage(error, "Gagal memuat linimasa bukti dari server lokal."),
        );
      } finally {
        if (!signal?.aborted && !options?.silent) {
          setEvidenceLoading(false);
        }
      }
    },
    [],
  );

  const loadWorkspace = useCallback(
    async (signal?: AbortSignal, options?: { silent?: boolean }) => {
      if (!options?.silent) {
        setLoading(true);
      }
      try {
        const [status, entry] = await Promise.all([
          fetchTodayStatus(signal),
          fetchTodayEntry(signal),
        ]);
        if (signal?.aborted) {
          return;
        }
        setTodayStatus(status);
        setHasActiveEntry(entry !== null);
        setOfflineMessage(null);
        if (entry && !isDirtyRef.current) {
          setFields(entryToFields(entry));
          setValidationErrors(entry.validation_errors ?? []);
        }
      } catch (error) {
        if (signal?.aborted) {
          return;
        }
        setOfflineMessage(
          getErrorMessage(error, "Tidak dapat terhubung ke server lokal. Pastikan aplikasi berjalan."),
        );
      } finally {
        if (!signal?.aborted && !options?.silent) {
          setLoading(false);
        }
      }
    },
    [],
  );

  const pollStatusOnly = useCallback(async (signal?: AbortSignal) => {
    try {
      const status = await fetchTodayStatus(signal);
      if (signal?.aborted) {
        return;
      }
      setTodayStatus(status);
      setOfflineMessage(null);
    } catch (error) {
      if (signal?.aborted) {
        return;
      }
      setOfflineMessage(
        getErrorMessage(error, "Tidak dapat terhubung ke server lokal."),
      );
    }
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    void loadWorkspace(controller.signal);
    void loadEvidence(controller.signal);

    const intervalId = window.setInterval(() => {
      void pollStatusOnly(controller.signal);
    }, POLL_INTERVAL_MS);

    return () => {
      controller.abort();
      window.clearInterval(intervalId);
    };
  }, [loadWorkspace, loadEvidence, pollStatusOnly]);

  const handleFieldChange = (field: keyof DraftFields, value: string) => {
    isDirtyRef.current = true;
    setFields((prev) => ({ ...prev, [field]: value }));
  };

  const handleSaveDraft = async () => {
    setActiveAction("save");
    setFeedback(null);
    try {
      const result = await saveEntryEdit({
        work_date: todayStatus?.target_date,
        kehadiran: fields.kehadiran,
        aktivitas: fields.aktivitas,
        pembelajaran: fields.pembelajaran,
        kendala: fields.kendala,
      });
      isDirtyRef.current = false;
      setHasActiveEntry(true);
      setForceDraftEditor(false);
      setFields(entryToFields(result.updated_entry));
      setValidationErrors(result.validation_errors ?? []);
      setFeedback({
        tone: result.validation_passed ? "success" : "info",
        message: result.validation_passed
          ? "Draf tersimpan dan siap dikirim ke portal."
          : "Draf tersimpan. Periksa kembali catatan validasi sebelum mengirim.",
      });
    } catch (error) {
      setFeedback({
        tone: "error",
        message: getErrorMessage(error, "Gagal menyimpan draf ke server lokal."),
      });
    } finally {
      setActiveAction(null);
    }
  };

  const handleRegenerateDraft = async () => {
    setActiveAction("draft");
    setFeedback(null);
    setSubmitProgress(null);
    try {
      const result = await regenerateEntryDraft(todayStatus?.target_date);
      isDirtyRef.current = false;
      setHasActiveEntry(true);
      setForceDraftEditor(false);
      setFields(entryToFields(result.draft));
      setValidationErrors(result.validation_errors ?? []);
      setFeedback({
        tone: "success",
        message: "Bukti terbaru diperbarui dan draf harian siap ditinjau.",
      });
      await Promise.all([pollStatusOnly(), loadEvidence(undefined, { silent: true })]);
    } catch (error) {
      setFeedback({
        tone: "error",
        message: getErrorMessage(
          error,
          "Pembuatan ulang draf gagal. Pastikan Antigravity CLI (agy) terpasang dan sudah login.",
        ),
      });
    } finally {
      setActiveAction(null);
    }
  };

  const handleApproveAndSubmit = async () => {
    const workDate = todayStatus?.target_date;
    setActiveAction("approve");
    setFeedback(null);
    setSubmitProgress({
      steps: ["active", "pending", "pending"],
      message: "Menyimpan perubahan dan menyiapkan formulir laporan...",
    });

    try {
      await saveEntryEdit({
        work_date: workDate,
        kehadiran: fields.kehadiran,
        aktivitas: fields.aktivitas,
        pembelajaran: fields.pembelajaran,
        kendala: fields.kendala,
      });
      isDirtyRef.current = false;
    } catch (error) {
      setSubmitProgress({
        steps: ["error", "pending", "pending"],
        message: "Gagal menyiapkan formulir sebelum pengiriman.",
      });
      setFeedback({
        tone: "error",
        message: getErrorMessage(error, "Gagal menyimpan perubahan draf sebelum kirim."),
      });
      setActiveAction(null);
      return;
    }

    setSubmitProgress({
      steps: ["done", "active", "pending"],
      message: "Mengirim laporan ke portal Monev MagangHub...",
    });

    try {
      const response = await approveEntry(workDate);
      if (!response.success) {
        setSubmitProgress({
          steps: ["done", "error", "pending"],
          message: "Pengiriman ke portal belum berhasil.",
        });
        setFeedback({
          tone: "error",
          message:
            response.error_message || "Portal menolak atau gagal menerima pengiriman laporan.",
        });
        setActiveAction(null);
        return;
      }
    } catch (error) {
      setSubmitProgress({
        steps: ["done", "error", "pending"],
        message: "Pengiriman ke portal terhenti karena kendala.",
      });
      setFeedback({
        tone: "error",
        message: getErrorMessage(error, "Gagal mengirim laporan ke portal Monev."),
      });
      setActiveAction(null);
      return;
    }

    setSubmitProgress({
      steps: ["done", "done", "active"],
      message: "Memverifikasi status terbaru dari server lokal...",
    });

    await pollStatusOnly();
    setSubmitProgress({
      steps: ["done", "done", "done"],
      message: "Laporan telah dikirim dan status halaman diperbarui.",
    });
    setFeedback({
      tone: "success",
      message: "Laporan harian Anda berhasil dikirim ke portal Monev MagangHub.",
    });
    setActiveAction(null);
  };

  const handleOpenPortalClick = (event: MouseEvent<HTMLAnchorElement>) => {
    if (isWebViewBridgeAvailable()) {
      event.preventDefault();
      void openExternalUrl(DEFAULT_PORTAL_URL);
    }
  };

  const offline = Boolean(offlineMessage);
  const isBusy = activeAction !== null;
  const activeIsoDate = todayStatus?.target_date || getTodayIsoDate();
  const displayDate = formatIndonesianDate(activeIsoDate);
  const statusPresentation = resolveStatusPresentation({
    loading,
    offline,
    status: todayStatus?.status,
  });
  const showFallbackNote =
    !loading &&
    !offline &&
    todayStatus?.status.trim().toUpperCase() === "PERLU_INPUT" &&
    !hasActiveEntry &&
    !forceDraftEditor;

  const handleNoteSaved = async () => {
    setFeedback({
      tone: "success",
      message:
        "Catatan refleksi tersimpan. Anda dapat memperbarui draf atau melanjutkan penulisan.",
    });
    await Promise.all([
      loadWorkspace(undefined, { silent: true }),
      loadEvidence(undefined, { silent: true }),
    ]);
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0 space-y-2">
          <h1 className="font-editorial text-2xl sm:text-3xl font-medium tracking-tight text-[var(--ink-primary)]">
            {displayDate}
          </h1>
          <div className="flex flex-wrap items-center gap-2.5">
            <span
              role="status"
              className={`inline-flex items-center rounded-[var(--radius-pill)] px-3 py-1 text-xs font-semibold ${statusToneClass(
                statusPresentation.tone,
              )}`}
            >
              {statusPresentation.label}
            </span>
            {todayStatus?.holiday_name && (
              <span className="text-xs text-[var(--ink-secondary)]">
                {todayStatus.holiday_name}
              </span>
            )}
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <button
            type="button"
            disabled={offline || isBusy || loading}
            onClick={() => void handleRegenerateDraft()}
            className="inline-flex min-h-[40px] items-center justify-center gap-2 rounded-[var(--radius-control)] bg-[var(--navy)] px-4 text-sm font-medium text-[var(--navy-ink)] whitespace-nowrap hover:bg-[var(--navy-hover)] disabled:opacity-55"
          >
            <RefreshIcon size={15} />
            <span>{activeAction === "draft" ? "Memperbarui..." : "Perbarui Bukti & Draf"}</span>
          </button>

          <a
            href={DEFAULT_PORTAL_URL}
            target="_blank"
            rel="noopener noreferrer"
            onClick={handleOpenPortalClick}
            className="inline-flex min-h-[40px] items-center justify-center gap-2 rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-4 text-sm font-medium text-[var(--ink-primary)] whitespace-nowrap hover:bg-[var(--navy-soft)] hover:text-[var(--navy)]"
          >
            <span>Buka Portal Monev</span>
            <ExternalLinkIcon size={15} />
          </a>
        </div>
      </div>

      {offlineMessage && (
        <div
          role="alert"
          className="flex flex-wrap items-center justify-between gap-3 rounded-[var(--radius-control)] border border-[var(--status-danger-ink)]/25 bg-[var(--status-danger-bg)] px-4 py-3 text-sm text-[var(--status-danger-ink)]"
        >
          <div className="flex items-start gap-2.5 min-w-0">
            <span className="mt-0.5 shrink-0">
              <AlertIcon size={18} />
            </span>
            <span className="leading-relaxed">{offlineMessage}</span>
          </div>
          <button
            type="button"
            onClick={() => {
              void loadWorkspace();
              void loadEvidence();
            }}
            className="inline-flex min-h-[36px] shrink-0 items-center rounded-[var(--radius-chip)] border border-[var(--status-danger-ink)] px-3 text-xs font-semibold text-[var(--status-danger-ink)] hover:opacity-85"
          >
            Coba Lagi
          </button>
        </div>
      )}

      <div className="grid items-start gap-6 min-[1060px]:grid-cols-[minmax(0,1.6fr)_minmax(0,1fr)]">
        <div className="min-w-0">
          {showFallbackNote ? (
            <QuickReflectionNote
              workDate={activeIsoDate}
              offline={offline}
              onNoteSaved={handleNoteSaved}
              onSwitchToEditor={() => setForceDraftEditor(true)}
            />
          ) : (
            <DraftEditorSheet
              fields={fields}
              onChangeField={handleFieldChange}
              offline={offline}
              isBusy={isBusy}
              activeAction={activeAction}
              validationErrors={validationErrors}
              feedback={feedback}
              submitProgress={submitProgress}
              onSaveDraft={() => void handleSaveDraft()}
              onRegenerateDraft={() => void handleRegenerateDraft()}
              onApproveAndSubmit={() => void handleApproveAndSubmit()}
            />
          )}
        </div>

        <EvidenceTimeline
          items={evidenceItems}
          loading={evidenceLoading}
          errorMessage={evidenceError}
          onRetry={() => void loadEvidence()}
        />
      </div>
    </div>
  );
}
