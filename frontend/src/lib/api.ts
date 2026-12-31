export interface SetupStatus {
  configured: boolean;
  config_path: string;
  has_wizard_progress: boolean;
}

export interface TodayStatus {
  target_date: string;
  status: string;
  is_workday: boolean;
  is_holiday: boolean;
  holiday_name: string | null;
  has_submitted_entry: boolean;
  needs_user_action: boolean;
}

export interface EntryDetail {
  entry_id: string;
  work_date: string;
  kehadiran: string;
  aktivitas: string;
  pembelajaran: string;
  kendala: string;
  status: string;
  evidence_refs: Record<string, string[]>;
  validation_passed: boolean;
  validation_errors: string[];
}

export interface EditEntryPayload {
  work_date?: string;
  kehadiran: string;
  aktivitas: string;
  pembelajaran: string;
  kendala: string;
}

export interface EditEntryResponse {
  success: boolean;
  updated_entry: EntryDetail;
  validation_passed: boolean;
  validation_errors: string[];
}

export interface DraftEntryResponse {
  success: boolean;
  draft: EntryDetail;
  validation_passed: boolean;
  validation_errors: string[];
}

export interface ApproveEntryResponse {
  success: boolean;
  final_status: string;
  error_message: string | null;
}

export type NoteCategory = "aktivitas" | "pembelajaran" | "kendala";

export interface CreateNotePayload {
  work_date: string;
  category: NoteCategory;
  note: string;
}

export interface CreateNoteResponse {
  success: boolean;
  note_id: string;
  created_at: string;
}

export interface EvidenceItem {
  id: string;
  source: string;
  kind: string;
  ts: string;
  title: string;
  detail: string;
  strength: "strong" | "weak";
}

interface EvidenceFeedResponse {
  items: EvidenceItem[];
}

export class ApiError extends Error {
  readonly status: number;
  readonly detail: string;

  constructor(status: number, detail: string) {
    super(detail);
    this.name = "ApiError";
    this.status = status;
    this.detail = detail;
  }
}

export const DEFAULT_PORTAL_URL = "https://monev.maganghub.kemnaker.go.id/dashboard/riwayat";

async function readErrorDetail(response: Response): Promise<string> {
  try {
    const body = (await response.json()) as { detail?: unknown; message?: unknown };
    if (typeof body.detail === "string" && body.detail.trim().length > 0) {
      return body.detail.trim();
    }
    if (typeof body.message === "string" && body.message.trim().length > 0) {
      return body.message.trim();
    }
  } catch {
    // Non-JSON error response; fall through to status message.
  }
  return `Server mengembalikan status ${response.status}.`;
}

async function requestJson<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, {
    ...init,
    headers: {
      Accept: "application/json",
      ...(init?.body ? { "Content-Type": "application/json" } : {}),
      ...init?.headers,
    },
  });

  if (!response.ok) {
    throw new ApiError(response.status, await readErrorDetail(response));
  }

  return (await response.json()) as T;
}

export async function fetchSetupStatus(signal?: AbortSignal): Promise<SetupStatus> {
  const data = await requestJson<Partial<SetupStatus>>("/api/setup/status", {
    method: "GET",
    signal,
  });

  if (
    typeof data.configured !== "boolean" ||
    typeof data.config_path !== "string" ||
    typeof data.has_wizard_progress !== "boolean"
  ) {
    throw new Error("Format respons status konfigurasi tidak valid.");
  }

  return {
    configured: data.configured,
    config_path: data.config_path,
    has_wizard_progress: data.has_wizard_progress,
  };
}

export async function fetchTodayStatus(signal?: AbortSignal): Promise<TodayStatus> {
  return requestJson<TodayStatus>("/api/status/today", {
    method: "GET",
    signal,
  });
}

export async function fetchTodayEntry(signal?: AbortSignal): Promise<EntryDetail | null> {
  const response = await fetch("/api/entry/today", {
    method: "GET",
    headers: { Accept: "application/json" },
    signal,
  });

  if (response.status === 404) {
    return null;
  }

  if (!response.ok) {
    throw new ApiError(response.status, await readErrorDetail(response));
  }

  return (await response.json()) as EntryDetail;
}

export async function saveEntryEdit(payload: EditEntryPayload): Promise<EditEntryResponse> {
  return requestJson<EditEntryResponse>("/api/entry/edit", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function regenerateEntryDraft(workDate?: string): Promise<DraftEntryResponse> {
  return requestJson<DraftEntryResponse>("/api/entry/draft", {
    method: "POST",
    body: JSON.stringify(workDate ? { work_date: workDate } : {}),
  });
}

export async function approveEntry(
  workDate?: string,
  dryRun: boolean = false,
): Promise<ApproveEntryResponse> {
  return requestJson<ApproveEntryResponse>("/api/entry/approve", {
    method: "POST",
    body: JSON.stringify({
      ...(workDate ? { work_date: workDate } : {}),
      dry_run: dryRun,
    }),
  });
}

export async function createReflectionNote(
  payload: CreateNotePayload,
): Promise<CreateNoteResponse> {
  return requestJson<CreateNoteResponse>("/api/notes", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function fetchTodayEvidence(signal?: AbortSignal): Promise<EvidenceItem[]> {
  const data = await requestJson<EvidenceFeedResponse>("/api/evidence/today", {
    method: "GET",
    signal,
  });
  return Array.isArray(data.items) ? data.items : [];
}
