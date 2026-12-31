import { useId, useState } from "react";
import {
  canSaveDraft,
  getFieldValidation,
  isDraftReadyForSubmit,
  KEHADIRAN_OPTIONS,
  MAX_ENTRY_CHARS,
  MIN_ENTRY_CHARS,
  type DraftFields,
} from "../lib/today";
import { AlertIcon, CheckIcon, RefreshIcon } from "./Icons";

export type SubmitStepState = "pending" | "active" | "done" | "error";

export interface SubmitProgress {
  steps: [SubmitStepState, SubmitStepState, SubmitStepState];
  message: string;
}

export interface SheetFeedback {
  tone: "success" | "info" | "error";
  message: string;
}

export interface DraftEditorSheetProps {
  fields: DraftFields;
  onChangeField: (field: keyof DraftFields, value: string) => void;
  offline: boolean;
  isBusy: boolean;
  activeAction: "save" | "draft" | "approve" | null;
  validationErrors: string[];
  feedback: SheetFeedback | null;
  submitProgress: SubmitProgress | null;
  onSaveDraft: () => void;
  onRegenerateDraft: () => void;
  onApproveAndSubmit: () => void;
}

const SUBMIT_STEP_LABELS = [
  "Mengisi formulir",
  "Mengirim ke portal",
  "Verifikasi halaman",
] as const;

interface TextFieldConfig {
  key: "aktivitas" | "pembelajaran" | "kendala";
  label: string;
  placeholder: string;
  rows: number;
}

const TEXT_FIELDS: readonly TextFieldConfig[] = [
  {
    key: "aktivitas",
    label: "Aktivitas Utama",
    placeholder: "Tuliskan kegiatan utama yang Anda kerjakan hari ini secara spesifik.",
    rows: 5,
  },
  {
    key: "pembelajaran",
    label: "Pembelajaran",
    placeholder: "Tuliskan ilmu, teknik, atau wawasan baru yang Anda peroleh hari ini.",
    rows: 4,
  },
  {
    key: "kendala",
    label: "Kendala & Solusi",
    placeholder: "Tuliskan hambatan yang dihadapi serta langkah penyelesaiannya.",
    rows: 4,
  },
];

function counterToneClass(value: string, touched: boolean): string {
  const v = getFieldValidation(value);
  if (v.isTooLong) {
    return "text-[var(--status-danger-ink)]";
  }
  if (v.isValid) {
    return "text-[var(--status-success-ink)]";
  }
  if (touched || v.trimmedLength > 0) {
    return "text-[var(--status-warn-ink)]";
  }
  return "text-[var(--ink-muted)]";
}

function counterHintText(value: string, touched: boolean): string {
  const v = getFieldValidation(value);
  if (v.isTooLong) {
    return `Melebihi batas ${MAX_ENTRY_CHARS} karakter`;
  }
  if (v.isValid) {
    return "Siap dikirim";
  }
  if (touched || v.trimmedLength > 0) {
    return `Kurang ${MIN_ENTRY_CHARS - v.trimmedLength} karakter lagi`;
  }
  return `Minimal ${MIN_ENTRY_CHARS} karakter`;
}

