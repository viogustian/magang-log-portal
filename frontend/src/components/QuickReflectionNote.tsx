import { useId, useState, type FormEvent } from "react";
import { createReflectionNote, type NoteCategory } from "../lib/api";
import { MAX_ENTRY_CHARS } from "../lib/today";
import { AlertIcon, CheckIcon } from "./Icons";

interface CategoryOption {
  value: NoteCategory;
  label: string;
}

const CATEGORY_OPTIONS: readonly CategoryOption[] = [
  { value: "aktivitas", label: "Aktivitas" },
  { value: "pembelajaran", label: "Pembelajaran" },
  { value: "kendala", label: "Kendala" },
];

export interface QuickReflectionNoteProps {
  workDate: string;
  offline: boolean;
  onNoteSaved: () => Promise<void> | void;
  onSwitchToEditor: () => void;
}

export function QuickReflectionNote({
  workDate,
  offline,
  onNoteSaved,
  onSwitchToEditor,
}: QuickReflectionNoteProps) {
  const idPrefix = useId();
  const [category, setCategory] = useState<NoteCategory>("aktivitas");
  const [note, setNote] = useState("");
  const [touched, setTouched] = useState(false);
  const [submitAttempted, setSubmitAttempted] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const trimmedLength = note.trim().length;
  const isEmpty = trimmedLength === 0;
  const isTooLong = trimmedLength > MAX_ENTRY_CHARS;
  const showValidationError = (touched || submitAttempted) && (isEmpty || isTooLong);

  let validationMessage: string | null = null;
  if (showValidationError) {
    validationMessage = isEmpty
      ? "Catatan refleksi tidak boleh kosong."
      : `Catatan refleksi melebihi batas ${MAX_ENTRY_CHARS} karakter.`;
  }

  const counterToneClass = isTooLong
    ? "text-[var(--status-danger-ink)]"
    : showValidationError
      ? "text-[var(--status-danger-ink)]"
      : trimmedLength > 0
        ? "text-[var(--status-success-ink)]"
        : "text-[var(--ink-muted)]";

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setSubmitAttempted(true);
    setSuccessMessage(null);
    setErrorMessage(null);

    if (offline || submitting) {
      return;
    }

    if (isEmpty || isTooLong) {
      return;
    }

    setSubmitting(true);
    try {
      await createReflectionNote({
        work_date: workDate,
        category,
        note: note.trim(),
      });
      setNote("");
      setTouched(false);
      setSubmitAttempted(false);
      setSuccessMessage(
        "Catatan refleksi tersimpan. Bukti hari ini sedang diperbarui agar siap dibuat menjadi draf.",
      );
      await onNoteSaved();
    } catch (error) {
      const detail =
        error instanceof Error && error.message.trim().length > 0
          ? error.message.trim()
          : "Gagal menyimpan catatan refleksi ke server lokal.";
      setErrorMessage(detail);
    } finally {
      setSubmitting(false);
    }
  };

  const textareaId = `${idPrefix}-note`;
  const counterId = `${idPrefix}-counter`;
  const errorId = `${idPrefix}-validation`;

  return (
    <section
      aria-labelledby={`${idPrefix}-heading`}
      className="rounded-[var(--radius-sheet)] border border-[var(--border)] bg-[var(--bg-surface)] p-5 sm:p-6 shadow-[var(--shadow-sheet)]"
    >
      <div className="space-y-2 border-b border-[var(--border)] pb-4">
        <h2
          id={`${idPrefix}-heading`}
          className="font-editorial text-xl font-medium text-[var(--ink-primary)]"
        >
          Catatan Refleksi Cepat
        </h2>
        <div className="flex items-start gap-2.5 rounded-[var(--radius-control)] bg-[var(--status-warn-bg)] px-4 py-3 text-sm text-[var(--status-warn-ink)]">
          <span className="mt-0.5 shrink-0">
            <AlertIcon size={17} />
          </span>
          <p className="leading-relaxed">
            Belum ditemukan bukti aktivitas yang cukup untuk hari ini. Tambahkan catatan singkat
            mengenai pekerjaan Anda agar draf logbook dapat disusun secara akurat.
          </p>
        </div>
      </div>

      <form onSubmit={(event) => void handleSubmit(event)} noValidate className="mt-5 space-y-5">
        <fieldset className="space-y-2">
          <legend className="text-sm font-semibold text-[var(--ink-primary)]">
            Kategori Catatan
          </legend>
          <div className="grid grid-cols-1 gap-2 sm:grid-cols-3">
            {CATEGORY_OPTIONS.map((option) => {
              const selected = category === option.value;
              const radioId = `${idPrefix}-cat-${option.value}`;
              return (
                <label
                  key={option.value}
                  htmlFor={radioId}
                  className={[
                    "flex min-h-[42px] items-center gap-2.5 rounded-[var(--radius-control)] border px-3.5 text-sm font-medium",
                    selected
                      ? "border-[var(--navy)] bg-[var(--navy-soft)] text-[var(--navy)]"
                      : "border-[var(--border-strong)] bg-[var(--bg-surface)] text-[var(--ink-secondary)] hover:bg-[var(--bg-subtle)] hover:text-[var(--ink-primary)]",
                  ].join(" ")}
                >
                  <input
                    id={radioId}
                    type="radio"
                    name={`${idPrefix}-category`}
                    value={option.value}
                    checked={selected}
                    disabled={offline || submitting}
                    onChange={() => setCategory(option.value)}
                    className="h-4 w-4 accent-[var(--navy)]"
                  />
                  <span>{option.label}</span>
                </label>
              );
            })}
          </div>
        </fieldset>

        <div className="space-y-1.5">
          <div className="flex flex-wrap items-baseline justify-between gap-2">
            <label
              htmlFor={textareaId}
              className="text-sm font-semibold text-[var(--ink-primary)]"
            >
              Isi Catatan Refleksi
            </label>
            <span
              id={counterId}
              className={`font-mono-tabular text-xs font-medium ${counterToneClass}`}
            >
              {trimmedLength} / {MAX_ENTRY_CHARS} karakter
            </span>
          </div>

          <textarea
            id={textareaId}
            rows={5}
            value={note}
            disabled={offline || submitting}
            aria-invalid={showValidationError}
            aria-describedby={validationMessage ? `${counterId} ${errorId}` : counterId}
            placeholder="Contoh: Meninjau dokumentasi API pembayaran, memperbaiki validasi input formulir, dan berdiskusi dengan mentor terkait alur pengujian."
            onChange={(event) => {
              setNote(event.target.value);
              if (errorMessage) {
                setErrorMessage(null);
              }
            }}
            onBlur={() => setTouched(true)}
            className="w-full resize-y rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-3.5 py-2.5 text-sm leading-relaxed text-[var(--ink-primary)] placeholder:text-[var(--ink-muted)] disabled:bg-[var(--bg-subtle)] disabled:opacity-70"
          />

          {validationMessage ? (
            <p
              id={errorId}
              role="alert"
              className="text-xs font-medium text-[var(--status-danger-ink)]"
            >
              {validationMessage}
            </p>
          ) : (
            <p className="text-xs text-[var(--ink-muted)]">Tuliskan 1 hingga 5000 karakter.</p>
          )}
        </div>

        {errorMessage && (
          <div
            role="alert"
            className="flex items-start gap-2.5 rounded-[var(--radius-control)] bg-[var(--status-danger-bg)] px-4 py-3 text-sm text-[var(--status-danger-ink)]"
          >
            <span className="mt-0.5 shrink-0">
              <AlertIcon size={16} />
            </span>
            <span className="leading-relaxed">{errorMessage}</span>
          </div>
        )}

        {successMessage && (
          <div
            role="status"
            className="flex items-start gap-2.5 rounded-[var(--radius-control)] bg-[var(--status-success-bg)] px-4 py-3 text-sm text-[var(--status-success-ink)]"
          >
            <span className="mt-0.5 shrink-0">
              <CheckIcon size={16} />
            </span>
            <span className="leading-relaxed">{successMessage}</span>
          </div>
        )}

        <div className="flex flex-wrap items-center justify-between gap-3 border-t border-[var(--border)] pt-5">
          <button
            type="submit"
            disabled={offline || submitting}
            className="inline-flex min-h-[40px] items-center justify-center rounded-[var(--radius-control)] bg-[var(--navy)] px-5 text-sm font-medium text-[var(--navy-ink)] whitespace-nowrap hover:bg-[var(--navy-hover)] disabled:opacity-55"
          >
            {submitting ? "Menyimpan..." : "Simpan Catatan"}
          </button>

          <button
            type="button"
            onClick={onSwitchToEditor}
            className="inline-flex min-h-[40px] items-center justify-center rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-4 text-sm font-medium text-[var(--ink-primary)] whitespace-nowrap hover:bg-[var(--navy-soft)]"
          >
            Kembali ke Editor Draf
          </button>
        </div>
      </form>
    </section>
  );
}
