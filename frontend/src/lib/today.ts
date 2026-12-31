export type StatusTone = "success" | "info" | "warn" | "danger" | "neutral";

export interface StatusPresentation {
  label: string;
  tone: StatusTone;
}

export interface DraftFields {
  kehadiran: string;
  aktivitas: string;
  pembelajaran: string;
  kendala: string;
}

export interface FieldValidation {
  trimmedLength: number;
  isTooShort: boolean;
  isTooLong: boolean;
  isValid: boolean;
}

export const MIN_ENTRY_CHARS = 100;
export const MAX_ENTRY_CHARS = 5000;
export const POLL_INTERVAL_MS = 60_000;

export const KEHADIRAN_OPTIONS = ["Hadir", "Izin", "Sakit", "Cuti", "Libur"] as const;

export const EMPTY_DRAFT_FIELDS: DraftFields = {
  kehadiran: "Hadir",
  aktivitas: "",
  pembelajaran: "",
  kendala: "",
};

export function getTodayIsoDate(): string {
  const now = new Date();
  const y = now.getFullYear();
  const m = String(now.getMonth() + 1).padStart(2, "0");
  const d = String(now.getDate()).padStart(2, "0");
  return `${y}-${m}-${d}`;
}

export function formatIndonesianDate(isoDate: string): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(isoDate.trim());
  const target = match
    ? new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]))
    : new Date();

  return new Intl.DateTimeFormat("id-ID", {
    weekday: "long",
    day: "numeric",
    month: "long",
    year: "numeric",
  }).format(target);
}

export function resolveStatusPresentation(input: {
  loading: boolean;
  offline: boolean;
  status?: string | null;
}): StatusPresentation {
  if (input.loading) {
    return { label: "Memeriksa...", tone: "info" };
  }
  if (input.offline) {
    return { label: "Server Offline", tone: "danger" };
  }

  const raw = (input.status ?? "").trim().toUpperCase();
  switch (raw) {
    case "SUDAH_TERKIRIM":
    case "BERHASIL":
    case "TERKIRIM":
      return { label: "Terkirim", tone: "success" };
    case "APPROVED":
      return { label: "Disetujui", tone: "success" };
    case "DRAFTED":
    case "PERLU_REVIEW":
    case "GATED":
      return { label: "Siap Ditinjau", tone: "info" };
    case "PERLU_INPUT":
      return { label: "Perlu Catatan", tone: "warn" };
    case "LIBUR":
      return { label: "Hari Libur", tone: "neutral" };
    default:
      return { label: "Perlu Tindakan", tone: "danger" };
  }
}

export function statusToneClass(tone: StatusTone): string {
  switch (tone) {
    case "success":
      return "bg-[var(--status-success-bg)] text-[var(--status-success-ink)]";
    case "info":
      return "bg-[var(--status-info-bg)] text-[var(--status-info-ink)]";
    case "warn":
      return "bg-[var(--status-warn-bg)] text-[var(--status-warn-ink)]";
    case "danger":
      return "bg-[var(--status-danger-bg)] text-[var(--status-danger-ink)]";
    case "neutral":
      return "bg-[var(--status-neutral-bg)] text-[var(--status-neutral-ink)]";
  }
}

export function getFieldValidation(value: string): FieldValidation {
  const trimmedLength = value.trim().length;
  const isTooShort = trimmedLength < MIN_ENTRY_CHARS;
  const isTooLong = trimmedLength > MAX_ENTRY_CHARS;
  return {
    trimmedLength,
    isTooShort,
    isTooLong,
    isValid: !isTooShort && !isTooLong,
  };
}

export function isDraftReadyForSubmit(fields: Pick<DraftFields, "aktivitas" | "pembelajaran" | "kendala">): boolean {
  return (
    getFieldValidation(fields.aktivitas).isValid &&
    getFieldValidation(fields.pembelajaran).isValid &&
    getFieldValidation(fields.kendala).isValid
  );
}

export function canSaveDraft(fields: Pick<DraftFields, "aktivitas" | "pembelajaran" | "kendala">): boolean {
  const a = fields.aktivitas.trim().length;
  const p = fields.pembelajaran.trim().length;
  const k = fields.kendala.trim().length;
  return (
    a > 0 &&
    p > 0 &&
    k > 0 &&
    a <= MAX_ENTRY_CHARS &&
    p <= MAX_ENTRY_CHARS &&
    k <= MAX_ENTRY_CHARS
  );
}
