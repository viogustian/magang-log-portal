import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { HariIniView } from "../src/components/HariIniView";

function jsonResponse(body: unknown, status = 200) {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: async () => body,
  };
}

function makeStatus(status: string) {
  return {
    target_date: "2026-12-31",
    status,
    is_workday: true,
    is_holiday: false,
    holiday_name: null,
    has_submitted_entry: false,
    needs_user_action: status !== "LIBUR",
  };
}

function makeEntry() {
  return {
    entry_id: "entry-1",
    work_date: "2026-12-31",
    kehadiran: "Hadir",
    aktivitas: "a".repeat(120),
    pembelajaran: "b".repeat(120),
    kendala: "c".repeat(120),
    status: "DRAFTED",
    evidence_refs: {},
    validation_passed: true,
    validation_errors: [],
  };
}

afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe("QuickReflectionNote fallback inside HariIniView", () => {
  it("automatically displays QuickReflectionNote when status is PERLU_INPUT with no draft", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async (input: RequestInfo | URL) => {
        const url = typeof input === "string" ? input : input.toString();
        if (url.startsWith("/api/status/today")) {
          return jsonResponse(makeStatus("PERLU_INPUT"));
        }
        if (url.startsWith("/api/evidence/today")) {
          return jsonResponse({ items: [] });
        }
        return jsonResponse({ detail: "Not found" }, 404);
      }),
    );

    render(<HariIniView />);

    expect(
      await screen.findByRole("heading", { level: 2, name: "Catatan Refleksi Cepat" }),
    ).toBeInTheDocument();
    expect(screen.queryByRole("heading", { level: 2, name: "Lembar Draf Harian" })).not.toBeInTheDocument();
    // No premature red validation error on first paint
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("shows DraftEditorSheet instead of fallback when an active draft already exists", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async (input: RequestInfo | URL) => {
        const url = typeof input === "string" ? input : input.toString();
        if (url.startsWith("/api/status/today")) {
          return jsonResponse(makeStatus("PERLU_INPUT"));
        }
        return jsonResponse(makeEntry());
      }),
    );

    render(<HariIniView />);

    expect(
      await screen.findByRole("heading", { level: 2, name: "Lembar Draf Harian" }),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole("heading", { level: 2, name: "Catatan Refleksi Cepat" }),
    ).not.toBeInTheDocument();
  });

  it("blocks empty and >5000 character notes with accessible inline validation", async () => {
    const user = userEvent.setup();
    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === "string" ? input : input.toString();
      if (url.startsWith("/api/status/today")) {
        return jsonResponse(makeStatus("PERLU_INPUT"));
      }
      if (url.startsWith("/api/evidence/today")) {
        return jsonResponse({ items: [] });
      }
      return jsonResponse({ detail: "Not found" }, 404);
    });
    vi.stubGlobal("fetch", fetchMock);

    render(<HariIniView />);
    await screen.findByRole("heading", { level: 2, name: "Catatan Refleksi Cepat" });

    const submitBtn = screen.getByRole("button", { name: "Simpan Catatan" });
    await user.click(submitBtn);
    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Catatan refleksi tidak boleh kosong.",
    );

    const textarea = screen.getByLabelText("Isi Catatan Refleksi");
    fireEvent.change(textarea, { target: { value: "x".repeat(5001) } });
    await user.click(submitBtn);
    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Catatan refleksi melebihi batas 5000 karakter.",
    );

    expect(
      fetchMock.mock.calls.some(([url]) => String(url).startsWith("/api/notes")),
    ).toBe(false);
  });

  it("submits selected category payload, clears note, shows confirmation, and refreshes workspace", async () => {
    const user = userEvent.setup();
    let statusCalls = 0;
    let submittedBody: Record<string, unknown> | null = null;

    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = typeof input === "string" ? input : input.toString();
      if (url.startsWith("/api/status/today")) {
        statusCalls += 1;
        return jsonResponse(makeStatus("PERLU_INPUT"));
      }
      if (url.startsWith("/api/notes") && init?.method === "POST") {
        submittedBody = JSON.parse(String(init.body)) as Record<string, unknown>;
        return jsonResponse({
          success: true,
          note_id: "note-1",
          created_at: "2026-12-31T08:00:00Z",
        }, 201);
      }
      return jsonResponse({ detail: "Not found" }, 404);
    });
    vi.stubGlobal("fetch", fetchMock);

    render(<HariIniView />);
    await screen.findByRole("heading", { level: 2, name: "Catatan Refleksi Cepat" });
    const initialStatusCalls = statusCalls;

    await user.click(screen.getByRole("radio", { name: "Pembelajaran" }));
    const textarea = screen.getByLabelText("Isi Catatan Refleksi");
    fireEvent.change(textarea, {
      target: { value: "Mempelajari pola migrasi skema dan pengujian API lokal." },
    });
    await user.click(screen.getByRole("button", { name: "Simpan Catatan" }));

    expect(await screen.findByText(/Catatan refleksi tersimpan/i)).toBeInTheDocument();
    expect(submittedBody).toEqual({
      work_date: "2026-12-31",
      category: "pembelajaran",
      note: "Mempelajari pola migrasi skema dan pengujian API lokal.",
    });
    expect(textarea).toHaveValue("");
    await waitFor(() => {
      expect(statusCalls).toBeGreaterThan(initialStatusCalls);
    });
  });

  it("preserves typed note and surfaces error banner when submission fails", async () => {
    const user = userEvent.setup();
    vi.stubGlobal(
      "fetch",
      vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
        const url = typeof input === "string" ? input : input.toString();
        if (url.startsWith("/api/status/today")) {
          return jsonResponse(makeStatus("PERLU_INPUT"));
        }
        if (url.startsWith("/api/notes") && init?.method === "POST") {
          return jsonResponse({ detail: "Database lokal sedang terkunci." }, 500);
        }
        if (url.startsWith("/api/evidence/today")) {
          return jsonResponse({ items: [] });
        }
        return jsonResponse({ detail: "Not found" }, 404);
      }),
    );

    render(<HariIniView />);
    await screen.findByRole("heading", { level: 2, name: "Catatan Refleksi Cepat" });

    const noteText = "Mencatat hasil diskusi harian dengan pembimbing lapangan.";
    const textarea = screen.getByLabelText("Isi Catatan Refleksi");
    fireEvent.change(textarea, { target: { value: noteText } });
    await user.click(screen.getByRole("button", { name: "Simpan Catatan" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Database lokal sedang terkunci.");
    expect(textarea).toHaveValue(noteText);
  });

  it("switches to the full DraftEditorSheet when clicking Kembali ke Editor Draf", async () => {
    const user = userEvent.setup();
    vi.stubGlobal(
      "fetch",
      vi.fn(async (input: RequestInfo | URL) => {
        const url = typeof input === "string" ? input : input.toString();
        if (url.startsWith("/api/status/today")) {
          return jsonResponse(makeStatus("PERLU_INPUT"));
        }
        return jsonResponse({ detail: "Not found" }, 404);
      }),
    );

    render(<HariIniView />);
    await screen.findByRole("heading", { level: 2, name: "Catatan Refleksi Cepat" });

    await user.click(screen.getByRole("button", { name: "Kembali ke Editor Draf" }));
    expect(
      await screen.findByRole("heading", { level: 2, name: "Lembar Draf Harian" }),
    ).toBeInTheDocument();
  });
});