export function DraftEditorSheet({
  fields,
  onChangeField,
  offline,
  isBusy,
  activeAction,
  validationErrors,
  feedback,
  submitProgress,
  onSaveDraft,
  onRegenerateDraft,
  onApproveAndSubmit,
}: DraftEditorSheetProps) {
  const idPrefix = useId();
  const [touched, setTouched] = useState<Record<string, boolean>>({});

  const saveAllowed = !offline && !isBusy && canSaveDraft(fields);
  const regenerateAllowed = !offline && !isBusy;
  const approveAllowed = !offline && !isBusy && isDraftReadyForSubmit(fields);

  const handleBlur = (key: string) => {
    setTouched((prev) => (prev[key] ? prev : { ...prev, [key]: true }));
  };

  return (
    <section
      aria-labelledby={`${idPrefix}-sheet-heading`}
      className="rounded-[var(--radius-sheet)] border border-[var(--border)] bg-[var(--bg-surface)] p-5 sm:p-6 shadow-[var(--shadow-sheet)]"
    >
      <div className="flex flex-wrap items-baseline justify-between gap-3 border-b border-[var(--border)] pb-4">
        <div className="space-y-0.5">
          <h2
            id={`${idPrefix}-sheet-heading`}
            className="font-editorial text-xl font-medium text-[var(--ink-primary)]"
          >
            Lembar Draf Harian
          </h2>
          <p className="text-xs text-[var(--ink-secondary)]">
            Setiap kolom memerlukan 100 hingga 5000 karakter agar siap dikirim ke portal Monev.
          </p>
        </div>

        <div className="flex items-center gap-2.5">
          <label
            htmlFor={`${idPrefix}-kehadiran`}
            className="text-xs font-medium text-[var(--ink-secondary)]"
          >
            Kehadiran
          </label>
          <select
            id={`${idPrefix}-kehadiran`}
            value={fields.kehadiran}
            disabled={offline || isBusy}
            onChange={(event) => onChangeField("kehadiran", event.target.value)}
            className="min-h-[38px] rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-3 text-sm font-medium text-[var(--ink-primary)] disabled:opacity-60"
          >
            {KEHADIRAN_OPTIONS.map((option) => (
              <option key={option} value={option}>
                {option}
              </option>
            ))}
          </select>
        </div>
      </div>

      <div className="mt-5 space-y-5">
        {TEXT_FIELDS.map((config) => {
          const inputId = `${idPrefix}-${config.key}`;
          const helperId = `${idPrefix}-${config.key}-hint`;
          const value = fields[config.key];
          const isTouched = Boolean(touched[config.key]);
          const validation = getFieldValidation(value);
          const toneClass = counterToneClass(value, isTouched);
          const hint = counterHintText(value, isTouched);

          return (
            <div key={config.key} className="space-y-1.5">
              <div className="flex flex-wrap items-baseline justify-between gap-2">
                <label
                  htmlFor={inputId}
                  className="text-sm font-semibold text-[var(--ink-primary)]"
                >
                  {config.label}
                </label>
                <span
                  id={helperId}
                  className={`font-mono-tabular text-xs font-medium ${toneClass}`}
                >
                  {validation.trimmedLength} / {MAX_ENTRY_CHARS} karakter
                </span>
              </div>

              <textarea
                id={inputId}
                rows={config.rows}
                value={value}
                disabled={offline || isBusy}
                aria-describedby={helperId}
                aria-invalid={validation.isTooLong || (isTouched && validation.isTooShort)}
                placeholder={config.placeholder}
                onChange={(event) => onChangeField(config.key, event.target.value)}
                onBlur={() => handleBlur(config.key)}
                className="w-full resize-y rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-3.5 py-2.5 text-sm leading-relaxed text-[var(--ink-primary)] placeholder:text-[var(--ink-muted)] disabled:bg-[var(--bg-subtle)] disabled:opacity-70"
              />

              <p className={`text-xs ${toneClass}`}>{hint}</p>
            </div>
          );
        })}
      </div>

      {validationErrors.length > 0 && (
        <div
          role="alert"
          className="mt-5 rounded-[var(--radius-control)] bg-[var(--status-warn-bg)] px-4 py-3 text-sm text-[var(--status-warn-ink)]"
        >
          <p className="font-semibold">Perlu penyesuaian sebelum pengiriman:</p>
          <ul className="mt-1 list-disc space-y-0.5 pl-5 text-xs leading-relaxed">
            {validationErrors.map((err, index) => (
              <li key={`${index}-${err}`}>{err}</li>
            ))}
          </ul>
        </div>
      )}

      {feedback && (
        <div
          role={feedback.tone === "error" ? "alert" : "status"}
          className={`mt-5 flex items-start gap-2.5 rounded-[var(--radius-control)] px-4 py-3 text-sm ${
            feedback.tone === "success"
              ? "bg-[var(--status-success-bg)] text-[var(--status-success-ink)]"
              : feedback.tone === "error"
                ? "bg-[var(--status-danger-bg)] text-[var(--status-danger-ink)]"
                : "bg-[var(--status-info-bg)] text-[var(--status-info-ink)]"
          }`}
        >
          <span className="mt-0.5 shrink-0">
            {feedback.tone === "success" ? (
              <CheckIcon size={16} />
            ) : (
              <AlertIcon size={16} />
            )}
          </span>
          <span className="leading-relaxed">{feedback.message}</span>
        </div>
      )}

      {submitProgress && (
        <div
          aria-live="polite"
          className="mt-5 rounded-[var(--radius-control)] border border-[var(--border)] bg-[var(--bg-subtle)] p-4"
        >
          <p className="text-xs font-semibold text-[var(--ink-primary)]">
            {submitProgress.message}
          </p>
          <ol className="mt-3 grid gap-2 sm:grid-cols-3">
            {SUBMIT_STEP_LABELS.map((label, idx) => {
              const state = submitProgress.steps[idx];
              const badgeClass =
                state === "done"
                  ? "bg-[var(--status-success-bg)] text-[var(--status-success-ink)]"
                  : state === "active"
                    ? "bg-[var(--status-info-bg)] text-[var(--status-info-ink)]"
                    : state === "error"
                      ? "bg-[var(--status-danger-bg)] text-[var(--status-danger-ink)]"
                      : "bg-[var(--status-neutral-bg)] text-[var(--status-neutral-ink)]";

              return (
                <li
                  key={label}
                  className="flex items-center gap-2 text-xs font-medium text-[var(--ink-secondary)]"
                >
                  <span
                    className={`font-mono-tabular inline-flex h-6 w-6 shrink-0 items-center justify-center rounded-[var(--radius-pill)] text-[11px] font-semibold ${badgeClass}`}
                  >
                    {state === "done" ? (
                      <CheckIcon size={13} />
                    ) : state === "error" ? (
                      <AlertIcon size={13} />
                    ) : (
                      idx + 1
                    )}
                  </span>
                  <span
                    className={
                      state === "active" || state === "done"
                        ? "text-[var(--ink-primary)]"
                        : state === "error"
                          ? "text-[var(--status-danger-ink)]"
                          : "text-[var(--ink-muted)]"
                    }
                  >
                    {label}
                  </span>
                </li>
              );
            })}
          </ol>
        </div>
      )}

      <div className="mt-6 flex flex-wrap items-center justify-between gap-3 border-t border-[var(--border)] pt-5">
        <div className="flex flex-wrap items-center gap-2.5">
          <button
            type="button"
            disabled={!saveAllowed}
            onClick={onSaveDraft}
            className="inline-flex min-h-[40px] items-center justify-center rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-4 text-sm font-medium text-[var(--ink-primary)] whitespace-nowrap hover:bg-[var(--navy-soft)] disabled:opacity-55"
          >
            {activeAction === "save" ? "Menyimpan..." : "Simpan Draf"}
          </button>

          <button
            type="button"
            disabled={!regenerateAllowed}
            onClick={onRegenerateDraft}
            className="inline-flex min-h-[40px] items-center justify-center gap-2 rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-4 text-sm font-medium text-[var(--ink-primary)] whitespace-nowrap hover:bg-[var(--navy-soft)] disabled:opacity-55"
          >
            <RefreshIcon size={15} />
            <span>{activeAction === "draft" ? "Membuat Draf..." : "Buat Ulang Draf"}</span>
          </button>
        </div>

        <button
          type="button"
          disabled={!approveAllowed}
          onClick={onApproveAndSubmit}
          className="inline-flex min-h-[42px] items-center justify-center rounded-[var(--radius-control)] bg-[var(--teal)] px-5 text-sm font-semibold text-[var(--teal-ink)] whitespace-nowrap hover:bg-[var(--teal-hover)] disabled:opacity-55"
        >
          {activeAction === "approve" ? "Mengirim ke Portal..." : "Setujui & Kirim ke Portal"}
        </button>
      </div>
    </section>
  );
}
